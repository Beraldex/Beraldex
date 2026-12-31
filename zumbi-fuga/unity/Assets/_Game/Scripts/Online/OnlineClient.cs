using System;
using System.Collections.Generic;
using System.Linq;
using FugaLotada.Core;

namespace FugaLotada.Online
{
    /// <summary>Leva um pedido ao servidor. status 0 = sem conexão. A resposta sempre chega, uma vez só.</summary>
    public interface ITransport
    {
        void Send(string method, string path, string token, string body, Action<int, string> done);
    }

    /// <summary>O que o servidor respondeu.</summary>
    public readonly struct Answer
    {
        public readonly int Status;
        public readonly Json Data;
        public Answer(int status, Json data) { Status = status; Data = data; }
        public bool Ok => Status >= 200 && Status < 300;
        public bool Offline => Status == 0 || Status >= 500;
        /// <summary>Motivo da recusa, como "expired" ou "self".</summary>
        public string Error => Offline ? "offline" : Data["error"].Text;
    }

    /// <summary>
    /// A parte online do jogo: identidade, ranking, amigos, desafios e a fila de resultados a enviar.
    /// Não conhece o Unity nem mexe nas regras. Sem participar, nada é enviado.
    /// </summary>
    public sealed class OnlineClient
    {
        readonly ITransport transport;
        readonly IStore store;
        readonly Func<DateTime> now;

        public OnlineClient(ITransport transport, IStore store, Func<DateTime> now = null)
        {
            this.transport = transport;
            this.store = store;
            this.now = now ?? (() => DateTime.UtcNow);
            LoadOutbox();
        }

        string Token => store.GetText("o_token");
        /// <summary>O jogador escolheu participar neste aparelho.</summary>
        public bool Joined => Token.Length > 0;
        public Json Me { get; private set; } = Json.Null;
        /// <summary>Diferença entre o relógio do servidor e o do aparelho.</summary>
        TimeSpan clock;
        public DateTime ServerNow => now() + clock;

        void Call(string method, string path, string body, Action<Answer> done)
        {
            transport.Send(method, "/v1/" + path, Token, body, (status, text) =>
            {
                var a = new Answer(status, Json.Parse(text));
                if (a.Ok && !a.Data["now"].IsNull) clock = Unix(a.Data["now"].Long) - now();
                // Credencial que o servidor não reconhece mais (perfil apagado ou recuperado em outro lugar).
                if (status == 401 && Joined) Forget();
                done?.Invoke(a);
            });
        }

        public static DateTime Unix(long seconds) => new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);

        // ---------------------------------------------------------------- identidade

        void Enter(Answer a)
        {
            if (!a.Ok) return;
            store.SetText("o_token", a.Data["token"].Text);
            Me = a.Data["me"];
        }

        public void Join(Action<Answer> done) => Call("POST", "guest", Json.Write("key", InstallKey()), a => { Enter(a); done?.Invoke(a); });
        /// <summary>Repetir o cadastro depois de uma resposta perdida devolve o mesmo perfil, em vez de criar outro.</summary>
        string InstallKey()
        {
            string key = store.GetText("o_key");
            if (key.Length == 0) store.SetText("o_key", key = NewKey());
            return key;
        }

        public void Recover(string code, Action<Answer> done) =>
            Call("POST", "recover", Json.Write("code", Clean(code)), a => { Enter(a); if (a.Ok) { store.Set("o_saveRev", 0); store.Set("o_visits", 0); store.SetText("o_gift", ""); store.SetText("o_city", ""); ClearOutbox(); } done?.Invoke(a); });

        public void LoadMe(Action<Answer> done = null) => Call("GET", "me", null, a => { if (a.Ok) Me = a.Data["me"]; done?.Invoke(a); });
        public void ChangeMe(string field, object value, Action<Answer> done = null) =>
            Call("POST", "me", Json.Write(field, value), a => { if (a.Ok) Me = a.Data["me"]; done?.Invoke(a); });
        public void NewRecoveryCode(Action<Answer> done) => Call("POST", "me/recovery", "{}", done);

        /// <summary>Apaga o perfil no servidor; a campanha do aparelho fica como está.</summary>
        public void DeleteMe(Action<Answer> done) => Call("DELETE", "me", null, a => { if (a.Ok) Forget(); done?.Invoke(a); });

        /// <summary>Deixa de participar neste aparelho.</summary>
        public void Forget()
        {
            foreach (var key in new[] { "o_token", "o_key", "o_rank", "o_gift", "o_city" }) store.SetText(key, "");
            store.Set("o_saveRev", 0);
            store.Set("o_saveOn", 0);
            store.Set("o_visits", 0);
            Me = Json.Null;
            ClearOutbox();
        }

