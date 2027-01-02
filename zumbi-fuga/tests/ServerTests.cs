using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using FugaLotada.Core;
using FugaLotada.Online;
using FugaLotada.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>
/// O serviço de verdade, por HTTP e com banco em disco, usado por aparelhos independentes:
/// Ana e Bia (que viram amigas) e Caio (de fora).
/// </summary>
public sealed partial class ServerTests : IDisposable
{
    readonly string folder = Path.Combine(Path.GetTempPath(), "honk-teste-" + Guid.NewGuid().ToString("N"));
    readonly Settings settings;
    WebApplication app;
    string url;
    // Uma quarta-feira; o relógio do servidor é controlado pelo teste.
    DateTime now = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    public ServerTests()
    {
        Directory.CreateDirectory(folder);
        settings = new Settings { Database = Path.Combine(folder, "t.db"), Url = "http://127.0.0.1:0", PublicUrl = "https://exemplo.test", Now = () => now, PerPlayer = 100000, PerAddress = 100000, Lookups = 100000 };
        Start();
    }

    void Start()
    {
        app = FugaLotada.Server.Program.Build(settings);
        app.StartAsync().GetAwaiter().GetResult();
        url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses.First();
    }

    void Stop() { app.StopAsync().GetAwaiter().GetResult(); ((IDisposable)app).Dispose(); }

