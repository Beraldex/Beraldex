using System;
using System.Linq;
using FugaLotada.Core;
using FugaLotada.Online;
using Xunit;

/// <summary>Refúgio com amigos: visitas, troféus, presentes, desafio direto e resgate em dupla.</summary>
public sealed partial class ServerTests
{
    static CityLook Pretty(int flag = 1) { var l = new CityLook { Built = 12, Story = 3, Met = 63, Garden = 2 }; l.Decor[0] = flag; l.Decor[5] = 2; return l; }
    static Json Social(Device d) => Good(d.Client.Social).Data;
    /// <summary>Como a pessoa aparece na lista de amigos de quem pergunta.</summary>
    static string Handle(Device me, Device friend) => Good(me.Client.Friends).Data["friends"].Items.First(f => f["nick"].Text == friend.Nick)["handle"].Text;
    // ---------------------------------------------------------------- visitas

    [Fact]
    public void VisitsStartOffAndOnlyFriendsGetIn()
    {
        Device ana = Player(), bia = Player(), caio = Player();
        Befriend(ana, bia);
        string h = Handle(bia, ana);
        Fails(403, "private", d => bia.Client.Visit(h, d));
        Assert.Empty(Social(bia)["visitable"].Items);

        Good(d => ana.Client.SetVisits(true, Pretty(), d));
        Assert.Equal(h, Social(bia)["visitable"].Items.Single().Text);
        var city = Good(d => bia.Client.Visit(h, d));
        Assert.Equal(Pretty().Encode(), city.Data["look"].Text);
        Assert.Equal(ana.Nick, city.Data["who"]["nick"].Text);
        Fails(404, "unknown", d => caio.Client.Visit(h, d));

        // A visita leva só a aparência: nada de moedas, horários, código interno ou credencial.
        string text = city.Data.ToText();
        foreach (string word in new[] { "coins", "token", "\"id\"", "food", "seen", "created", ana.Store.GetText("o_token") }) Assert.DoesNotContain(word, text);
    }

    [Fact]
    public void DecorationChangesArriveAndGarbageDoesNot()
    {
        Device ana = Player(), bia = Player();
        Befriend(ana, bia);
        string h = Handle(bia, ana);
        Good(d => ana.Client.SetVisits(true, Pretty(1), d));
        int sent = ana.Net.Sent;
        ana.Client.SyncCity(Pretty(1));
        Assert.Equal(sent, ana.Net.Sent);
        ana.Client.SyncCity(Pretty(3));
        Assert.Equal(3, CityLook.Parse(Good(d => bia.Client.Visit(h, d)).Data["look"].Text).Decor[0]);
        foreach (string bad in new[] { "", "1,2,3", Pretty().Encode() + ",1", Pretty().Encode().Replace("1,12,", "1,13,"), "<b>oi</b>" })
            Assert.Equal(400, Http("POST", "/v1/city", ana.Store.GetText("o_token"), Json.Write("open", 1, "look", bad)).Item1);
        Assert.Equal(3, CityLook.Parse(Good(d => bia.Client.Visit(h, d)).Data["look"].Text).Decor[0]);
    }

    [Fact]
    public void EveryWayOfClosingTheDoorStopsTheVisit()
    {
        Device ana = Player(), bia = Player();
        Befriend(ana, bia);
        string h = Handle(bia, ana);
        void Opened() => Good(d => bia.Client.Visit(h, d));
        Good(d => ana.Client.SetVisits(true, Pretty(), d));
        Opened();
        Good(d => ana.Client.SetVisits(false, null, d));
        Fails(403, "private", d => bia.Client.Visit(h, d));
        Good(d => ana.Client.SetVisits(true, Pretty(), d));
        Opened();
        Good(d => ana.Client.ChangeMe("visibility", "none", d));
        Fails(403, "private", d => bia.Client.Visit(h, d));
        Good(d => ana.Client.ChangeMe("visibility", "friends", d));
        Opened();
        Good(d => ana.Client.Friend(Handle(ana, bia), "remove", d));
        Fails(404, "unknown", d => bia.Client.Visit(h, d));
        Befriend(ana, bia);
        Opened();
        Good(d => ana.Client.Friend(Handle(ana, bia), "block", d));
        Fails(404, "unknown", d => bia.Client.Visit(h, d));
    }