        // ---------------------------------------------------------------- ranking

        /// <summary>A última lista recebida, para mostrar sem conexão com o aviso de que é antiga.</summary>
        public void Ranking(string scope, string period, int page, Action<Answer, bool> done)
        {
            string path = "ranking?scope=" + scope + "&period=" + period + "&page=" + page;
            Call("GET", path, null, a =>
            {
                if (a.Ok) { store.SetText("o_rank", path + "\n" + Raw(a.Data)); done(a, false); return; }
                var old = store.GetText("o_rank").Split(new[] { '\n' }, 2);
                if (a.Offline && old.Length == 2 && old[0] == path) done(new Answer(200, Json.Parse(old[1])), true);
                else done(a, false);
            });
        }

        static string Raw(Json json) => json.ToText();

        public void Week(Action<Answer> done) => Call("GET", "week", null, done);

        // ---------------------------------------------------------------- resultados: vão para a fila e só saem dela com resposta

        public sealed class Pending
        {
            public string Id, Kind, Path, Body;
            public int Week = -1;
        }

        public readonly List<Pending> Outbox = new List<Pending>();
        /// <summary>Respostas às partidas enviadas: o item, a resposta.</summary>
        public event Action<Pending, Answer> Judged;
        bool sending;

        public static string NewKey() => Guid.NewGuid().ToString("N");

        void Queue(Pending item)
        {
            Outbox.Add(item);
            SaveOutbox();
            Flush();
        }

        public string SubmitWeekly(int week, int index, GameState game)
        {
            var item = new Pending { Id = NewKey(), Kind = "week", Week = week, Path = "week/" + week + "/" + index, Body = Body(game) };
            Queue(item);
            return item.Id;
        }

        public string SubmitChallenge(string code, GameState game)
        {
            var item = new Pending { Id = NewKey(), Kind = "challenge", Path = "challenges/" + code + "/result", Body = Body(game) };
            Queue(item);
            return item.Id;
        }

        public string SubmitRescue(string code, int side, GameState game)
        {
            var item = new Pending { Id = NewKey(), Kind = "rescue", Path = "rescues/" + code + "/part/" + side, Body = Body(game) };
            Queue(item);
            return item.Id;
        }

        static string Body(GameState game) => Json.Write("rules", Boards.Rules, "print", Boards.Print(game.Level), "moves", Boards.Encode(game.Moves));

        /// <summary>Envia as partidas da campanha que ainda não foram conferidas, em lotes.</summary>
        public void SyncCampaign(Progress progress)
        {
            if (!Joined || Outbox.Any(o => o.Kind == "campaign")) return;
            var runs = new List<string>();
            var sent = new List<int>();
            for (int n = 1; n <= progress.Unlocked && runs.Count < 20; n++)
            {
                int stars = progress.RunStars(n);
                if (stars == 0 || stars <= store.Get("o_sent" + n, 0)) continue;
                runs.Add(Json.Write("level", n, "print", progress.Run(n).print, "moves", progress.Run(n).moves));
                sent.Add(n);
            }
            if (runs.Count == 0) return;
            Queue(new Pending { Id = NewKey(), Kind = "campaign", Path = "campaign", Body = Json.Write("rules", Boards.Rules, "runs", Json.Array(runs)) });
        }

        /// <summary>Tenta esvaziar a fila, uma partida por vez. Sem conexão, tudo fica guardado para depois.</summary>
        public void Flush()
        {
            if (sending || !Joined || Outbox.Count == 0) return;
            var item = Outbox[0];
            sending = true;
            string body = item.Body.Insert(1, "\"key\":\"" + item.Id + "\",");
            Call("POST", item.Path, body, a =>
            {
                sending = false;
                if (a.Offline || a.Status == 429 || !Outbox.Contains(item)) return;
                Outbox.Remove(item);
                if (a.Ok && item.Kind == "campaign")
                    foreach (var r in a.Data["results"].Items) store.Set("o_sent" + r["level"].Int, r["stars"].Int > 0 ? r["stars"].Int : 3);
                SaveOutbox();
                Judged?.Invoke(item, a);
                Flush();
            });
        }

        void SaveOutbox() => store.SetText("o_box", string.Join("\n", Outbox.Select(o => o.Id + "\t" + o.Kind + "\t" + o.Week + "\t" + o.Path + "\t" + o.Body)));

        void LoadOutbox()
        {
            foreach (var line in store.GetText("o_box").Split('\n'))
            {
                var p = line.Split(new[] { '\t' }, 5);
                if (p.Length == 5 && int.TryParse(p[2], out int week)) Outbox.Add(new Pending { Id = p[0], Kind = p[1], Week = week, Path = p[3], Body = p[4] });
            }
        }