    public void Dispose()
    {
        Stop();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var f in Directory.GetFiles(folder)) File.Delete(f);
        Directory.Delete(folder);
    }

    static readonly HttpClient http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false });

    /// <summary>A rede de um aparelho: pode cair antes do pedido ou perder só a resposta.</summary>
    sealed class Net : ITransport
    {
        readonly ServerTests test;
        public bool Down, LoseAnswer;
        public int Sent;
        public Net(ServerTests test) { this.test = test; }
        public void Send(string method, string path, string token, string body, Action<int, string> done)
        {
            if (Down) { done(0, null); return; }
            Sent++;
            var (status, text) = test.Http(method, path, token, body);
            if (LoseAnswer) done(0, null); else done(status, text);
        }
    }

    (int, string) Http(string method, string path, string token = null, string body = null)
    {
        using var r = new HttpRequestMessage(new HttpMethod(method), url + path);
        if (!string.IsNullOrEmpty(token)) r.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
        if (body != null) r.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var a = http.Send(r);
        using var s = new StreamReader(a.Content.ReadAsStream());
        return ((int)a.StatusCode, s.ReadToEnd());
    }

    sealed class Device
    {
        public readonly Memory Store = new Memory();
        public readonly Net Net;
        public OnlineClient Client;
        public Progress Progress;
        public string Nick => Client.Me["nick"].Text;
        public Device(ServerTests test) { Net = new Net(test); Progress = new Progress(Store); Reopen(); }
        public void Reopen() => Client = new OnlineClient(Net, Store);
    }

    Device Player() { var d = new Device(this); d.Client.Join(a => Assert.True(a.Ok, a.Error)); return d; }

    static Answer Ask(Action<Action<Answer>> call) { Answer got = default; int times = 0; call(a => { got = a; times++; }); Assert.Equal(1, times); return got; }
    static Answer Good(Action<Action<Answer>> call) { var a = Ask(call); Assert.True(a.Ok, a.Status + " " + a.Error); return a; }
    static void Fails(int status, string reason, Action<Action<Answer>> call) { var a = Ask(call); Assert.Equal((status, reason), (a.Status, a.Data["error"].Text)); }

    void Befriend(Device a, Device b)
    {
        string code = Good(d => a.Client.Invite(OnlineClient.NewKey(), d)).Data["code"].Text;
        Good(d => b.Client.Accept(code, d));
    }

    int Week => Boards.WeekOf(now);

    /// <summary>Uma vitória pior que a solução: buzina antes, se a fase deixar.</summary>
    static GameState Win(Level level, int honks = 0)
    {
        var game = new GameState(level);
        foreach (var car in level.Cars)
            if (honks > 0 && !game.IsExitClear(car.Id) && !game.IsLocked(car.Id) && !game.HasZombie(car.Id) && !game.IsGated(car.Id) && game.Tap(car.Id) == TapResult.Blocked) honks--;
        foreach (int id in level.Solution) game.Tap(id);
        Assert.Equal(GameStatus.Won, game.Status);
        return game;
    }

    static Answer Submit(Device d, Func<string> send)
    {
        Answer got = default;
        void On(OnlineClient.Pending p, Answer a) => got = a;
        d.Client.Judged += On;
        send();
        d.Client.Judged -= On;
        return got;
    }

    Answer PlayWeek(Device d, int board, int honks = 0) => Submit(d, () => d.Client.SubmitWeekly(Week, board, Win(Boards.Weekly(Week, board).Build(), honks)));

    static Json Rank(Device d, string scope, string period = "week", int page = 0)
    {
        Json data = null;
        d.Client.Ranking(scope, period, page, (a, old) => { Assert.True(a.Ok && !old); data = a.Data; });
        return data;
    }

    // ---------------------------------------------------------------- identidade

    [Fact]
    public void NothingIsSentBeforeThePlayerJoins()
    {
        var d = new Device(this);
        d.Client.SyncCampaign(d.Progress);
        d.Client.SyncSave();
        d.Client.Flush();
        Assert.Equal(0, d.Net.Sent);
        Assert.False(d.Client.Joined);
    }

    [Fact]
    public void ALostJoinAnswerDoesNotCreateTwoProfiles()
    {
        var d = new Device(this);
        d.Net.LoseAnswer = true;
        Assert.True(Ask(x => d.Client.Join(x)).Offline);
        d.Net.LoseAnswer = false;
        Good(x => d.Client.Join(x));
        PlayWeek(d, 0);
        Assert.Equal(1, Rank(d, "global")["players"].Int);
    }

    [Fact]
    public void AnswersNeverCarryInternalIdsOrCredentials()
    {
        var a = Player(); var b = Player();
        Befriend(a, b);
        PlayWeek(a, 0);
        string text = Http("GET", "/v1/ranking?scope=global&period=week&page=0", b.Store.GetText("o_token")).Item2 + Http("GET", "/v1/friends", b.Store.GetText("o_token")).Item2;
        foreach (var word in new[] { "\"id\"", "token", "recovery", "install", a.Store.GetText("o_token"), "\"created\"" }) Assert.DoesNotContain(word, text);
    }

    [Fact]
    public void BadCredentialsAreRefusedAndForgotten()
    {
        Assert.Equal(401, Http("GET", "/v1/me").Item1);
        Assert.Equal(401, Http("GET", "/v1/me", "inventado").Item1);
        var d = Player();
        d.Store.SetText("o_token", "velho");
        Assert.Equal(401, Ask(x => d.Client.LoadMe(x)).Status);
        Assert.False(d.Client.Joined);
    }

    [Fact]
    public void RecoveryMovesTheProfileToTheNewDevice()
    {
        var old = Player();
        string nick = old.Nick, code = Good(x => old.Client.NewRecoveryCode(x)).Data["code"].Text;
        var fresh = new Device(this);
        Fails(404, "unknown", x => fresh.Client.Recover("ZZZZZZZZZZ", x));
        Good(x => fresh.Client.Recover(code.ToLowerInvariant().Insert(5, "-"), x));
        Assert.Equal(nick, fresh.Nick);
        Assert.Equal(401, Ask(x => old.Client.LoadMe(x)).Status);
        // Pedir um código novo cancela o anterior.
        Good(x => fresh.Client.NewRecoveryCode(x));
        Fails(404, "unknown", x => new Device(this).Client.Recover(code, x));
    }

    [Fact]
    public void DeletingTheProfileRemovesItEverywhere()
    {
        var a = Player(); var b = Player();
        Befriend(a, b);
        PlayWeek(a, 0);
        Good(x => a.Client.DeleteMe(x));
        Assert.False(a.Client.Joined);
        Assert.Empty(Good(x => b.Client.Friends(x)).Data["friends"].Items);
        Assert.Equal(0, Rank(b, "global")["players"].Int);
    }

    // ---------------------------------------------------------------- ranking semanal

    [Fact]
    public void ServerCountsThePointsAndKeepsTheBest()
    {
        var a = Player();
        var game = Win(Boards.Weekly(Week, 1).Build());
        var first = PlayWeek(a, 1);
        Assert.True(first.Ok, first.Error);
        Assert.Equal(Boards.ScoreOf(game).Total, first.Data["score"].Int);
        Assert.True(first.Data["improved"].Bool);
        var worse = PlayWeek(a, 1, 2);
        Assert.False(worse.Data["improved"].Bool);
        Assert.Equal(first.Data["score"].Int, worse.Data["best"].Int);
        int second = PlayWeek(a, 0).Data["score"].Int;
        Assert.Equal(first.Data["score"].Int + second, Rank(a, "global")["me"]["score"].Int);
    }

    [Fact]
    public void TamperedResultsAreRefused()
    {
        var a = Player();
        string token = a.Store.GetText("o_token");
        var level = Boards.Weekly(Week, 0).Build();
        string moves = Boards.Encode(Win(level).Moves), print = Boards.Print(level);
        string Body(string m, string p, int rules) => Json.Write("key", OnlineClient.NewKey(), "rules", rules, "print", p, "moves", m, "score", 999999, "stars", 3);
        string path = "/v1/week/" + Week + "/0";
        Assert.Equal(422, Http("POST", path, token, Body(moves.Substring(1), print, Boards.Rules)).Item1);
        Assert.Equal(422, Http("POST", path, token, Body(null, print, Boards.Rules)).Item1);
        Assert.Equal(409, Http("POST", path, token, Body(moves, "00000000", Boards.Rules)).Item1);
        Assert.Equal(409, Http("POST", path, token, Body(moves, print, Boards.Rules + 1)).Item1);
        Assert.Equal(404, Http("POST", "/v1/week/" + Week + "/9", token, Body(moves, print, Boards.Rules)).Item1);
        Assert.Equal(410, Http("POST", "/v1/week/" + (Week + 1) + "/0", token, Body(moves, print, Boards.Rules)).Item1);
        Assert.Equal(400, Http("POST", path, token, "{ quebrado").Item1);
        Assert.Equal(400, Http("POST", path, token, "[]").Item1);
        Assert.Equal(400, Http("POST", path, token, Json.Write("moves", moves)).Item1);
        Assert.Equal(0, Rank(a, "global")["players"].Int);
        // O total inventado no pedido válido é ignorado.
        var ok = Json.Parse(Http("POST", path, token, Body(moves, print, Boards.Rules)).Item2);
        Assert.InRange(ok["score"].Int, 1, 3320);
    }

    [Fact]
    public void AResultPlayedOfflineIsKeptAndSentOnce()
    {
        var a = Player();
        a.Net.Down = true;
        a.Client.SubmitWeekly(Week, 0, Win(Boards.Weekly(Week, 0).Build()));
        Assert.Single(a.Client.Outbox);
        a.Reopen(); // fechou e abriu o jogo sem conexão
        Assert.Single(a.Client.Outbox);
        a.Net.Down = false;
        a.Net.LoseAnswer = true; // o servidor recebeu, mas a resposta se perdeu
        a.Client.Flush();
        Assert.Single(a.Client.Outbox);
        a.Net.LoseAnswer = false;
        a.Client.Flush();
        Assert.Empty(a.Client.Outbox);
        Assert.Equal(1, Rank(a, "global")["players"].Int);
    }

    [Fact]
    public void AResultFromLastWeekNeverEntersThisWeek()
    {
        var a = Player();
        PlayWeek(a, 0);
        int score = Rank(a, "global")["me"]["score"].Int;
        a.Net.Down = true;
        a.Client.SubmitWeekly(Week, 1, Win(Boards.Weekly(Week, 1).Build()));
        now = now.AddDays(7);
        a.Net.Down = false;
        var late = Submit(a, () => { a.Client.Flush(); return null; });
        Assert.Equal((410, "week"), (late.Status, late.Error));
        Assert.Empty(a.Client.Outbox);
        Assert.True(Rank(a, "global")["me"].IsNull);
        // O resultado da semana que passou continua lá.
        Assert.Equal(score, Rank(a, "global", "last")["me"]["score"].Int);
        Assert.Single(Good(x => a.Client.Week(x)).Data["last"].Items);
    }

    [Fact]
    public void WeekTurnsExactlyAtMondayMidnightUtc()
    {
        var a = Player();
        now = Boards.WeekStart(Week + 1).AddSeconds(-1);
        int week = Week;
        var before = Good(x => a.Client.Week(x)).Data;
        Assert.Equal((week, 1L), (before["week"].Int, before["ends"].Long - before["now"].Long));
        now = now.AddSeconds(1);
        Assert.Equal(week + 1, Good(x => a.Client.Week(x)).Data["week"].Int);
    }

    [Fact]
    public void ClientBuildsTheSameBoardsAsTheServer()
    {
        var boards = Good(x => Player().Client.Week(x)).Data["boards"].Items;
        Assert.Equal(5, boards.Count);
        foreach (var b in boards) Assert.Equal(b["print"].Text, Boards.Print(new Board(b["number"].Int, b["seed"].Int).Build()));
    }

    [Fact]
    public void TiesShareThePositionAndTheNextOneSkips()
    {
        var a = Player(); var b = Player(); var c = Player();
        PlayWeek(a, 0); PlayWeek(b, 0);
        PlayWeek(c, 0, 3);
        var rows = Rank(c, "global")["rows"].Items;
        Assert.Equal(new[] { 1, 1, 3 }, rows.Select(r => r["pos"].Int));
        Assert.True(rows[2]["me"].Bool);
        Assert.Equal(rows[0]["score"].Int - rows[2]["score"].Int, Rank(c, "global")["next"].Int);
        Assert.Equal(0, Rank(a, "global")["next"].Int);
    }

    [Fact]
    public void PlayersOutsideTheTopStillSeeThemselves()
    {
        // 104 perfis direto no banco; o jogador fica em último.
        var a = Player();
        PlayWeek(a, 0, 3);
        using (var db = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + settings.Database))
        {
            db.Open();
            var c = db.CreateCommand();
            c.CommandText = "WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i+1 FROM n WHERE i<104) INSERT INTO players(handle,token,nick,avatar,created) SELECT 'h'||i,'t'||i,'N'||i,0,0 FROM n;" +
                "INSERT INTO weekly SELECT id," + Week + ",0,5000+id,3,1,0,'',0 FROM players WHERE handle LIKE 'h%' AND nick LIKE 'N%' AND token LIKE 't%';";
            c.ExecuteNonQuery();
        }
        var first = Rank(a, "global");
        Assert.Equal((4, 25, 105, 105), (first["pages"].Int, first["rows"].Items.Count, first["players"].Int, first["me"]["pos"].Int));
        Assert.Equal(new[] { 103, 104, 105 }, first["near"].Items.Select(r => r["pos"].Int));
        Assert.Equal(100, Rank(a, "global", "week", 3)["rows"].Items.Last()["pos"].Int);
        Assert.Empty(Rank(a, "global", "week", 4)["rows"].Items);
    }

    [Fact]
    public void VisibilityIsRespected()
    {
        var a = Player(); var b = Player(); var c = Player();
        Befriend(a, b);
        PlayWeek(a, 0);
        int See(Device d, string scope) => Rank(d, scope)["players"].Int;
        Assert.Equal((1, 1, 0), (See(c, "global"), See(b, "friends"), See(c, "friends")));
        Good(x => a.Client.ChangeMe("visibility", "friends", x));
        Assert.Equal((0, 1), (See(c, "global"), See(b, "friends")));
        Good(x => a.Client.ChangeMe("visibility", "none", x));
        Assert.Equal((0, 0, 1), (See(c, "global"), See(b, "friends"), See(a, "global")));
        Fails(400, "visibility", x => a.Client.ChangeMe("visibility", "todos", x));
    }

    [Fact]
    public void WithoutConnectionTheLastRankingIsShownAsOld()
    {
        var a = Player();
        PlayWeek(a, 0);
        Rank(a, "global");
        a.Net.Down = true;
        bool stale = false;
        a.Client.Ranking("global", "week", 0, (r, old) => { stale = old && r.Ok && r.Data["players"].Int == 1; });
        Assert.True(stale);
        a.Client.Ranking("friends", "week", 0, (r, old) => { stale = old; Assert.True(r.Offline); });
        Assert.False(stale);
    }

    // ---------------------------------------------------------------- histórico

    [Fact]
    public void HistoryAddsOnlyTheImprovement()
    {
        var a = Player();
        void PlayCampaign(int n, int honks) { var g = Win(LevelGenerator.Generate(n), honks); a.Progress.KeepRun(g); a.Progress.Win(n, g.Stars, g.QueueLength); a.Client.SyncCampaign(a.Progress); }
        for (int n = 1; n <= 7; n++) PlayCampaign(n, n == 7 ? 3 : 0);
        int stars = a.Progress.RunStars(7);
        Assert.InRange(stars, 1, 2);
        Assert.Equal(18 + stars, Rank(a, "global", "all")["me"]["score"].Int);
        PlayCampaign(7, 0);
        Assert.Equal(21, Rank(a, "global", "all")["me"]["score"].Int);
        int sent = a.Net.Sent;
        a.Client.SyncCampaign(a.Progress);
        Assert.Equal(sent, a.Net.Sent);
        Assert.Equal((21, 21), a.Progress.StarTotals());
    }

    [Fact]
    public void OldAchievementsStayAndForgedRunsDoNotCount()
    {
        var a = Player();
        for (int n = 1; n <= 5; n++) a.Progress.Win(n, 3, 10); // conquistas de antes do ranking
        a.Store.SetText("run3", Boards.Rules + ":3:" + Boards.Print(LevelGenerator.Generate(3)) + ":0123");      // partida adulterada no aparelho
        a.Client.SyncCampaign(a.Progress);
        Assert.Empty(a.Client.Outbox);
        Assert.True(Rank(a, "global", "all")["me"].IsNull);
        Assert.Equal((15, 3), a.Progress.StarTotals());
        Assert.Equal(6, a.Progress.Unlocked);
    }

    // ---------------------------------------------------------------- amizades

    [Fact]
    public void InviteShowsWhoItIsAndNeedsAnExplicitYes()
    {
        var a = Player(); var b = Player(); var c = Player();
        var invite = Good(x => a.Client.Invite("mesma", x)).Data;
        string code = invite["code"].Text;
        Assert.Equal("https://exemplo.test/c/" + code, invite["url"].Text);
        Assert.Equal(code, Good(x => a.Client.Invite("mesma", x)).Data["code"].Text); // pedido repetido
        var seen = Good(x => b.Client.Preview(invite["url"].Text, x)).Data;
        Assert.Equal((a.Nick, "open", "friend"), (seen["from"]["nick"].Text, seen["status"].Text, seen["kind"].Text));
        Assert.Empty(Good(x => b.Client.Friends(x)).Data["friends"].Items); // olhar não aceita
        Assert.Equal("self", Good(x => a.Client.Preview(code, x)).Data["status"].Text);
        Fails(409, "self", x => a.Client.Accept(code, x));
        Good(x => c.Client.Decline(code, x));
        Fails(409, "answered", x => c.Client.Accept(code, x));
        Good(x => b.Client.Accept(code, x));
        Good(x => b.Client.Accept(code, x)); // repetir não duplica
        Assert.Equal(b.Nick, Assert.Single(Good(x => a.Client.Friends(x)).Data["friends"].Items)["nick"].Text);
        Assert.Equal("friends", Good(x => b.Client.Preview(code, x)).Data["status"].Text);
        Assert.Empty(Good(x => c.Client.Friends(x)).Data["friends"].Items);
    }

    [Fact]
    public void ExpiredRevokedAndUnknownInvites()
    {
        var a = Player(); var b = Player();
        string one = Good(x => a.Client.Invite("1", x)).Data["code"].Text, two = Good(x => a.Client.Invite("2", x)).Data["code"].Text;
        Fails(404, "unknown", x => b.Client.Revoke(one, x));
        Good(x => a.Client.Revoke(one, x));
        Fails(410, "revoked", x => b.Client.Accept(one, x));
        now = now.AddDays(Service.InviteDays);
        Fails(410, "expired", x => b.Client.Accept(two, x));
        Assert.Equal("expired", Good(x => b.Client.Preview(two, x)).Data["status"].Text);
        Fails(404, "unknown", x => b.Client.Preview("0000000000", x));
    }

    [Fact]
    public void BlockingHidesInvitesChallengesAndTheName()
    {
        var a = Player(); var b = Player();
        Befriend(a, b);
        PlayWeek(a, 0); PlayWeek(b, 0);
        string handle = Good(x => a.Client.Friends(x)).Data["friends"].Items[0]["handle"].Text;
        string code = Good(x => b.Client.Invite("x", x)).Data["code"].Text;
        Good(x => a.Client.Friend(handle, "report", x));
        Good(x => a.Client.Friend(handle, "block", x));
        Assert.Empty(Good(x => b.Client.Friends(x)).Data["friends"].Items);
        Fails(404, "unknown", x => a.Client.Preview(code, x));
        Fails(404, "unknown", x => a.Client.Accept(code, x));
        var row = Rank(b, "global")["rows"].Items.Single(r => !r["me"].Bool);
        Assert.True(row["hidden"].Bool && row["nick"].IsNull && row["handle"].IsNull);
        Assert.Single(Good(x => a.Client.Friends(x)).Data["blocked"].Items);
        Good(x => a.Client.Friend(handle, "unblock", x));
        Good(x => a.Client.Accept(code, x));
        Good(x => a.Client.Friend(handle, "remove", x));
        Assert.Empty(Good(x => b.Client.Friends(x)).Data["friends"].Items);
    }

    // ---------------------------------------------------------------- desafios

    static Json Challenge(Device d, Board board, int honks = 0)
    {
        var game = Win(board.Build(), honks);
        return Good(x => d.Client.Challenge(OnlineClient.NewKey(), board, game, x)).Data;
    }

    static Answer Reply(Device d, Json duel, int honks = 0) =>
        Submit(d, () => d.Client.SubmitChallenge(duel["code"].Text, Win(new Board(duel["number"].Int, duel["seed"].Int).Build(), honks)));

    [Fact]
    public void AFullChallengeAndRematchBetweenTwoPlayers()
    {
        var a = Player(); var b = Player(); var c = Player();
        var duel = Challenge(a, new Board(12), 2);
        string code = duel["code"].Text;
        var own = Reply(a, duel);
        Assert.Equal((409, "self"), (own.Status, own.Error));
        var seen = Good(x => b.Client.ChallengeOf(code, x)).Data; // sem precisar de amizade
        Assert.Equal(12, seen["number"].Int);
        Fails(409, "early", x => b.Client.Rematch(code, "k", x));
        var result = Reply(b, seen);
        Assert.True(result.Ok, result.Error);
        var rows = result.Data["results"].Items;
        Assert.Equal(2, rows.Count);
        Assert.True(rows[0]["me"].Bool && rows[0]["part"]["score"].Int > rows[1]["part"]["score"].Int);
        Assert.Equal(b.Progress.Unlocked, 1); // nada mudou na campanha de quem aceitou
        // Uma tentativa pior não piora a marca.
        Assert.Equal(rows[0]["part"]["score"].Int, Reply(b, seen, 2).Data["results"].Items[0]["part"]["score"].Int);
        // Quem criou vê todos; Caio vê só a marca original e a própria.
        Reply(c, duel);
        Assert.Equal(3, Good(x => a.Client.ChallengeOf(code, x)).Data["results"].Items.Count);
        Assert.Equal(2, Good(x => c.Client.ChallengeOf(code, x)).Data["results"].Items.Count);

        var again = Good(x => b.Client.Rematch(code, "r", x)).Data;
        Assert.NotEqual(duel["print"].Text, again["print"].Text);
        Assert.Equal(again["code"].Text, Good(x => b.Client.Rematch(code, "outra", x)).Data["code"].Text);
        Fails(404, "unknown", x => c.Client.ChallengeOf(again["code"].Text, x)); // só entre os dois
        Assert.True(Reply(b, again).Ok);
        Assert.Equal(2, Reply(a, again).Data["results"].Items.Count);
        Assert.Equal(2, Good(x => a.Client.Challenges(x)).Data["list"].Items.Count);
    }

    [Fact]
    public void ChallengeRefusesFakesOldOnesAndUnknownBoards()
    {
        var a = Player(); var b = Player();
        var game = Win(LevelGenerator.Generate(9));
        Fails(409, "board", x => a.Client.Challenge("1", new Board(10), game, x));
        // Uma fase que mudou: a partida jogada no tabuleiro antigo vale, e quem responde joga o mesmo.
        Assert.True(Tuning.TryOld(60, out var was));
        var before = LevelGenerator.Generate(60, was);
        string legacy = Good(x => a.Client.Challenge("antigo", new Board(60), Win(before), x)).Data["code"].Text;
        var kept = Good(x => a.Client.ChallengeOf(legacy, x)).Data;
        Assert.Equal(Boards.Print(before), kept["print"].Text);
        Submit(b, () => b.Client.SubmitChallenge(legacy, Win(new Board(60).Build(kept["print"].Text))));
        Assert.Equal(2, Good(x => a.Client.ChallengeOf(legacy, x)).Data["results"].Items.Count);
        Fails(400, "board", x => a.Client.Challenge("2", new Board(9, 777), game, x));
        Assert.True(Challenge(a, Boards.Weekly(Week, 2))["code"].Text.Length == OnlineClient.CodeLength);
        var duel = Challenge(a, new Board(9));
        Fails(404, "unknown", x => b.Client.Revoke(duel["code"].Text, x));
        now = now.AddDays(Service.ChallengeDays);
        var late = Reply(b, duel);
        Assert.Equal((410, "expired"), (late.Status, late.Error));
        var second = Challenge(a, new Board(9));
        Good(x => a.Client.Revoke(second["code"].Text, x));
        var refused = Reply(b, second);
        Assert.Equal((410, "revoked"), (refused.Status, refused.Error));
        Assert.Empty(b.Client.Outbox);
    }

    [Fact]
    public void ARepeatedChallengeRequestCreatesOnlyOne()
    {
        var a = Player();
        var game = Win(LevelGenerator.Generate(9));
        var one = Good(x => a.Client.Challenge("mesma", new Board(9), game, x)).Data["code"].Text;
        Assert.Equal(one, Good(x => a.Client.Challenge("mesma", new Board(9), game, x)).Data["code"].Text);
        Assert.Single(Good(x => a.Client.Challenges(x)).Data["list"].Items);
    }

    [Fact]
    public void ClosedPlayersDoNotReceiveRematches()
    {
        var a = Player(); var b = Player();
        var duel = Challenge(a, new Board(9));
        Reply(b, duel);
        Good(x => a.Client.ChangeMe("invites", "none", x));
        Fails(403, "closed", x => b.Client.Rematch(duel["code"].Text, "k", x));
    }

    // ---------------------------------------------------------------- progresso guardado

    [Fact]
    public void SaveConflictsWaitForThePlayer()
    {
        var a = Player();
        a.Client.SaveOn = true;
        a.Store.Set("coins", 100);
        Good(x => a.Client.SyncSave(x));
        string code = Good(x => a.Client.NewRecoveryCode(x)).Data["code"].Text;

        var b = new Device(this);
        b.Store.Set("coins", 7);
        Good(x => b.Client.Recover(code, x));
        b.Client.SaveOn = true;
        Assert.Equal(409, Ask(x => b.Client.SyncSave(x)).Status);
        Assert.Equal(100, SaveData.Summary(b.Client.Conflict.Value.data).coins);
        Assert.Equal(7, b.Store.Get("coins", 0)); // nada mudou sozinho
        b.Client.Resolve(true);
        Assert.Equal(100, b.Store.Get("coins", 0));
        Assert.Equal(7, SaveData.Summary(b.Store.GetText("saveBackup")).coins);
        b.Store.Set("coins", 130);
        Good(x => b.Client.SyncSave(x));
    }

    [Fact]
    public void KeepingTheDeviceSaveReplacesTheServerOnlyAfterTheChoice()
    {
        var a = Player();
        a.Client.SaveOn = true;
        a.Store.Set("coins", 100);
        a.Client.SyncSave();
        string code = Good(x => a.Client.NewRecoveryCode(x)).Data["code"].Text;
        var b = new Device(this);
        b.Store.Set("coins", 7);
        Good(x => b.Client.Recover(code, x));
        b.Client.SaveOn = true;
        b.Client.SyncSave();
        b.Client.Resolve(false);
        Assert.Null(b.Client.Conflict);
        Assert.Equal(7, b.Store.Get("coins", 0));
        Assert.Equal(100, SaveData.Summary(b.Store.GetText("saveBackup")).coins);
        b.Store.Set("coins", 8);
        Good(x => b.Client.SyncSave(x));
    }

    // ---------------------------------------------------------------- serviço

    [Fact]
    public void EverythingSurvivesAServerRestart()
    {
        var a = Player(); var b = Player();
        Befriend(a, b);
        PlayWeek(a, 0);
        Stop();
        Start();
        Assert.Single(Good(x => b.Client.Friends(x)).Data["friends"].Items);
        Assert.Equal(1, Rank(b, "friends")["players"].Int);
    }

    [Fact]
    public void TooManyRequestsAreSlowedDownWithoutLosingResults()
    {
        settings.PerPlayer = 5;
        var a = Player();
        for (int i = 0; i < 20; i++) a.Client.LoadMe();
        Fails(429, "slow", x => a.Client.LoadMe(x));
        a.Client.SubmitWeekly(Week, 0, Win(Boards.Weekly(Week, 0).Build()));
        Assert.Single(a.Client.Outbox);
        settings.PerPlayer = 100000;
        a.Client.Flush();
        Assert.Empty(a.Client.Outbox);
    }

    [Fact]
    public void GuessingCodesIsLimited()
    {
        settings.Lookups = 10;
        int blocked = Enumerable.Range(0, 30).Count(i => Http("GET", "/v1/invites/AAAAAAAA" + (10 + i)).Item1 == 429);
        Assert.True(blocked >= 10);
    }

    [Fact]
    public void InvitePageOpensWithoutTheGameAndHoldsNoUserText()
    {
        var (status, page) = Http("GET", "/c/%3Cscript%3Ealert(1)%3C%2Fscript%3E");
        Assert.True(status == 200 || status == 404);
        Assert.DoesNotContain("<script>alert", page);
        var ok = Http("GET", "/c/ABCDEFGHJK");
        Assert.Equal(200, ok.Item1);
        Assert.Contains("Outbreak", ok.Item2);
        Assert.Equal(404, Http("GET", "/.well-known/assetlinks.json").Item1);
    }

    [Theory]
    [InlineData("https://exemplo.test/c/ABCDE12345", "ABCDE12345")]
    [InlineData("https://exemplo.test/jogo/?c=abcde12345&x=1", "ABCDE12345")]
    [InlineData(" abcde-l2o45 ", "ABCDE12045")]
    [InlineData("não é código", "")]
    [InlineData(null, "")]
    public void CodesAreReadFromLinksAndTyping(string typed, string code) => Assert.Equal(code, OnlineClient.Clean(typed));

    // Os dois primeiros casos vêm do teste externo de 31/12/2026 (Copia.cs).
    [Theory]
    [InlineData("Vem jogar Honk of the Dead comigo! Vamos ver quem salva mais gente.")]
    [InlineData("Salvei 28 pessoas com combo x6 em Honk of the Dead. Consegue me superar?")]
    [InlineData("Vem jogar Outbreak Lot comigo! Vamos ver quem salva mais gente.")]
    [InlineData("Salvei 28 pessoas com combo x6 em Outbreak Lot. Consegue me superar?")]
    [InlineData("I saved 28 people. Can you beat me?")]
    [InlineData("Código: de honra /c/ ?c=")]
    [InlineData("")]
    public void TheWholeMessageGivesTheCode(string message)
    {
        const string code = "92DM6YW5KS";
        foreach (string end in new[] { "\n", "\r\n", " ", "" })
            foreach (string link in new[] { "http://localhost:5080/c/" + code, "https://exemplo.test/jogo/?c=" + code, "https://exemplo.test/jogo/?x=1&c=" + code.ToLowerInvariant() })
                foreach (string label in new[] { "Código: ", "Code: ", "código:" })
                    Assert.Equal(code, OnlineClient.Clean(message + end + link + end + label + code + end));
    }

    [Theory]
    [InlineData("http://a.test/c/92DM6YW5KS\nCódigo: ABCDE12345", 2)]
    [InlineData("http://a.test/c/92DM6YW5KS http://a.test/c/ABCDE12345", 2)]
    [InlineData("http://a.test/c/92DM6YW5KSX", 0)]
    [InlineData("http://a.test/c/92DM6", 0)]
    [InlineData("Vem jogar comigo!\nDepois te mando o convite", 0)]
    public void WrongOrDifferentCodesAreRefused(string text, int codes)
    {
        Assert.Equal(codes, OnlineClient.CodesIn(text).Count);
        Assert.NotEqual(OnlineClient.CodeLength, OnlineClient.Clean(text).Length);
    }

    [Fact]
    public void EveryLanguageSendsAMessageTheGameCanRead()
    {
        for (int language = 0; language < 3; language++)
            foreach (string key in new[] { "msg_friend", "msg_duel", "msg_duel_top" })
                Assert.Equal("92DM6YW5KS", OnlineClient.Clean(Texts.Get((Language)language, key, 28, 6) + "\nhttp://localhost:5080/c/92DM6YW5KS\n" + Texts.Get((Language)language, "share_code", "92DM6YW5KS")));
    }

    [Fact]
    public void NoGamePassesTheCeiling()
    {
        Assert.Equal(3060, Boards.Ceiling(new Board(1).Build()));
        for (int n = 1; n <= 60; n++)
        {
            var level = new Board(n).Build();
            Assert.True(Boards.ScoreOf(Win(level)).Total <= Boards.Ceiling(level), "fase " + n);
        }
    }

    [Fact]
    public void JsonReadsWhatItWritesAndSurvivesGarbage()
    {
        var j = Json.Parse(Json.Write("a", "é \"x\"\n\\", "b", 12, "c", true, "d", Json.Array(new[] { "1", "2" }), "e", null));
        Assert.Equal(("é \"x\"\n\\", 12, true, 2), (j["a"].Text, j["b"].Int, j["c"].Bool, j["d"].Items.Count));
        Assert.Equal(j.ToText(), Json.Parse(j.ToText()).ToText());
        foreach (var bad in new[] { "{", "[1,", "{\"a\"}", "\"x", "nada", "{} x", new string('[', 100) }) Assert.True(Json.Parse(bad).IsNull);
    }
}