    // ---------------------------------------------------------------- troféus

    [Fact]
    public void ClosedWeeksGiveTrophiesOnceAndTiesShareThem()
    {
        Device ana = Player(), bia = Player(), caio = Player(), davi = Player(), eva = Player();
        Good(d => eva.Client.ChangeMe("visibility", "friends", d));
        foreach (var d in new[] { ana, bia, eva }) PlayWeek(d, 0);
        int honks = 0;
        // Um tabuleiro com batidas de propósito, para a terceira marca ser menor.
        for (int b = 0; b < 5 && honks == 0; b++)
            if (Boards.ScoreOf(Win(Boards.Weekly(Week, b).Build(), 3)).Total < Boards.ScoreOf(Win(Boards.Weekly(Week, b).Build())).Total) honks = b + 1;
        Assert.True(honks > 0);
        foreach (var d in new[] { ana, bia }) PlayWeek(d, honks - 1);
        PlayWeek(caio, honks - 1, 3);
        Assert.Empty(Social(ana)["trophies"].Items);

        now = now.AddDays(7);
        int last = Week - 1;
        int[] Places(Device d) => Social(d)["trophies"].Items.Select(t => t["place"].Int).ToArray();
        for (int i = 0; i < 3; i++)
        {
            // Os dois empatados ficam com o ouro, a posição seguinte pula para o bronze.
            Assert.Equal(new[] { 1 }, Places(ana));
            Assert.Equal(new[] { 1 }, Places(bia));
            Assert.Equal(new[] { 3 }, Places(caio));
            Assert.Empty(Places(davi));
            Assert.Empty(Places(eva)); // não aparece no placar de todos
            Assert.Equal(last, Social(ana)["trophies"].Items[0]["week"].Int);
            Stop(); Start();
        }
        // Mudar a visibilidade depois não refaz a semana.
        Good(d => eva.Client.ChangeMe("visibility", "all", d));
        Assert.Empty(Places(eva));
        PlayWeek(ana, 0);
        now = now.AddDays(7);
        Assert.Equal(new[] { 1, 1 }, Places(ana));
    }

    // ---------------------------------------------------------------- presentes

    [Fact]
    public void GiftsHaveLimitsAndArriveOnce()
    {
        var ana = Player();
        var others = Enumerable.Range(0, 4).Select(_ => Player()).ToArray();
        foreach (var o in others) Befriend(ana, o);
        var h = others.Select(o => Handle(ana, o)).ToArray();
        var bia = others[0];

        // Resposta perdida e pedido repetido: um presente só.
        string key = OnlineClient.NewKey();
        ana.Net.LoseAnswer = true;
        Assert.False(Ask(d => ana.Client.Gift(h[0], key, d)).Ok);
        ana.Net.LoseAnswer = false;
        Assert.Equal(2, Good(d => ana.Client.Gift(h[0], key, d)).Data["left"].Int);
        Fails(409, "gifted", d => ana.Client.Gift(h[0], OnlineClient.NewKey(), d));
        Good(d => ana.Client.Gift(h[1], OnlineClient.NewKey(), d));
        Good(d => ana.Client.Gift(h[2], OnlineClient.NewKey(), d));
        Fails(429, "gifts", d => ana.Client.Gift(h[3], OnlineClient.NewKey(), d));
        Fails(404, "unknown", d => others[1].Client.Gift(h[0], OnlineClient.NewKey(), d));
        Assert.Equal(1, Social(bia)["gifts"].Int);

        // Receber com a resposta perdida, fechar o jogo e tentar de novo.
        int food = 0;
        bia.Net.LoseAnswer = true;
        bia.Client.CollectGifts(n => food += n, a => Assert.False(a.Ok));
        bia.Net.LoseAnswer = false;
        bia.Reopen();
        for (int i = 0; i < 3; i++) bia.Client.CollectGifts(n => food += n, a => Assert.True(a.Ok));
        Assert.Equal(1, food);

        // O dia é o do servidor.
        now = now.AddDays(1);
        Good(d => ana.Client.Gift(h[0], OnlineClient.NewKey(), d));
        Assert.Equal(1, Social(bia)["gifts"].Int);
        // Quem bloqueia não recebe o que veio da pessoa bloqueada.
        Good(d => bia.Client.Friend(Handle(bia, ana), "block", d));
        Assert.Equal(0, Social(bia)["gifts"].Int);
    }