        void ClearOutbox()
        {
            Outbox.Clear();
            SaveOutbox();
            for (int n = 1; n <= LevelGenerator.LevelCount; n++) if (store.Get("o_sent" + n, 0) > 0) store.Set("o_sent" + n, 0);
        }

        // ---------------------------------------------------------------- amigos, convites e desafios

        public void Friends(Action<Answer> done) => Call("GET", "friends", null, done);
        public void Friend(string handle, string action, Action<Answer> done) => Call("POST", "friends/" + handle + "/" + action, "{}", done);
        public void Invite(string key, Action<Answer> done) => Call("POST", "invites", Json.Write("key", key), done);
        public void Revoke(string code, Action<Answer> done) => Call("DELETE", "invites/" + code, null, done);
        /// <summary>Mostra de quem é o convite. Olhar não aceita nada.</summary>
        public void Preview(string code, Action<Answer> done) => Call("GET", "invites/" + Clean(code), null, done);
        public void Accept(string code, Action<Answer> done) => Call("POST", "invites/" + Clean(code) + "/accept", "{}", done);
        public void Decline(string code, Action<Answer> done) => Call("POST", "invites/" + Clean(code) + "/decline", "{}", done);

        /// <summary>to: o amigo que recebe direto no jogo, ou vazio para quem tiver o código.</summary>
        public void Challenge(string key, Board board, GameState game, Action<Answer> done, string to = "") => Call("POST", "challenges",
            Json.Write("key", key, "number", board.Number, "seed", board.Seed, "rules", Boards.Rules, "print", Boards.Print(game.Level), "moves", Boards.Encode(game.Moves), "to", to), done);
        public void Challenges(Action<Answer> done) => Call("GET", "challenges", null, done);
        public void ChallengeOf(string code, Action<Answer> done) => Call("GET", "challenges/" + Clean(code), null, done);
        public void Rematch(string code, string key, Action<Answer> done) => Call("POST", "challenges/" + Clean(code) + "/rematch", Json.Write("key", key), done);

        /// <summary>
        /// Aceita o código digitado com espaços, traços ou minúsculas, o link ou a mensagem inteira do jogo.
        /// Vazio se não parece um código ou se o texto traz códigos diferentes.
        /// </summary>
        public static string Clean(string text)
        {
            text = (text ?? "").Trim();
            var codes = CodesIn(text);
            if (codes.Count > 0) return codes.Count == 1 ? codes[0] : "";
            var clean = new System.Text.StringBuilder();
            foreach (char raw in text)
            {
                char c = Letter(raw);
                if (c != '\0') clean.Append(c);
                else if (raw != ' ' && raw != '-') return "";
            }
            return clean.ToString();
        }

        static readonly string[] Marks = { "/c/", "?c=", "&c=", "code:", "código:", "codigo:" };

        /// <summary>Os códigos diferentes que vêm depois de um link ou de "Código:", em qualquer idioma do jogo.</summary>
        public static List<string> CodesIn(string text)
        {
            var found = new List<string>();
            foreach (string mark in Marks)
                for (int at = text.IndexOf(mark, StringComparison.OrdinalIgnoreCase); at >= 0; at = text.IndexOf(mark, at + 1, StringComparison.OrdinalIgnoreCase))
                {
                    string code = CodeAt(text, at + mark.Length, mark[mark.Length - 1] == ':');
                    if (code != null && !found.Contains(code)) found.Add(code);
                }
            return found;
        }

        static string CodeAt(string text, int at, bool typed)
        {
            var code = new System.Text.StringBuilder();
            for (; at < text.Length && code.Length < CodeLength; at++)
            {
                char c = Letter(text[at]);
                if (c != '\0') code.Append(c);
                else if (text[at] != '-' && !(typed && text[at] == ' ')) return null;
            }
            if (code.Length < CodeLength) return null;
            // Letras logo depois são outra coisa, a menos que a quebra de linha antes de "Código:" tenha se perdido ao colar.
            if (at < text.Length && char.IsLetterOrDigit(text[at]) && !Marks.Any(m => m[m.Length - 1] == ':' && string.Compare(text, at, m, 0, m.Length, StringComparison.OrdinalIgnoreCase) == 0)) return null;
            return code.ToString();
        }

        /// <summary>A letra do código, já corrigindo O, I e L; '\0' se não faz parte de um código.</summary>
        static char Letter(char c)
        {
            c = char.ToUpperInvariant(c);
            c = c == 'O' ? '0' : c == 'I' || c == 'L' ? '1' : c;
            return CodeLetters.IndexOf(c) >= 0 ? c : '\0';
        }

