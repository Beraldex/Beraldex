using System;
using System.Collections.Generic;
using System.Linq;
using FugaLotada.Core;
using FugaLotada.Online;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Ranking, amigos e desafios. Tudo aqui é opcional: sem servidor configurado, os botões nem aparecem,
    /// e nenhum pedido atrasa a campanha.
    /// </summary>
    public sealed partial class PrototypeApp
    {
        static readonly Json Json0 = Json.Null;
        OnlineClient online;
        string server;
        bool Online => online != null;
        /// <summary>O servidor de teste, no próprio PC.</summary>
        bool LocalServer => server != null && server.StartsWith("http://");

        // A tela aberta: os dados dela, o que falta chegar e o aviso do último botão.
        Json data = Json0;
        string failure, toast;
        float toastAt;
        bool loading, stale;
        int request;
        Action reload;
        Vector2 dragFrom;
        float scroll, scrollFrom, scrollMax;
        bool dragging;

        // Resultado da partida enviada.
        Json result = Json0;
        string resultError, sentId;

        // ---------------------------------------------------------------- ligação com o jogo

        void StartOnline()
        {
            Application.deepLinkActivated += Receive;
            StartCoroutine(WebTransport.FindServer(address =>
            {
                server = address;
                online = new OnlineClient(new WebTransport(this, address), store);
                online.Judged += OnJudged;
                // Convite que abriu o jogo: por link no celular e no navegador, ou -convite no PC.
                string from = WebTransport.Argument("convite") ?? Application.absoluteURL;
                if (!string.IsNullOrEmpty(from)) Receive(from);
                if (online.Joined) online.LoadMe();
                SyncOnline();
            }));
        }

        /// <summary>Guarda o convite. Ele só abre no menu, para nunca interromper uma partida.</summary>
        void Receive(string link)
        {
            bool typed = link.IndexOf("://", StringComparison.Ordinal) < 0;
            if (!typed && link.IndexOf("/c/", StringComparison.OrdinalIgnoreCase) < 0 && link.IndexOf("?c=", StringComparison.OrdinalIgnoreCase) < 0) return;
            string code = OnlineClient.Clean(link);
            if (code.Length != OnlineClient.CodeLength || store.GetText("o_seen") == code) return;
            store.SetText("o_invite", code);
            PlayerPrefs.Save();
        }

        void SyncOnline()
        {
            if (!Online || !online.Joined) return;
            online.SyncCampaign(progress);
            online.Flush();
            online.SyncCity(CityLook.Of(progress));
            if (screen == Screens.Menu) LoadSocial();
            if (screen == Screens.Menu) online.SyncSave(a => { if (online.Conflict.HasValue) PlayerPrefs.Save(); });
        }

        void UpdateOnline()
        {
            if (!Online || screen != Screens.Menu || info != Info.None) return;
            string code = store.GetText("o_invite");
            if (code.Length == 0) return;
            // Aberto uma vez; se a pessoa sair sem responder, o código continua valendo e pode ser digitado de novo.
            store.SetText("o_invite", "");
            store.SetText("o_seen", code);
            OpenInvite(code);
        }

        void OnJudged(OnlineClient.Pending item, Answer a)
        {
            PlayerPrefs.Save();
            if (item.Id != sentId) return;
            if (a.Ok) result = a.Data; else resultError = a.Error;
        }

        /// <summary>Sem conexão, o resultado fica na fila; a tela de vitória avisa depois de alguns segundos.</summary>
        bool Unsent => sentId != null && online.Outbox.Any(o => o.Id == sentId);

        string ErrorKey(string error)
        {
            // Longe das telas de código, "não encontrado" quer dizer que a amizade ou o resgate acabou.
            if (error == "unknown" && (screen == Screens.Visit || screen == Screens.Person || screen == Screens.Pick || screen == Screens.Rescue)) return "e_gone";
            switch (error)
            {
                case "offline": case "slow": case "unknown": case "expired": case "revoked": case "self": case "answered":
                case "version": case "invalid": case "week": case "limit": case "early": case "closed": case "auth": case "private": case "gifted": case "gifts": return "e_" + error;
                case "board": return "e_version";
                default: return "e_other";
            }
        }

        /// <summary>Carrega os dados da tela. Uma resposta que chega depois de trocar de tela é ignorada.</summary>
        void Fetch(Action<Action<Answer>> call, Action done = null)
        {
            int mine = ++request;
            loading = true;
            failure = null;
            stale = false;
            reload = () => Fetch(call, done);
            call(a =>
            {
                if (mine != request) return;
                loading = false;
                if (a.Ok) { data = a.Data; done?.Invoke(); } else failure = a.Error;
            });
        }

        /// <summary>Um botão que muda algo no servidor.</summary>
        void Do(Action<Action<Answer>> call, string ok, Action then = null)
        {
            int mine = request;
            call(a =>
            {
                PlayerPrefs.Save();
                Toast(T(a.Ok ? ok : ErrorKey(a.Error)));
                if (a.Ok && mine == request) then?.Invoke();
            });
        }

        void Toast(string text) { toast = text; toastAt = Time.unscaledTime; }

        void Go(Screens to)
        {
            screen = to;
            data = Json0;
            failure = null;
            loading = false;
            scroll = 0;
            request++;
        }

        Action afterJoin;
        Screens beforeJoin;

        /// <summary>Faz algo que precisa de perfil; se a pessoa ainda não participa, explica e pergunta antes.</summary>
        void Need(Action then)
        {
            if (online.Joined) { then(); return; }
            afterJoin = then;
            beforeJoin = screen;
            Go(Screens.Join);
        }

        // ---------------------------------------------------------------- navegação

        bool BackOnline()
        {
            switch (screen)
            {
                case var _ when typing != null: typing = null; return true;
                case Screens.Join: screen = beforeJoin; if (screen == Screens.Invite) reload?.Invoke(); return true;
                case Screens.Week: case Screens.Friends: OpenRanking(); return true;
                case Screens.Person: case Screens.Profile: case Screens.Duel: case Screens.Rescue: OpenFriends(); return true;
                case Screens.Visit: CloseRefuge(); Go(Screens.Person); return true;
                case Screens.Pick: if (!pickTo.IsNull) pickTo = Json0; else BackToGame(); return true;
                case Screens.Share: CloseShare(); return true;
                default: return false; // ranking e convite voltam para o menu
            }
        }

        /// <summary>O troféu do menu, discreto e só quando há servidor.</summary>
        void DrawTrophy(Rect r)
        {
            if (!Online) return;
            if (Button(r, "")) { OpenRanking(); return; }
            Icon(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20), "trofeu");
            if (FriendNews) Icon(Around(new Vector2(r.xMax - 4, r.y + 6), 52), "novo");
        }

        void DrawOnline()
        {
            if (screen != Screens.Visit) Shade(.86f);
            if (screen == Screens.Join) DrawJoin();
            else if (screen == Screens.Ranking) DrawRanking();
            else if (screen == Screens.Week) DrawWeek();
            else if (screen == Screens.Friends) DrawFriends();
            else if (screen == Screens.Person) DrawPerson();
            else if (screen == Screens.Profile) DrawProfile();
            else if (screen == Screens.Invite) DrawInvite();
            else if (screen == Screens.Duel) DrawDuel();
            else if (screen == Screens.Share) DrawShare();
            else if (screen == Screens.Visit) DrawVisit();
            else if (screen == Screens.Pick) DrawPick();
            else if (screen == Screens.Rescue) DrawRescue();
            if (LocalServer) Text(new Rect(0, height - 40, Width, 38), T("local_test"), new GUIStyle(tiny) { fontSize = 26 }, new Color(1, .8f, .3f));
            if (toast == null || Time.unscaledTime > toastAt + 3.5f) return;
            var r = new Rect(60, height - 340, Width - 120, 130);
            Slab(r, new Color(.1f, .13f, .17f, .98f));
            Text(new Rect(r.x + 20, r.y, r.width - 40, r.height), toast, small);
        }

        void Header(string key) => Text(new Rect(0, 40, Width, 110), T(key), title);

        bool BackButton(float width = 380)
        {
            if (!Button(new Rect(60, height - 185, width, 125), T("back"))) return false;
            if (!BackOnline()) OpenMenu();
            return true;
        }

        /// <summary>Carregando ou falhou: mostra o estado e, se for o caso, o botão de tentar de novo. True quando há dados para mostrar.</summary>
        bool Ready(float y)
        {
            if (failure != null)
            {
                Text(new Rect(100, y, Width - 200, 170), T(ErrorKey(failure)), label, Soft);
                if (Button(new Rect(Width / 2 - 210, y + 190, 420, 110), T("again"))) reload?.Invoke();
                return false;
            }
            if (!data.IsNull) return true;
            Text(new Rect(100, y, Width - 200, 100), T("loading"), label, Soft);
            return false;
        }

        /// <summary>Lista que rola com o dedo ou a roda do mouse. draw desenha a partir de y = 0 e devolve a altura usada.</summary>
        void Scroll(Rect view, Func<float, float> draw)
        {
            var e = Event.current;
            if (GUI.enabled && view.Contains(e.mousePosition))
            {
                if (e.type == EventType.ScrollWheel) { scroll += e.delta.y * 30; e.Use(); }
                if (e.type == EventType.MouseDown) { dragFrom = e.mousePosition; scrollFrom = scroll; dragging = false; }
            }
            if (GUI.enabled && e.type == EventType.MouseDrag && view.Contains(dragFrom) && scrollMax > 0)
            {
                // Arrastar rola e desiste do botão que estava sob o dedo.
                if (Mathf.Abs(e.mousePosition.y - dragFrom.y) > 18) dragging = true;
                if (dragging) { GUIUtility.hotControl = 0; scroll = scrollFrom - (e.mousePosition.y - dragFrom.y); }
            }
            scroll = Mathf.Clamp(scroll, 0, scrollMax);
            GUI.BeginGroup(view);
            float used = draw(-scroll);
            GUI.EndGroup();
            scrollMax = Mathf.Max(0, used + scroll - view.height);
            if (scrollMax <= 0) return;
            float bar = view.height * view.height / (view.height + scrollMax);
            Icon(new Rect(view.xMax - 8, view.y + (view.height - bar) * scroll / scrollMax, 6, bar), null, new Color(1, 1, 1, .35f));
        }

        static readonly string[] AvatarIcons = { "pessoa", "onibus", "caveira", "estrela", "raio", "chave", "alarme", "alvo" };
        static readonly Color[] AvatarColors =
        {
            new Color(.16f, .42f, .72f), new Color(.70f, .34f, .10f), new Color(.38f, .10f, .12f), new Color(.30f, .22f, .52f),
            new Color(.12f, .45f, .30f), new Color(.45f, .38f, .10f), new Color(.52f, .16f, .34f), new Color(.20f, .26f, .32f)
        };

        void Avatar(Rect r, int avatar, int frame)
        {
            avatar = Mathf.Clamp(avatar, 0, AvatarIcons.Length - 1);
            if (frame > 0) Icon(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), "disco", frame == 2 ? new Color(1, .78f, .25f) : new Color(.75f, .8f, .87f));
            Icon(r, "disco", AvatarColors[avatar]);
            float s = r.width * .58f;
            Icon(new Rect(r.center.x - s / 2, r.center.y - s / 2, s, s), AvatarIcons[avatar]);
        }

        void Avatar(Rect r, Json who) => Avatar(r, who["avatar"].Int, who["frame"].Int);

        string Span(long seconds)
        {
            seconds = Math.Max(0, seconds);
            return seconds >= 86400 ? T("days", seconds / 86400, seconds % 86400 / 3600) : T("hours", seconds / 3600, seconds % 3600 / 60);
        }

        long Left(long at) => (long)(OnlineClient.Unix(at) - online.ServerNow).TotalSeconds;

        /// <summary>Dia e hora no relógio de quem joga.</summary>
        string LocalTime(long unix)
        {
            var at = OnlineClient.Unix(unix) + (DateTime.Now - DateTime.UtcNow);
            at = at.AddSeconds(30);
            return (at.DayOfWeek == DayOfWeek.Sunday ? T("wd0") : T("wd1")) + " " + at.ToString("HH:mm");
        }

        bool Tab(Rect r, string key, bool on)
        {
            bool pressed = Button(r, T(key), new GUIStyle(button) { fontSize = 40 });
            if (on) Icon(new Rect(r.x + 24, r.yMax - 12, r.width - 48, 6), null, Orange);
            return pressed && !on;
        }

        // ---------------------------------------------------------------- participar

        void DrawJoin()
        {
            Header("join_t");
            Icon(Around(new Vector2(Width / 2 - 90, 290), 150), "trofeu");
            Icon(Around(new Vector2(Width / 2 + 90, 290), 150), "amigos");
            Text(new Rect(90, 390, Width - 180, 640), T("join"), label);
            if (failure != null) Text(new Rect(90, 1040, Width - 180, 110), T(ErrorKey(failure)), small, new Color(1, .7f, .4f));
            if (Button(new Rect(190, 1170, 700, 150), T(loading ? "loading" : "join_yes"), action) && !loading)
            {
                loading = true;
                failure = null;
                online.Join(a =>
                {
                    loading = false;
                    PlayerPrefs.Save();
                    if (!a.Ok) { failure = a.Error; return; }
                    if (screen != Screens.Join) return;
                    screen = beforeJoin;
                    SyncOnline();
                    afterJoin?.Invoke();
                });
            }
            if (Button(new Rect(190, 1345, 700, 120), T("join_no")) && !BackOnline()) OpenMenu();
            if (Button(new Rect(190, 1490, 700, 100), T("recover"), new GUIStyle(button) { fontSize = 38 })) AskCode(true);
            DrawTyping();
        }

        // ---------------------------------------------------------------- ranking

        string scope = "global", period = "week";
        int rankPage;

        void OpenRanking()
        {
            CloseRefuge();
            Go(Screens.Ranking);
            if (!online.Joined) { beforeJoin = Screens.Menu; afterJoin = OpenRanking; Go(Screens.Join); return; }
            LoadRanking(0);
        }

        void LoadRanking(int page)
        {
            rankPage = page;
            scroll = 0;
            int mine = ++request;
            data = Json0;
            loading = true;
            failure = null;
            reload = () => LoadRanking(page);
            online.Ranking(scope, period, page, (a, old) =>
            {
                if (mine != request) return;
                loading = false;
                stale = old;
                if (a.Ok) data = a.Data; else failure = a.Error;
            });
        }

        void DrawRanking()
        {
            Header("ranking");
            if (Button(new Rect(Width - 330, 58, 290, 84), T("how"), new GUIStyle(button) { fontSize = 34 })) info = Info.Rules;
            if (Button(new Rect(40, 58, 84, 84), "")) { Go(Screens.Friends); OpenFriends(); return; }
            Icon(new Rect(50, 68, 64, 64), "amigos");
            if (FriendNews) Icon(Around(new Vector2(120, 64), 48), "novo");

            if (Tab(new Rect(40, 170, 495, 92), "global", scope == "global")) { scope = "global"; LoadRanking(0); }
            if (Tab(new Rect(545, 170, 495, 92), "friends", scope == "friends")) { scope = "friends"; LoadRanking(0); }
            if (Tab(new Rect(40, 272, 328, 92), "weekly", period == "week")) { period = "week"; LoadRanking(0); }
            if (Tab(new Rect(376, 272, 328, 92), "last_week", period == "last")) { period = "last"; LoadRanking(0); }
            if (Tab(new Rect(712, 272, 328, 92), "alltime", period == "all")) { period = "all"; LoadRanking(0); }

            float bottom = height - 215;
            if (Ready(640))
            {
                string line;
                if (period == "all") { var (local, kept) = progress.StarTotals(); line = T("all_info", kept, local) + (kept < local ? "\n" + T("all_old") : ""); }
                else line = period == "last" ? T("week_over") : T("closes", Span(Left(data["ends"].Long)), LocalTime(data["ends"].Long));
                Text(new Rect(50, 376, Width - 100, period == "all" ? 116 : 56), line, tiny, Soft);
                if (stale) Text(new Rect(50, period == "all" ? 484 : 428, Width - 100, 50), T("stale"), tiny, new Color(1, .7f, .4f));

                // A minha posição fica sempre à vista.
                var me = data["me"];
                var mine = new Rect(30, bottom - 130, Width - 60, 118);
                Slab(mine, new Color(.42f, .24f, .06f, .96f));
                if (me.IsNull) Text(mine, T("no_score"), label);
                else
                {
                    RankRow(new Rect(mine.x, mine.y, mine.width, 74), me);
                    Text(new Rect(mine.x + 20, mine.y + 70, mine.width - 40, 42), data["next"].Int > 0 ? T("gap", Points(data["next"].Int)) : T("leader"), tiny, new Color(1, .88f, .6f));
                }
                float y = period == "all" ? 540 : 482;
                var rows = data["rows"].Items;
                if (rows.Count == 0) Text(new Rect(100, y + 120, Width - 200, 160), T(scope == "friends" ? "empty_friends" : period == "last" ? "empty_last" : "empty_week"), label, Soft);
                else Scroll(new Rect(30, y, Width - 60, bottom - 145 - y), DrawRows);
            }

            if (BackButton(300)) return;
            int pages = Math.Max(1, data["pages"].Int);
            if (pages > 1)
            {
                if (Button(new Rect(375, height - 185, 90, 125), "<") && rankPage > 0) { LoadRanking(rankPage - 1); return; }
                Text(new Rect(465, height - 185, 110, 125), rankPage + 1 + "/" + pages, small);
                if (Button(new Rect(575, height - 185, 90, 125), ">") && rankPage < pages - 1) { LoadRanking(rankPage + 1); return; }
            }
            if (Button(new Rect(pages > 1 ? 680 : 480, height - 185, pages > 1 ? 340 : 540, 125), T("week_play"), new GUIStyle(action) { fontSize = pages > 1 ? 46 : 56 })) OpenWeek();
        }

        string Points(int n) => period == "all" ? n + " \u2605" : n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');

        /// <summary>Pódio na primeira página, depois a lista; quem está fora dela vê também os vizinhos.</summary>
        float DrawRows(float y)
        {
            const float w = Width - 60;
            var rows = data["rows"].Items;
            int skip = 0;
            if (rankPage == 0)
            {
                skip = Math.Min(3, rows.Count);
                int[] order = { 1, 0, 2 };
                for (int k = 0; k < 3; k++)
                {
                    int i = order[k];
                    if (i >= rows.Count) continue;
                    var r = rows[i];
                    float x = w / 2 + (k - 1) * 325, size = i == 0 ? 150 : 118, step = i == 0 ? 0 : i == 1 ? 45 : 65;
                    var color = r["pos"].Int == 1 ? new Color(1, .8f, .25f) : r["pos"].Int == 2 ? new Color(.82f, .87f, .93f) : new Color(.87f, .55f, .3f);
                    Slab(new Rect(x - 152, y + 95 + step, 304, 255 - step), r["me"].Bool ? new Color(.42f, .24f, .06f, .96f) : new Color(.12f, .15f, .19f, .95f));
                    if (r["hidden"].Bool) Avatar(Around(new Vector2(x, y + 90 + step), size), 7, 0); else Avatar(Around(new Vector2(x, y + 90 + step), size), r);
                    Icon(Around(new Vector2(x + size * .42f, y + 40 + step), 58), "disco", color);
                    Text(Around(new Vector2(x + size * .42f, y + 40 + step), 58), r["pos"].Int.ToString(), label, Color.white);
                    Text(new Rect(x - 148, y + 90 + step + size / 2, 296, 46), Name(r), new GUIStyle(tiny) { wordWrap = false, clipping = TextClipping.Clip });
                    Text(new Rect(x - 148, y + 132 + step + size / 2, 296, 56), Points(r["score"].Int), number, color);
                }
                y += 366;
            }
            bool there = false;
            for (int i = 0; i < rows.Count; i++)
            {
                there |= rows[i]["me"].Bool;
                if (i < skip) continue;
                RankRow(new Rect(0, y, w, 80), rows[i], true);
                y += 88;
            }
            var near = data["near"].Items;
            if (there || near.Count < 2) return y;
            Text(new Rect(0, y, w, 60), T("around"), small, Orange);
            y += 64;
            foreach (var r in near) { RankRow(new Rect(0, y, w, 80), r, true); y += 88; }
            return y;
        }

        string Name(Json r) => r["hidden"].Bool ? T("hidden_player") : r["me"].Bool ? T("you") : r["nick"].Text;

        void RankRow(Rect r, Json row, bool back = false)
        {
            if (back) Slab(r, row["me"].Bool ? new Color(.42f, .24f, .06f, .96f) : new Color(.12f, .15f, .19f, .95f));
            Text(new Rect(r.x + 8, r.y, 120, r.height), row["pos"].Int + (language == 0 ? "" : "\u00ba"), new GUIStyle(label) { fontSize = 42 }, Soft);
            if (row["hidden"].Bool) Avatar(Around(new Vector2(r.x + 170, r.center.y), 62), 7, 0); else Avatar(Around(new Vector2(r.x + 170, r.center.y), 62), row);
            Text(new Rect(r.x + 225, r.y, 480, r.height), Name(row), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip });
            Text(new Rect(r.xMax - 290, r.y, 265, r.height), Points(row["score"].Int), new GUIStyle(number) { alignment = TextAnchor.MiddleRight, fontSize = 52 });
        }

        void DrawRules()
        {
            Shade(.7f);
            var box = new Rect(50, height / 2 - 640, Width - 100, 1280);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x, box.y + 30, box.width, 110), T("how"), title);
            Text(new Rect(box.x + 60, box.y + 150, box.width - 120, 960), T("how_text", Boards.PerStar, Boards.PerCombo, Boards.MaxCombo, Boards.PerQuiet, Boards.MaxQuiet),
                new GUIStyle(small) { alignment = TextAnchor.UpperLeft, fontSize = 40 });
            if (Button(new Rect(Width / 2 - 210, box.yMax - 145, 420, 110), T("ok"), action)) info = Info.None;
        }

        // ---------------------------------------------------------------- tabuleiros da semana

        /// <summary>A competição abre depois do tutorial.</summary>
        const int WeekFrom = 4;

        void OpenWeek()
        {
            Go(Screens.Week);
            Fetch(online.Week);
        }

        void DrawWeek()
        {
            Text(new Rect(40, 40, 700, 110), T("week_t"), title);
            if (Button(new Rect(Width - 330, 58, 290, 84), T("how"), new GUIStyle(button) { fontSize = 34 })) info = Info.Rules;
            bool open = progress.Unlocked > WeekFrom;
            if (Ready(640))
            {
                Text(new Rect(50, 165, Width - 100, 56), T("closes", Span(Left(data["ends"].Long)), LocalTime(data["ends"].Long)), small, Soft);
                var boards = data["boards"].Items;
                bool fits = data["rules"].Int == Boards.Rules;
                int total = data["mine"].Items.Sum(m => m["score"].Int), last = data["last"].Items.Sum(m => m["score"].Int);
                for (int i = 0; i < boards.Count; i++)
                {
                    var card = new Rect(50, 245 + i * 186, Width - 100, 172);
                    GUI.Box(card, GUIContent.none, panel);
                    var mine = data["mine"].Items.FirstOrDefault(m => m["board"].Int == i);
                    Text(new Rect(card.x + 30, card.y + 18, 560, 70), T("board", i + 1), new GUIStyle(number) { alignment = TextAnchor.MiddleLeft }, Orange);
                    for (int s = 0; s <= i; s++) Icon(new Rect(card.x + 330 + s * 40, card.y + 36, 36, 36), "caveira", new Color(1, .45f - s * .06f, .3f));
                    Text(new Rect(card.x + 30, card.y + 90, 640, 60), mine == null ? T("board_none") : mine["score"].Int + "   " + T("board_parts", mine["stars"].Int, mine["combo"].Int),
                        new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, mine == null ? Soft : Color.white);
                    bool old = GUI.enabled;
                    GUI.enabled = old && open && fits;
                    if (Button(new Rect(card.xMax - 280, card.y + 26, 250, 120), T(mine == null ? "play" : "replay"), mine == null ? action : button))
                    {
                        GUI.enabled = old;
                        boardWeek = data["week"].Int;
                        boardIndex = i;
                        Play(new Board(boards[i]["number"].Int, boards[i]["seed"].Int), Mode.Weekly);
                        return;
                    }
                    GUI.enabled = old;
                }
                float y = 245 + 5 * 186 + 5;
                Text(new Rect(0, y, Width, 90), T("total", total), title, new Color(1, .85f, .35f));
                if (last > 0) Text(new Rect(0, y + 88, Width, 50), T("last_total", last), small, Soft);
                string note = !fits ? T("e_version") : !open ? T("week_wait", WeekFrom) : online.Outbox.Count > 0 ? T("waiting", online.Outbox.Count) : T("no_helps");
                Text(new Rect(80, y + 140, Width - 160, 90), note, small, open && fits ? Soft : new Color(1, .7f, .4f));
            }
            if (BackButton()) return;
            if (Button(new Rect(470, height - 185, 550, 125), T("see_ranking"), new GUIStyle(action) { fontSize = 56 })) { period = "week"; OpenRanking(); }
        }

        // ---------------------------------------------------------------- amigos

        Json duels = Json0, person = Json0;

        void OpenFriends()
        {
            Go(Screens.Friends);
            duels = Json0;
            Fetch(online.Friends);
            online.Challenges(a => { if (a.Ok) duels = a.Data; });
            LoadSocial();
        }

        void DrawFriends()
        {
            Header("friends");
            var me = online.Me;
            // Com a janela do código aberta, nada atrás dela recebe toques.
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && typing == null;
            if (Button(new Rect(40, 58, 84, 84), "")) { screen = Screens.Profile; scroll = 0; return; }
            Avatar(new Rect(50, 68, 64, 64), me);
            if (Button(new Rect(50, 175, 485, 120), T("invite"), new GUIStyle(action) { fontSize = 50 })) ShareInvite();
            if (Button(new Rect(545, 175, 485, 120), T("enter_code"))) AskCode(false);
            if (Ready(640)) Scroll(new Rect(30, 320, Width - 60, height - 320 - 215), DrawFriendList);
            BackButton();
            GUI.enabled = enabled;
            DrawTyping();
        }

        float DrawFriendList(float y)
        {
            const float w = Width - 60;
            var left = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip };
            void Section(string key) { Text(new Rect(10, y, w, 70), T(key), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }, Orange); y += 74; }
            if (Social["gifts"].Int > 0)
            {
                if (Button(new Rect(0, y, w, 104), T("gift_take", Social["gifts"].Int), new GUIStyle(action) { fontSize = 46 })) { TakeGifts(); return y; }
                y += 118;
            }
            Section("rescue");
            y = DrawRescueList(y, w) + 14;
            Section("duels");
            var list = duels["list"].Items;
            if (list.Count == 0) { Text(new Rect(20, y, w - 40, 90), T("no_duels"), small, Soft); y += 100; }
            foreach (var d in list)
            {
                var r = new Rect(0, y, w, 112);
                if (Button(r, "")) { OpenDuel(d["code"].Text); return y; }
                var other = Rival(d);
                if (other.IsNull) Icon(Around(new Vector2(62, r.center.y), 76), "alvo"); else Avatar(Around(new Vector2(62, r.center.y), 76), other["who"].IsNull ? other : other["who"]);
                Text(new Rect(120, y + 6, w - 420, 52), other.IsNull ? T("duel") : other["who"].IsNull ? other["nick"].Text : other["who"]["nick"].Text, left);
                Text(new Rect(120, y + 56, w - 420, 46), BoardName(d) + ". " + (d["status"].Text == "open" ? T("duel_left", Span(Left(d["expires"].Long))) : T("duel_over")), new GUIStyle(left) { fontSize = 32 }, Soft);
                Text(new Rect(w - 420, y, 400, 112), DuelStatus(d), new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, new Color(1, .85f, .45f));
                y += 122;
            }
            y += 14;
            Section("friends");
            if (data["friends"].Items.Count == 0) { Text(new Rect(20, y, w - 40, 100), T("no_friends"), small, Soft); y += 110; }
            foreach (var f in data["friends"].Items)
            {
                if (Button(new Rect(0, y, w, 96), "")) { person = f; Go(Screens.Person); return y; }
                Avatar(Around(new Vector2(62, y + 48), 70), f);
                Text(new Rect(120, y, w - 220, 96), f["nick"].Text, left);
                Text(new Rect(w - 90, y, 70, 96), "...", label, Soft);
                y += 106;
            }
            if (data["invites"].Items.Count > 0)
            {
                y += 14;
                Section("open_invites");
                foreach (var i in data["invites"].Items)
                {
                    Slab(new Rect(0, y, w, 96), new Color(.12f, .15f, .19f, .95f));
                    Text(new Rect(24, y + 4, 520, 48), i["code"].Text, left);
                    Text(new Rect(24, y + 48, 620, 44), T("invite_left", Span(Left(i["expires"].Long)), i["accepted"].Int), new GUIStyle(left) { fontSize = 32 }, Soft);
                    string code = i["code"].Text;
                    if (Button(new Rect(w - 280, y + 10, 260, 76), T("cancel"))) Do(d => online.Revoke(code, d), "done", OpenFriends);
                    y += 106;
                }
            }
            if (data["blocked"].Items.Count > 0)
            {
                y += 14;
                Section("blocked_list");
                foreach (var b in data["blocked"].Items)
                {
                    Text(new Rect(24, y, 600, 90), b["nick"].Text, left, Soft);
                    string handle = b["handle"].Text;
                    if (Button(new Rect(w - 320, y + 7, 300, 76), T("unblock"))) Do(d => online.Friend(handle, "unblock", d), "done", OpenFriends);
                    y += 98;
                }
            }
            return y;
        }

        // ---------------------------------------------------------------- digitar um código

        string typing;      // o texto sendo digitado, ou null
        bool typingRecovery;

        void AskCode(bool recovery)
        {
            typingRecovery = recovery;
            if (Partilha.Asks) Typed(Partilha.Ask(T("code_ask"), ""));
            else typing = "";
        }

        void Typed(string text)
        {
            typing = null;
            if (string.IsNullOrEmpty(text)) return;
            string code = OnlineClient.Clean(text);
            if (code.Length != (typingRecovery ? 20 : OnlineClient.CodeLength)) { Toast(T(OnlineClient.CodesIn(text).Count > 1 ? "code_many" : "code_bad")); return; }
            if (!typingRecovery) { OpenInvite(code); return; }
            Do(d => online.Recover(code, d), "recovered", OpenProfileAfterRecovery);
        }

        /// <summary>De um texto colado, mostra no campo só o código que ele traz.</summary>
        string Pasted(string text)
        {
            string code = OnlineClient.Clean(text);
            return code.Length == (typingRecovery ? 20 : OnlineClient.CodeLength) ? code : (text ?? "").Replace("\r", "").Replace('\n', ' ').Trim();
        }

        void OpenProfileAfterRecovery() { socialData = Json0; Go(Screens.Profile); online.SaveOn = true; online.SyncSave(); }

        void DrawTyping()
        {
            if (typing == null) return;
            Shade(.8f);
            var box = new Rect(60, height * .22f, Width - 120, 480);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x + 40, box.y + 30, box.width - 80, 90), T("code_ask"), label);
            var field = new GUIStyle(label) { fontSize = 52, wordWrap = false, clipping = TextClipping.Clip };
            Slab(new Rect(box.x + 40, box.y + 140, box.width - 260, 110), new Color(.02f, .03f, .04f, 1));
            GUI.SetNextControlName("codigo");
            string before = typing;
            typing = GUI.TextField(new Rect(box.x + 50, box.y + 145, box.width - 280, 100), typing, 600, field);
            if (typing.Length > before.Length + 1) typing = Pasted(typing);
            GUI.FocusControl("codigo");
            if (Button(new Rect(box.xMax - 210, box.y + 140, 170, 110), T("paste"))) typing = Pasted(GUIUtility.systemCopyBuffer);
            if (Button(new Rect(box.x + 40, box.y + 300, 380, 130), T("cancel"))) { typing = null; return; }
            if (Button(new Rect(box.x + 440, box.y + 300, box.width - 480, 130), T("open"), action)) Typed(typing);
        }

        // ---------------------------------------------------------------- perfil

        string recoveryCode;
        bool deleting;

        void DrawProfile()
        {
            if (!online.Joined) { OpenMenu(); return; }
            Header("profile");
            if (online.Conflict is (string, int) c) { DrawConflict(c.Item1); return; }
            if (recoveryCode != null || deleting)
            {
                Text(new Rect(90, 420, Width - 180, 560), deleting ? T("delete_sure") : T("recovery_info", recoveryCode), label);
                if (!deleting)
                {
                    if (Button(new Rect(190, 1010, 330, 130), T("copy"))) { Partilha.Copy(recoveryCode); Toast(T("s_copied")); }
                    if (Button(new Rect(560, 1010, 330, 130), T("ok"), action)) recoveryCode = null;
                    return;
                }
                if (Button(new Rect(190, 1010, 330, 130), T("yes"))) { deleting = false; Do(online.DeleteMe, "done", OpenMenu); return; }
                if (Button(new Rect(560, 1010, 330, 130), T("no"), action)) deleting = false;
                return;
            }
            Scroll(new Rect(40, 170, Width - 80, height - 170 - 215), DrawProfileList);
            BackButton();
        }

        float DrawProfileList(float y)
        {
            const float w = Width - 80;
            var me = online.Me;
            Avatar(Around(new Vector2(110, y + 100), 170), me);
            Text(new Rect(220, y + 10, w - 230, 80), me["nick"].Text, new GUIStyle(number) { alignment = TextAnchor.MiddleLeft });
            if (Button(new Rect(220, y + 98, 560, 88), T("new_nick"), new GUIStyle(button) { fontSize = 38 })) online.ChangeMe("nick", 1);
            y += 220;
            for (int i = 0; i < AvatarIcons.Length; i++)
            {
                var r = Around(new Vector2(62 + i * 125, y + 55), 100);
                if (me["avatar"].Int == i) Icon(Around(r.center, 116), "disco", Orange);
                Avatar(r, i, 0);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { int a = i; sfx.Play("clique"); online.ChangeMe("avatar", a); }
            }
            y += 140;
            foreach (var (key, field) in new[] { ("vis", "visibility"), ("inv", "invites") })
            {
                Text(new Rect(0, y, w, 60), T(key), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Orange);
                string[] options = { "all", "friends", "none" };
                for (int i = 0; i < 3; i++)
                    if (Tab(new Rect(i * 335, y + 62, 325, 92), "opt_" + options[i], me[field].Text == options[i])) { string v = options[i], f = field; online.ChangeMe(f, v); }
                y += 185;
            }
            DrawVisits(new Rect(0, y, w, 300));
            y += 315;
            if (Button(new Rect(0, y, w, 100), T(online.SaveOn ? "save_on" : "save_off"))) { online.SaveOn = !online.SaveOn; online.SyncSave(); PlayerPrefs.Save(); }
            y += 115;
            if (Button(new Rect(0, y, w, 100), T("recovery"))) online.NewRecoveryCode(a => { if (a.Ok) recoveryCode = a.Data["code"].Text; else Toast(T(ErrorKey(a.Error))); });
            y += 115;
            if (Button(new Rect(0, y, w, 100), T(metrics.On ? "metrics_on" : "metrics_off"))) { metrics.On = !metrics.On; if (!metrics.On) metrics.Clear(); PlayerPrefs.Save(); }
            y += 108;
            Text(new Rect(10, y, w - 20, 170), T("metrics_info", Metrics.Names.Where(n => n != "quit").Select(n => (object)metrics.Of(n)).ToArray().Insert(1, metrics.Of("quit"))), tiny, Soft);
            y += 185;
            if (Button(new Rect(0, y, w, 100), T("delete"), new GUIStyle(button) { normal = { textColor = new Color(1, .55f, .5f), background = button.normal.background } })) deleting = true;
            return y + 110;
        }

        /// <summary>Dois progressos diferentes: ninguém é trocado sem a pessoa escolher.</summary>
        void DrawConflict(string there)
        {
            Text(new Rect(90, 230, Width - 180, 230), T("conflict"), label);
            string Sum(string data) { var s = SaveData.Summary(data); return T("conflict_sum", s.level, s.stars, s.coins); }
            for (int i = 0; i < 2; i++)
            {
                var box = new Rect(60 + i * 490, 490, 470, 560);
                GUI.Box(box, GUIContent.none, panel);
                Text(new Rect(box.x, box.y + 25, box.width, 80), T(i == 0 ? "conflict_here" : "conflict_there"), number, Orange);
                Text(new Rect(box.x, box.y + 120, box.width, 260), Sum(i == 0 ? SaveData.Export(store) : there), label);
                if (!Button(new Rect(box.x + 60, box.yMax - 150, box.width - 120, 115), T("yes"), action)) continue;
                online.Resolve(i == 1);
                PlayerPrefs.Save();
                OpenMenu();
                return;
            }
        }

        // ---------------------------------------------------------------- convite recebido

        string inviteCode;

        void OpenInvite(string code)
        {
            CloseRefuge();
            inviteCode = code;
            Go(Screens.Invite);
            Fetch(d => online.Preview(code, d));
        }

        void DrawInvite()
        {
            if (Ready(640))
            {
                bool friend = data["kind"].Text == "friend";
                string status = data["status"].Text, nick = data["from"]["nick"].Text;
                Header(friend ? "friends" : "duel");
                Avatar(Around(new Vector2(Width / 2, 360), 240), data["from"]);
                Text(new Rect(60, 510, Width - 120, 170), T(friend ? "friend_from" : "duel_from", nick), new GUIStyle(title) { fontSize = 72 });
                bool open = status == "open";
                Text(new Rect(100, 700, Width - 200, 250), open || (!friend && status == "self") ? T(friend ? "friend_info" : "duel_rule") : status == "friends" ? T("already") : T(ErrorKey(status)), label, Soft);
                if (friend && open)
                {
                    if (Button(new Rect(190, 990, 700, 150), T("accept"), action))
                        Need(() => { metrics.Count("inviteAccepted"); Do(d => online.Accept(inviteCode, d), "accepted", OpenFriends); });
                    if (Button(new Rect(190, 1165, 700, 120), T("decline")))
                    {
                        // Recusar sem perfil não precisa avisar ninguém.
                        if (!online.Joined) { OpenMenu(); return; }
                        Do(d => online.Decline(inviteCode, d), "declined", OpenMenu);
                    }
                }
                else if (!friend && (open || status == "self") && Button(new Rect(190, 990, 700, 150), T("open"), action))
                    Need(() => { metrics.Count("challengeOpen"); OpenDuel(inviteCode); });
            }
            if (Button(new Rect(60, height - 185, 380, 125), T("later"))) OpenMenu();
        }

        // ---------------------------------------------------------------- desafios

        string duelCode;

        void OpenDuel(string code)
        {
            duelCode = code;
            Go(Screens.Duel);
            Fetch(d => online.ChallengeOf(code, d));
        }

        static Json Mine(Json d) => d["results"].Items.FirstOrDefault(r => r["me"].Bool) ?? Json0;
        /// <summary>Contra quem eu jogo: quem criou o desafio ou, no meu, quem respondeu melhor.</summary>
        static Json Rival(Json d) => d["results"].Items.FirstOrDefault(r => !r["me"].Bool && (d["mine"].Bool || d["rematch"].Bool || r["owner"].Bool))
            ?? (!d["to"].IsNull ? d[d["mine"].Bool ? "to" : "from"] : Json0);

        /// <summary>De onde veio o tabuleiro do desafio.</summary>
        string BoardName(Json d) => T(d["seed"].Int < 0 ? "board_level" : d["rematch"].Bool ? "board_rematch" : "board_week", d["number"].Int);

        readonly Dictionary<string, int> ceilings = new Dictionary<string, int>();

        /// <summary>A marca é a maior que o tabuleiro permite? Então só dá para igualar.</summary>
        bool IsTop(Json d, int score)
        {
            if (d["rules"].Int != Boards.Rules) return false;
            var on = new Board(d["number"].Int, d["seed"].Int);
            string print = d["print"].Text;
            if (!ceilings.TryGetValue(print, out int top)) ceilings[print] = top = Boards.Ceiling(on.Build(print) ?? on.Build());
            return score >= top;
        }

        static bool IsDraw(Json d)
        {
            Json me = Mine(d)["part"], theirs = Rival(d)["part"];
            return !me.IsNull && !theirs.IsNull && me["score"].Int == theirs["score"].Int;
        }

        string DuelStatus(Json d)
        {
            Json me = Mine(d)["part"], other = Rival(d);
            var theirs = other["part"];
            if (me.IsNull && !theirs.IsNull) return T(IsTop(d, theirs["score"].Int) ? "duel_match" : "duel_target", theirs["score"].Int);
            if (theirs.IsNull) return T("duel_wait");
            int a = me["score"].Int, b = theirs["score"].Int;
            return a > b ? T("duel_win") : a < b ? T("duel_lose", other["who"]["nick"].Text) : T("duel_draw");
        }

        void DrawDuel()
        {
            Header("duel");
            if (Ready(640))
            {
                var d = data;
                bool open = d["status"].Text == "open", mineOnly = d["mine"].Bool && !d["rematch"].Bool, fits = d["rules"].Int == Boards.Rules;
                Text(new Rect(60, 150, Width - 120, 60), BoardName(d) + ". " + (open ? T("duel_left", Span(Left(d["expires"].Long))) : T(d["status"].Text == "revoked" ? "e_revoked" : "duel_over")), small, Soft);
                Text(new Rect(40, 220, Width - 80, 100), DuelStatus(d), new GUIStyle(title) { fontSize = 78 }, Orange);
                Side(new Rect(50, 350, 480, 600), T("you"), online.Me, Mine(d));
                var rival = Rival(d);
                var who = rival["who"].IsNull ? rival : rival["who"];
                Side(new Rect(550, 350, 480, 600), who.IsNull ? "?" : who["nick"].Text, who, rival);
                Text(new Rect(80, 970, Width - 160, 170), T(fits ? "duel_rule" : "e_version"), small, fits ? Soft : new Color(1, .7f, .4f));

                float y = 1160;
                // No empate o próximo passo é um tabuleiro novo; tentar de novo só aparece se ainda der para passar a marca.
                bool draw = IsDraw(d), linked = mineOnly && d["to"].IsNull;
                if (draw && Button(new Rect(190, y, 700, 140), T("rematch_new"), new GUIStyle(action) { fontSize = 54 })) Rematch();
                if (draw && open && !mineOnly && fits && !IsTop(d, Mine(d)["part"]["score"].Int) && Button(new Rect(190, y + 160, 700, 115), T("replay"))) { PlayDuel(d); return; }
                if (draw && open && linked && Button(new Rect(190, y + 160, 700, 115), T("share"))) { ShareDuel(d); return; }
                if (!draw && open && !mineOnly && fits && Button(new Rect(190, y, 700, 140), T(Mine(d).IsNull ? "duel_play" : "replay"), action)) { PlayDuel(d); return; }
                if (!draw && open && linked && Button(new Rect(190, y, 700, 140), T("share"), action)) { ShareDuel(d); return; }
                if (!draw && !Mine(d).IsNull && !rival["part"].IsNull && Button(new Rect(190, y + 160, 700, 115), T("rematch"))) Rematch();
                if (open && d["mine"].Bool && Button(new Rect(190, y + 290, 700, 95), T("cancel"), new GUIStyle(button) { fontSize = 38 })) { string code = duelCode; Do(x => online.Revoke(code, x), "done", OpenFriends); }
            }
            BackButton();
        }

        /// <summary>Pede um tabuleiro novo contra a mesma pessoa. Pedir de novo devolve a mesma revanche.</summary>
        void Rematch()
        {
            string key = "revanche-" + duelCode + "-" + online.Me["nick"].Text;
            online.Rematch(duelCode, key, a => { if (a.Ok) { OpenDuel(a.Data["code"].Text); Toast(T("rematch_ready")); } else Toast(T(ErrorKey(a.Error))); });
        }

        void PlayDuel(Json d)
        {
            var on = new Board(d["number"].Int, d["seed"].Int);
            var level = on.Build(d["print"].Text);
            if (level == null) Toast(T("e_version"));
            else Play(on, Mode.Challenge, level);
        }

        void ShareDuel(Json d)
        {
            var part = Mine(d)["part"];
            var on = new Board(d["number"].Int, d["seed"].Int);
            var level = on.Build(d["print"].Text) ?? on.Build();
            OpenShare(DuelMessage(level, part["combo"].Int, part["score"].Int), d["url"].Text, d["code"].Text, () => OpenDuel(duelCode));
        }

        void Side(Rect box, string name, Json who, Json result)
        {
            GUI.Box(box, GUIContent.none, panel);
            if (!who.IsNull) Avatar(Around(new Vector2(box.center.x, box.y + 105), 140), who); else Icon(Around(new Vector2(box.center.x, box.y + 105), 140), "disco", new Color(.2f, .24f, .29f));
            Text(new Rect(box.x + 10, box.y + 185, box.width - 20, 60), name, new GUIStyle(small) { wordWrap = false, clipping = TextClipping.Clip });
            var p = result["part"];
            if (p.IsNull) { Text(new Rect(box.x + 20, box.y + 290, box.width - 40, 160), T("board_none"), label, Soft); return; }
            Text(new Rect(box.x, box.y + 240, box.width, 110), p["score"].Int.ToString(), title, new Color(1, .85f, .35f));
            for (int s = 0; s < 3; s++) Icon(new Rect(box.center.x - 90 + s * 62, box.y + 355, 56, 56), s < p["stars"].Int ? "estrela" : "estrela_vazia");
            Text(new Rect(box.x, box.y + 425, box.width, 55), T("pt_combo", p["combo"].Int), small);
            Text(new Rect(box.x, box.y + 480, box.width, 50), T("tries", result["tries"].Int), tiny, Soft);
        }

        /// <summary>Da vitória na campanha: com ajudas, a marca precisa de uma partida nas mesmas condições de quem vai responder.</summary>
        void ChallengeFromVictory()
        {
            board = new Board(levelNumber);
            Need(() =>
            {
                if (game.Helps == 0) PickFriend();
                else { Go(Screens.Share); shareCode = null; }
            });
        }

        string duelKey;
        GameState duelGame;

        /// <summary>Repetir o pedido da mesma partida para a mesma pessoa devolve o mesmo desafio.</summary>
        string DuelKey(string to)
        {
            if (duelGame != game) { duelGame = game; duelKey = OnlineClient.NewKey(); }
            return duelKey + to;
        }

        void CreateDuel()
        {
            string key = DuelKey("");
            var played = game;
            var on = board;
            Go(Screens.Share);
            shareCode = "";
            Fetch(d => online.Challenge(key, on, played, d), () => OpenShare(DuelMessage(played.Level, played.BestCombo, Boards.ScoreOf(played).Total), data["url"].Text, data["code"].Text, BackToGame));
        }

        void BackToGame() { if (mode == Mode.Practice) Leave(); else screen = Screens.Playing; }

        string DuelMessage(Level level, int combo, int score) => T(score >= Boards.Ceiling(level) ? "msg_duel_top" : "msg_duel", level.Queue.Length, combo);

        // ---------------------------------------------------------------- compartilhar

        string shareText, shareLink, shareCode; // código null: ainda falta uma partida sem ajudas; "" : criando
        Action afterShare;
        bool shared;

        void ShareInvite()
        {
            string key = OnlineClient.NewKey();
            Go(Screens.Share);
            shareCode = "";
            afterShare = OpenFriends;
            Fetch(d => online.Invite(key, d), () => OpenShare(T("msg_friend"), data["url"].Text, data["code"].Text, OpenFriends));
        }

        void OpenShare(string text, string link, string code, Action after)
        {
            screen = Screens.Share;
            shareText = text;
            shareLink = link;
            shareCode = code;
            afterShare = after;
            shared = false;
            metrics.Count("shareOpen");
        }

        void CloseShare()
        {
            if (string.IsNullOrEmpty(shareCode) && afterShare == null) { BackToGame(); return; }
            var after = afterShare ?? BackToGame;
            afterShare = null;
            after();
        }

        void DrawShare()
        {
            Header(shareCode == null ? "challenge" : "share");
            if (shareCode == null)
            {
                Text(new Rect(100, 420, Width - 200, 380), T("practice_info"), label);
                if (Button(new Rect(190, 850, 700, 150), T("practice_go"), action)) { Play(board, Mode.Practice); return; }
                if (Button(new Rect(60, height - 185, 380, 125), T("back"))) screen = Screens.Playing;
                return;
            }
            if (shareCode == "") { Ready(640); if (Button(new Rect(60, height - 185, 380, 125), T("back"))) CloseShare(); return; }

            var box = new Rect(60, 200, Width - 120, 330);
            GUI.Box(box, GUIContent.none, panel);
            var style = new GUIStyle(label) { alignment = TextAnchor.UpperLeft };
            var inside = new Rect(box.x + 40, box.y + 35, box.width - 80, box.height - 70);
            if (Partilha.Asks)
            {
                Text(inside, shareText, style);
                if (Button(new Rect(Width / 2 - 230, box.yMax + 15, 460, 90), T("edit"))) { string t = Partilha.Ask(T("edit"), shareText); if (t.Length > 0) shareText = t.Substring(0, Mathf.Min(t.Length, 240)); }
            }
            else shareText = GUI.TextArea(inside, shareText, 240, style);

            Text(new Rect(60, 660, Width - 120, 60), shareLink, new GUIStyle(tiny) { wordWrap = false, clipping = TextClipping.Clip }, new Color(.6f, .82f, 1));
            Text(new Rect(60, 725, Width - 120, 100), shareCode, new GUIStyle(title) { fontSize = 96 }, Orange);
            Text(new Rect(100, 830, Width - 200, 100), T(LocalServer ? "share_local" : "share_info"), small, LocalServer ? new Color(1, .8f, .3f) : Soft);
            string whole = shareText + "\n" + shareLink + "\n" + T("share_code", shareCode);
            if (Button(new Rect(190, 960, 700, 150), T("share"), action)) { shared = true; Partilha.Share(whole); }
            var half = new GUIStyle(button) { fontSize = 40 };
            if (Button(new Rect(190, 1135, 342, 120), T("copy_code"), half)) { shared = true; Partilha.Copy(shareCode); }
            if (Button(new Rect(548, 1135, 342, 120), T("copy_all"), half)) { shared = true; Partilha.Copy(whole); }
            if (shared && Partilha.Now != Partilha.State.Waiting)
            {
                var s = Partilha.Now;
                Text(new Rect(100, 1275, Width - 200, 90), T(s == Partilha.State.Opened ? "s_opened" : s == Partilha.State.Copied ? "s_copied" : s == Partilha.State.Cancelled ? "s_cancel" : "s_failed"), small, new Color(.7f, 1, .75f));
            }
            if (Button(new Rect(60, height - 185, 380, 125), T("back"))) CloseShare();
        }
    }

    static class Lists
    {
        public static object[] Insert(this object[] items, int at, object item)
        {
            var list = new List<object>(items);
            list.Insert(at, item);
            return list.ToArray();
        }
    }
}