    // ---------------------------------------------------------------- desafio direto

    [Fact]
    public void ADirectChallengeGoesOnlyToThatFriend()
    {
        Device ana = Player(), bia = Player(), caio = Player();
        Befriend(ana, bia);
        Befriend(bia, caio);
        var level = new Board(3).Build();
        string key = OnlineClient.NewKey();
        Fails(404, "unknown", d => ana.Client.Challenge(OnlineClient.NewKey(), new Board(3), Win(level), d, Handle(bia, caio)));
        string code = Good(d => ana.Client.Challenge(key, new Board(3), Win(level), d, Handle(ana, bia))).Data["code"].Text;
        Assert.Equal(code, Good(d => ana.Client.Challenge(key, new Board(3), Win(level), d, Handle(ana, bia))).Data["code"].Text);
        Assert.Equal(1, Social(bia)["duels"].Int);
        var seen = Good(bia.Client.Challenges).Data["list"].Items.Single();
        Assert.Equal((code, false, 3), (seen["code"].Text, seen["rematch"].Bool, seen["number"].Int));
        Assert.False(Ask(d => caio.Client.ChallengeOf(code, d)).Ok);

        var campaign = Rank(bia, "global", "all")["me"].ToText();
        var played = Submit(bia, () => bia.Client.SubmitChallenge(code, Win(level)));
        Assert.True(played.Ok, played.Error);
        Assert.Equal(0, Social(bia)["duels"].Int);
        // Empate: a revanche nasce uma vez, e nem campanha nem semana mudam.
        string again = Good(d => bia.Client.Rematch(code, "r1", d)).Data["code"].Text;
        Assert.Equal(again, Good(d => bia.Client.Rematch(code, "r1", d)).Data["code"].Text);
        Assert.Equal(campaign, Rank(bia, "global", "all")["me"].ToText());
        Assert.True(Rank(bia, "global")["me"].IsNull);
        // Uma fase só não basta para passar adiante: a pessoa pode recusar convites.
        Good(d => bia.Client.ChangeMe("invites", "none", d));
        Fails(403, "closed", d => ana.Client.Challenge(OnlineClient.NewKey(), new Board(3), Win(level), d, Handle(ana, bia)));
    }

    // ---------------------------------------------------------------- resgate em dupla