        public const string CodeLetters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        public const int CodeLength = 10;

        // ---------------------------------------------------------------- refúgio com amigos

        /// <summary>O jogador deixou os amigos verem a cidade. Começa desligado.</summary>
        public bool VisitsOn => store.Get("o_visits", 0) == 1;

        /// <summary>Liga ou desliga as visitas. A escolha só muda quando o servidor confirma.</summary>
        public void SetVisits(bool open, CityLook look, Action<Answer> done = null)
        {
            string text = open ? look.Encode() : "";
            Call("POST", "city", Json.Write("open", open ? 1 : 0, "look", text), a =>
            {
                if (a.Ok) { store.Set("o_visits", open ? 1 : 0); store.SetText("o_city", text); }
                done?.Invoke(a);
            });
        }

        /// <summary>Com as visitas ligadas, manda a aparência nova se a cidade confirmada mudou.</summary>
        public void SyncCity(CityLook look)
        {
            if (Joined && VisitsOn && look.Encode() != store.GetText("o_city")) SetVisits(true, look);
        }

        public void Social(Action<Answer> done) => Call("GET", "social", null, a =>
        {
            // O servidor manda: se lá está fechado (perfil recuperado, por exemplo), aqui também.
            if (a.Ok && !a.Data["open"].Bool && Me["visibility"].Text != "none") store.Set("o_visits", 0);
            done?.Invoke(a);
        });
        public void Visit(string handle, Action<Answer> done) => Call("GET", "friends/" + handle + "/city", null, done);
        public void Gift(string handle, string key, Action<Answer> done) => Call("POST", "gifts/" + handle, Json.Write("key", key), done);

        /// <summary>
        /// Recebe os presentes. A chave do pedido fica guardada até a resposta chegar: se ela se perder,
        /// o próximo pedido repete a chave e o servidor devolve a mesma resposta. add roda uma vez por entrega.
        /// </summary>
        public void CollectGifts(Action<int> add, Action<Answer> done)
        {
            if (collecting) return;
            string key = store.GetText("o_gift");
            if (key.Length == 0) store.SetText("o_gift", key = NewKey());
            collecting = true;
            Call("POST", "gifts", Json.Write("key", key), a =>
            {
                collecting = false;
                if (a.Ok && store.GetText("o_gift") == key) { store.SetText("o_gift", ""); add(a.Data["food"].Int); }
                done?.Invoke(a);
            });
        }
        bool collecting;

        /// <summary>friend vazio: a versão para uma pessoa só.</summary>
        public void StartRescue(string friend, string key, Action<Answer> done) => Call("POST", "rescues", Json.Write("key", key, "friend", friend), done);
        public void Rescue(string code, string action, Action<Answer> done) => Call("POST", "rescues/" + code + "/" + action, "{}", done);

        // ---------------------------------------------------------------- progresso guardado

        public bool SaveOn { get => store.Get("o_saveOn", 0) == 1; set => store.Set("o_saveOn", value ? 1 : 0); }
        /// <summary>Quando outro aparelho salvou depois deste: o progresso do servidor e a versão dele.</summary>
        public (string data, int rev)? Conflict { get; private set; }
        string lastSaved;

        /// <summary>Envia o progresso se ele mudou. Se o do servidor é de outro aparelho, não troca nada: abre um conflito.</summary>
        public void SyncSave(Action<Answer> done = null)
        {
            if (!Joined || !SaveOn || Conflict.HasValue) return;
            string data = SaveData.Export(store);
            if (data == lastSaved) return;
            Call("PUT", "save", Json.Write("base", store.Get("o_saveRev", 0), "data", data), a =>
            {
                if (a.Ok) { store.Set("o_saveRev", a.Data["rev"].Int); lastSaved = data; }
                else if (a.Status == 409)
                {
                    if (a.Data["data"].Text == data) { store.Set("o_saveRev", a.Data["rev"].Int); lastSaved = data; }
                    else Conflict = (a.Data["data"].Text, a.Data["rev"].Int);
                }
                done?.Invoke(a);
            });
        }

        /// <summary>O jogador escolheu. O progresso trocado fica guardado em "saveBackup".</summary>
        public void Resolve(bool useServer)
        {
            if (!(Conflict is (string, int) c)) return;
            var (data, rev) = c;
            Conflict = null;
            store.SetText("saveBackup", useServer ? SaveData.Export(store) : data);
            if (useServer && !SaveData.Import(store, data)) return;
            store.Set("o_saveRev", rev);
            lastSaved = useServer ? data : null;
            SyncSave();
        }
    }
}