    static GameState WinSide(Json rescue, int side) => Win(new Board(rescue["sides"].Items[side]["number"].Int, rescue["sides"].Items[side]["seed"].Int).Build());
    static Answer PlaySide(Device d, Json r, int side) => Submit(d, () => d.Client.SubmitRescue(r["code"].Text, side, WinSide(r, side)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TwoFriendsRescueTogetherInAnyOrder(bool ownerFirst)
    {
        Device ana = Player(), bia = Player(), caio = Player();
        Befriend(ana, bia);
        string key = OnlineClient.NewKey();
        var r = Good(d => ana.Client.StartRescue(Handle(ana, bia), key, d)).Data;
        string code = r["code"].Text;
        Assert.Equal(code, Good(d => ana.Client.StartRescue(Handle(ana, bia), key, d)).Data["code"].Text);
        Assert.Equal(code, Good(d => bia.Client.StartRescue(Handle(bia, ana), OnlineClient.NewKey(), d)).Data["code"].Text);
        Assert.Equal("invited", Social(bia)["rescues"].Items.Single()["status"].Text);
        Assert.Equal(r["goal"].Int, r["sides"].Items.Sum(s => s["people"].Int));
        for (int i = 0; i < 2; i++)
        {
            var on = new Board(r["sides"].Items[i]["number"].Int, r["sides"].Items[i]["seed"].Int).Build();
            Assert.Equal((r["sides"].Items[i]["people"].Int, r["sides"].Items[i]["print"].Text), (on.Queue.Length, Boards.Print(on)));
        }
        Assert.Equal((403, "closed"), (PlaySide(bia, r, 1).Status, PlaySide(bia, r, 1).Data["error"].Text));
        Good(d => bia.Client.Rescue(code, "accept", d));
        Fails(404, "unknown", d => caio.Client.Rescue(code, "accept", d));
        Assert.Equal(404, PlaySide(caio, r, 1).Status);
        // A parte do outro não é minha.
        Assert.Equal(403, PlaySide(ana, r, 1).Status);

        var (first, second, a, b) = ownerFirst ? (ana, bia, 0, 1) : (bia, ana, 1, 0);
        var half = PlaySide(first, r, a);
        Assert.Equal(r["sides"].Items[a]["people"].Int, half.Data["saved"].Int);
        Assert.Equal(half.Data["saved"].Int, PlaySide(first, r, a).Data["saved"].Int);
        Assert.Empty(Social(first)["prizes"].Items);
        Stop(); Start();

        // A segunda parte é jogada sem conexão e chega depois.
        second.Net.Down = true;
        PlaySide(second, r, b);
        second.Net.Down = false;
        second.Reopen();
        second.Client.Flush();
        foreach (var d in new[] { ana, bia })
        {
            var s = Social(d);
            var mine = s["rescues"].Items.Single();
            Assert.Equal(("done", r["goal"].Int), (mine["status"].Text, mine["saved"].Int));
            Assert.All(mine["sides"].Items, x => Assert.False(x["who"].IsNull));
            Assert.Equal("rescue", s["prizes"].Items.Single().Text);
        }
        PlaySide(ana, r, 0);
        Assert.Single(Social(ana)["prizes"].Items);
    }

    [Fact]
    public void ARescueCanBeDeclinedLeftOrFinishedAlone()
    {
        Device ana = Player(), bia = Player();
        Befriend(ana, bia);
        var r = Good(d => ana.Client.StartRescue(Handle(ana, bia), OnlineClient.NewKey(), d)).Data;
        Good(d => bia.Client.Rescue(r["code"].Text, "leave", d));
        Assert.Empty(Social(bia)["rescues"].Items);
        Assert.True(PlaySide(ana, r, 0).Ok);
        Assert.Equal("done", PlaySide(ana, r, 1).Data["status"].Text);
        Assert.Single(Social(ana)["prizes"].Items);

        // Sozinha desde o começo.
        var solo = Good(d => bia.Client.StartRescue("", OnlineClient.NewKey(), d)).Data;
        PlaySide(bia, solo, 1);
        Assert.Equal("done", PlaySide(bia, solo, 0).Data["status"].Text);

        // Desfazer a amizade no meio: cada parte feita continua valendo para quem ficou.
        r = Good(d => ana.Client.StartRescue(Handle(ana, bia), OnlineClient.NewKey(), d)).Data;
        Good(d => bia.Client.Rescue(r["code"].Text, "accept", d));
        Assert.True(PlaySide(bia, r, 1).Ok);
        Good(d => bia.Client.Friend(Handle(bia, ana), "remove", d));
        Assert.DoesNotContain(Social(bia)["rescues"].Items, x => x["code"].Text == r["code"].Text);
        var left = PlaySide(ana, r, 0).Data;
        Assert.Equal(("done", true), (left["status"].Text, left["sides"].Items[1]["who"].IsNull));

        // Prazo vencido.
        var late = Good(d => ana.Client.StartRescue("", OnlineClient.NewKey(), d)).Data;
        now = now.AddDays(15);
        Assert.Equal((410, "expired"), (PlaySide(ana, late, 0).Status, PlaySide(ana, late, 0).Data["error"].Text));
    }

    [Fact]
    public void SocialDataDisappearsWithTheProfileAndTheAccountSwitch()
    {
        Device ana = Player(), bia = Player();
        Befriend(ana, bia);
        Good(d => ana.Client.SetVisits(true, Pretty(), d));
        Good(d => bia.Client.Gift(Handle(bia, ana), OnlineClient.NewKey(), d));
        string h = Handle(bia, ana);
        Good(ana.Client.DeleteMe);
        Assert.False(ana.Client.VisitsOn);
        Assert.Equal("", ana.Store.GetText("o_city"));
        Fails(404, "unknown", d => bia.Client.Visit(h, d));
        ana.Client.Join(a => Assert.True(a.Ok));
        Assert.Equal(0, Social(ana)["gifts"].Int);
        Assert.False(Social(ana)["open"].Bool);
    }
}

public class DecorTests
{
    [Fact]
    public void DecorationIsConfirmedAsAWholeAndCanGoBack()
    {
        var store = new Memory();
        var p = new Progress(store);
        Assert.True(p.DecorOpen(Slot.Flag, 1));
        Assert.False(p.DecorOpen(Slot.Flag, 3));
        Assert.False(p.DecorOpen(Slot.Dog, 1));
        Assert.False(p.CanRestoreDecor);
        Assert.False(p.Decorate(new[] { 3, 1, 99, -1, 0, 0, 0, 0 })); // tudo fechado: nada muda
        Assert.True(p.Decorate(new[] { 1, 0, 0, 0, 0, 0, 0, 3 }));
        Assert.Equal(new[] { 1, 0, 0, 0, 0, 0, 0, 0 }, p.DecorNow());
        p.Awarded(true, false);
        Assert.True(p.Decorate(new[] { 3, 0, 0, 0, 0, 0, 0, 0 }));
        Assert.True(p.Decorate(p.DecorBefore()));
        Assert.Equal(1, p.Decor(Slot.Flag));
        Assert.Equal(3, p.DecorBefore()[0]);
        store.Set("decor0", 77);
        Assert.Equal(0, p.Decor(Slot.Flag));
    }

    [Fact]
    public void TheLookSurvivesTheTripAndRefusesNonsense()
    {
        var look = new CityLook { Built = 7, Story = -1, Marks = CityLook.Post | CityLook.Camp, Met = 5 };
        look.Spot[3] = 2; look.Decor[4] = 3;
        var back = CityLook.Parse(look.Encode());
        Assert.Equal(look.Encode(), back.Encode());
        Assert.True(back.Has(CityLook.Camp) && !back.Has(CityLook.Party));
        foreach (string bad in new[] { null, "", ",,", look.Encode() + " ", "+" + look.Encode(), "2" + look.Encode().Substring(1) }) Assert.Null(CityLook.Parse(bad));
        Assert.NotNull(CityLook.Parse(CityLook.Of(new Progress(new Memory())).Encode()));
    }

    [Fact]
    public void GiftedFoodWaitsForTheGarden()
    {
        var p = new Progress(new Memory());
        p.AddFood(2);
        Assert.Equal(2, p.Food);
        p.AddFood(50);
        Assert.Equal(52, p.Food);
        Assert.True(p.Food > p.FoodCap);
    }
}
