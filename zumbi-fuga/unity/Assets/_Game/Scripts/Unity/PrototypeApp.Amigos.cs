using System;
using System.Collections.Generic;
using System.Linq;
using FugaLotada.Core;
using FugaLotada.Online;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Decoração do refúgio e tudo o que se faz nele com amigos: visitas, troféus, presentes, desafio direto e resgate em dupla.
    /// A decoração funciona sem servidor; o resto depende dele e nunca atrapalha a campanha.
    /// </summary>
    public sealed partial class PrototypeApp
    {
        // ---------------------------------------------------------------- resumo dos amigos

        Json socialData = Json0;
        /// <summary>O último resumo do servidor. Some junto com o perfil.</summary>
        Json Social => Online && online.Joined ? socialData : Json0;

        void LoadSocial(Action then = null)
        {
            if (!Online || !online.Joined) return;
            online.Social(a =>
            {
                if (!a.Ok || !online.Joined) return;
                KeepSocial(a.Data);
                then?.Invoke();
            });
        }

        void KeepSocial(Json data)
        {
            socialData = data;
            progress.Awarded(HasPrize(data, "rescue"), data["trophies"].Items.Count > 0);
            PlayerPrefs.Save();
        }

        static bool HasPrize(Json data, string prize) => data["prizes"].Items.Any(p => p.Text == prize);

        /// <summary>Algo espera por mim na tela de amigos: um presente, um desafio ou um resgate.</summary>
        bool FriendNews => Social["gifts"].Int > 0 || Social["duels"].Int > 0 || Social["rescues"].Items.Any(MyTurn);

        static bool MyTurn(Json r) => r["status"].Text == "invited" || r["status"].Text == "open" && r["sides"].Items.Any(s => s["mine"].Bool && !s["done"].Bool);

        // ---------------------------------------------------------------- decoração

        int[] plan;          // a composição em prévia, ou null fora do modo de decoração
        int planSlot;
        string planNote;
        bool Decorating => plan != null;

        Cidade Town()
        {
            var c = Cidade.Of(progress);
            if (plan != null) c.Decor = plan;
            return c;
        }

        void OpenDecor()
        {
            plan = progress.DecorNow();
            planNote = null;
            sheet = Sheet.None;
            speech = null;
            ShowPlan();
        }

        void ShowPlan()
        {
            refuge.Close = plan != null;
            refuge.Show(progress.BuiltCount, progress.BuiltCount, RefugeArea, Town());
        }

        void CloseDecor(bool keep)
        {
            var chosen = plan;
            plan = null;
            if (keep)
            {
                bool changed = progress.Decorate(chosen);
                PlayerPrefs.Save();
                Toast(T(changed ? "deco_saved" : "deco_same"));
                if (changed)
                {
                    sfx.Play("vitoria");
                    if (Online) online.SyncCity(CityLook.Of(progress));
                }
            }
            ShowPlan();
            RefreshMarks();
        }

        /// <summary>Os dois lados da avenida usam os mesmos nomes.</summary>
        static int NameSlot(int slot) => slot == (int)Slot.TreeRight ? (int)Slot.TreeLeft : slot;

        string DecorName(int slot, int option) => option == 0 ? T("d_none") : T("d" + NameSlot(slot) + "_" + option);

        string DecorNeed(int slot, int option)
        {
            int s = NameSlot(slot);
            int building = s == 1 && option == 1 ? Progress.Tent : s == 1 && option == 2 ? Progress.Garden : s == 3 && option == 1 ? Progress.House : s == 3 && option == 3 ? Progress.Fountain
                : s == 4 && option == 1 ? Progress.Campfire : s == 4 && option == 2 ? Progress.Generator : -1;
            return building >= 0 ? T("dq_b", T("b" + building)) : T("dq" + s + "_" + option);
        }

        void DrawDecor()
        {
            float bottom = height - 175;
            Icon(new Rect(-left, -top, Screen.width / scale, top + 520), null, new Color(.04f, .05f, .06f, .92f));
            Text(new Rect(0, 8, Width, 84), T("deco"), new GUIStyle(title) { fontSize = 74 }, Orange);
            var tab = new GUIStyle(button) { fontSize = 36 };
            for (int i = 0; i < Progress.Slots; i++)
            {
                var r = new Rect(24 + i % 4 * 260, 96 + i / 4 * 90, 252, 82);
                if (i == planSlot) Slab(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Orange);
                if (Button(r, T("ds" + i), tab)) { planSlot = i; planNote = null; }
            }
            int count = Progress.DecorCount[planSlot] + 1;
            // As duas últimas bandeiras vêm do resgate em dupla e do pódio: sem servidor, só apareceriam trancadas.
            if (!Online && planSlot == (int)Slot.Flag) while (count > 3 && !progress.DecorOpen(Slot.Flag, count - 1)) count--;
            float w = (Width - 48f) / count;
            for (int i = 0; i < count; i++)
            {
                bool open = progress.DecorOpen((Slot)planSlot, i), on = plan[planSlot] == i;
                var r = new Rect(24 + i * w, 292, w - 8, 116);
                if (on) Slab(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Orange);
                bool hit = Button(r, "");
                if (!open) Icon(Around(new Vector2(r.center.x, r.y + 34), 44), "cadeado", new Color(1, .85f, .5f));
                else if (on) Icon(Around(new Vector2(r.center.x, r.y + 34), 44), "visto");
                Text(new Rect(r.x + 4, r.y + (open && !on ? 0 : 52), r.width - 8, open && !on ? 116 : 60), DecorName(planSlot, i), new GUIStyle(small) { fontSize = 34 }, open ? Color.white : Soft);
                if (!hit) continue;
                if (!open) { planNote = DecorNeed(planSlot, i); continue; }
                planNote = null;
                if (on) continue;
                plan[planSlot] = i;
                ShowPlan();
            }
            Text(new Rect(30, 416, Width - 60, 92), planNote ?? T("deco_info"), small, planNote != null ? Note : Soft);

            Icon(new Rect(-left, bottom - 25, Screen.width / scale, 260), null, new Color(.04f, .05f, .06f, .82f));
            if (progress.CanRestoreDecor && Button(new Rect(300, bottom - 135, 480, 92), T("deco_old"), tab)) { plan = progress.DecorBefore(); planNote = null; ShowPlan(); }
            if (Button(new Rect(90, bottom, 380, 130), T("cancel"))) { CloseDecor(false); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("deco_ok"), action)) CloseDecor(true);
        }

        /// <summary>Atalhos nos cantos da cidade: decorar, troféus e presentes que chegaram.</summary>
        void DrawCityTools()
        {
            bool Tool(float x, float y, string icon)
            {
                var r = new Rect(x, y, 112, 112);
                bool hit = Button(r, "");
                Icon(new Rect(r.x + 18, r.y + 18, 76, 76), icon);
                return hit;
            }
            if (Tool(18, 326, "pincel")) { OpenDecor(); return; }
            if (Tool(18, 450, "mapa")) { OpenMap(); return; }
            if (progress.RegionWithNews != null) Icon(Around(new Vector2(122, 458), 54), "novo");
            if (!Online) return;
            if (Tool(950, 326, "trofeu")) { LoadSocial(); OpenSheet(Sheet.Cups); return; }
            int food = Social["gifts"].Int;
            if (food == 0) return;
            if (Tool(950, 450, "presente")) TakeGifts();
            Icon(Around(new Vector2(1048, 462), 48), "disco", Orange);
            Text(Around(new Vector2(1048, 462), 48), food.ToString(), small);
        }

        // ---------------------------------------------------------------- troféus e permissão de visita

        static readonly Color[] Metals = { new Color(1, .80f, .22f), new Color(.80f, .86f, .93f), new Color(.86f, .52f, .27f) };

        /// <summary>Os troféus de alguém: quantos de cada e as semanas mais importantes. Devolve a altura usada.</summary>
        float DrawCupList(Rect box, float y, Json cups, bool mine)
        {
            var list = cups.Items;
            for (int p = 1; p <= 3; p++)
            {
                int n = list.Count(c => c["place"].Int == p);
                float x = box.center.x + (p - 2) * 270;
                Icon(Around(new Vector2(x, y + 65), 120), "trofeu_claro", n > 0 ? Metals[p - 1] : new Color(.25f, .28f, .32f));
                Text(new Rect(x - 100, y + 125, 200, 60), n.ToString(), number, n > 0 ? Metals[p - 1] : Soft);
            }
            y += 195;
            if (list.Count == 0) { Text(new Rect(box.x + 40, y, box.width - 80, 140), T(mine ? "cups_none" : "cups_none2"), small, Soft); return y + 150; }
            foreach (var c in list.Take(4))
            {
                var day = Boards.WeekStart(c["week"].Int);
                Icon(new Rect(box.x + 150, y + 4, 46, 46), "trofeu_claro", Metals[Mathf.Clamp(c["place"].Int, 1, 3) - 1]);
                Text(new Rect(box.x + 215, y, 620, 54), T("cups_week", day.ToString(language == Language.En ? "MM'/'dd" : "dd'/'MM")) + ": " + c["place"].Int + (language == Language.En ? "" : "\u00ba"),
                    new GUIStyle(small) { alignment = TextAnchor.MiddleLeft });
                y += 58;
            }
            return y + 12;
        }

        void DrawCups(float bottom)
        {
            bool joined = online.Joined;
            var box = Frame(bottom, joined ? 1010 : 720);
            Text(new Rect(box.x + 30, box.y + 14, box.width - 250, 90), T("cups"), new GUIStyle(title) { fontSize = 72, alignment = TextAnchor.MiddleLeft }, Orange);
            CloseButton(box);
            float y = DrawCupList(box, box.y + 115, Social["trophies"], true);
            if (!joined)
            {
                Text(new Rect(box.x + 40, y, box.width - 80, 130), T("cups_join"), small, Note);
                if (Button(new Rect(box.center.x - 290, box.yMax - 125, 580, 105), T("ranking"), action)) OpenRanking();
                return;
            }
            if (HasPrize(Social, "rescue")) { Icon(new Rect(box.x + 150, y, 50, 50), "amigos", Good); Text(new Rect(box.x + 215, y, 620, 54), T("cups_team"), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Good); }
            DrawVisits(new Rect(box.x + 40, box.yMax - 315, box.width - 80, 300));
        }

        bool switching;

        /// <summary>O botão que abre ou fecha o refúgio para os amigos, com o que eles veem.</summary>
        void DrawVisits(Rect r)
        {
            bool on = online.VisitsOn;
            if (Button(new Rect(r.x, r.y, r.width, 100), T(on ? "visits_on" : "visits_off"), on ? new GUIStyle(action) { fontSize = 46 } : button) && !switching)
            {
                switching = true;
                online.SetVisits(!on, CityLook.Of(progress), a =>
                {
                    switching = false;
                    PlayerPrefs.Save();
                    if (!a.Ok) Toast(T(ErrorKey(a.Error)));
                });
            }
            Text(new Rect(r.x, r.y + 104, r.width, 196), T(on && online.Me["visibility"].Text == "none" ? "visits_hidden" : "visits_info"), new GUIStyle(small) { fontSize = 34 }, Soft);
        }

        // ---------------------------------------------------------------- visita

        bool visitCups;

        void OpenVisit()
        {
            string handle = person["handle"].Text;
            Go(Screens.Visit);
            visitCups = false;
            Fetch(d => online.Visit(handle, d), () =>
            {
                var look = CityLook.Parse(data["look"].Text);
                if (look == null) { failure = "version"; data = Json0; return; }
                world.Show(false);
                refuge.Close = false;
                refuge.Show(look.Built, look.Built, RefugeArea, Cidade.Of(look));
            });
        }

        void DrawVisit()
        {
            float bottom = height - 175;
            if (!refuge.Open) { Shade(.86f); Ready(640); BackButton(); return; }
            Icon(new Rect(-left, -top, Screen.width / scale, top + 220), null, new Color(.04f, .05f, .06f, .86f));
            Avatar(Around(new Vector2(110, 105), 130), data["who"]);
            Text(new Rect(195, 25, 700, 100), T("visit_of", data["who"]["nick"].Text), new GUIStyle(title) { fontSize = 62, alignment = TextAnchor.MiddleLeft });
            Text(new Rect(195, 120, 700, 84), T("visit_look"), new GUIStyle(small) { alignment = TextAnchor.UpperLeft }, Soft);
            if (Button(new Rect(925, 45, 120, 120), "")) visitCups = !visitCups;
            Icon(new Rect(945, 65, 80, 80), "trofeu");
            int cups = data["trophies"].Items.Count;
            if (cups > 0) { Icon(Around(new Vector2(1040, 52), 50), "disco", Orange); Text(Around(new Vector2(1040, 52), 50), cups.ToString(), small); }

            Icon(new Rect(-left, bottom - 25, Screen.width / scale, 260), null, new Color(.04f, .05f, .06f, .82f));
            if (Button(new Rect(290, bottom, 500, 130), T("back"), action)) { BackOnline(); return; }
            var e = Event.current;
            if (visitCups)
            {
                var box = new Rect(40, 250, Width - 80, 590);
                Slab(new Rect(box.x - 4, box.y - 4, box.width + 8, box.height + 8), Edge);
                Slab(box, Dark);
                Text(new Rect(box.x, box.y + 12, box.width, 90), T("cups"), title, Orange);
                DrawCupList(box, box.y + 110, data["trophies"], false);
                if (e.type == EventType.MouseDown) { visitCups = false; e.Use(); }
                return;
            }
            if (e.type != EventType.MouseDown || !GUI.enabled || e.mousePosition.y < 220 || e.mousePosition.y > bottom - 25) return;
            // Só nomes: a visita não abre ficha nem muda nada.
            var (_, building, resident) = refuge.Pick(new Vector2((e.mousePosition.x + left) * scale, Screen.height - (e.mousePosition.y + top) * scale));
            int built = CityLook.Parse(data["look"].Text).Built;
            if (resident >= 0) Toast(T("rn" + resident) + ", " + T("rj" + resident)); else if (building >= 0 && building < built) Toast(T("b" + building));
            e.Use();
        }

        // ---------------------------------------------------------------- presentes

        // Repetir o toque depois de uma falha repete a mesma chave, e o servidor não envia dois presentes.
        readonly Dictionary<string, string> giftKeys = new Dictionary<string, string>();
        bool giving;

        void Give(string handle)
        {
            if (giving) return;
            if (!giftKeys.TryGetValue(handle, out string key)) giftKeys[handle] = key = OnlineClient.NewKey();
            giving = true;
            online.Gift(handle, key, a =>
            {
                giving = false;
                if (a.Error != "offline") giftKeys.Remove(handle);
                Toast(T(a.Ok ? "gift_sent" : ErrorKey(a.Error)));
                LoadSocial();
            });
        }

        void TakeGifts()
        {
            online.CollectGifts(progress.AddFood, a =>
            {
                PlayerPrefs.Save();
                if (!a.Ok) { Toast(T(ErrorKey(a.Error))); return; }
                LoadSocial();
                int food = a.Data["food"].Int;
                if (food == 0) { Toast(T("gift_empty")); return; }
                sfx.Play("moeda");
                var names = a.Data["from"].Items.Select(n => n.Text).ToList();
                string who = string.Join(", ", names.Take(2)) + (names.Count > 2 ? "..." : "");
                Toast(T("gift_got", food, who) + (!progress.Built(Progress.Garden) ? "\n" + T("gift_keep") : progress.Food > progress.FoodCap ? "\n" + T("gift_full") : ""));
                if (screen == Screens.Refuge) RefreshMarks();
            });
        }

        // ---------------------------------------------------------------- a ficha do amigo

        void DrawPerson()
        {
            string handle = person["handle"].Text;
            Avatar(Around(new Vector2(Width / 2, 210), 220), person);
            Text(new Rect(0, 330, Width, 100), person["nick"].Text, title);
            bool open = Social["visitable"].Items.Any(h => h.Text == handle), given = Social["gifted"].Items.Any(h => h.Text == handle);
            int gifts = Social["left"].Int;
            bool old = GUI.enabled;
            GUI.enabled = old && open;
            if (Button(new Rect(140, 460, 800, 130), T("visit"), action)) { GUI.enabled = old; OpenVisit(); return; }
            GUI.enabled = old && !given && gifts > 0 && !giving;
            if (Button(new Rect(140, 650, 800, 120), T(given ? "gift_done" : gifts > 0 || Social.IsNull ? "gift" : "gift_none", gifts))) Give(handle);
            GUI.enabled = old;
            if (!open) Text(new Rect(140, 590, 800, 54), T("visit_no"), small, Soft);
            if (Button(new Rect(140, 795, 800, 120), T("rescue"))) { BeginRescue(handle); return; }
            var third = new GUIStyle(button) { fontSize = 36 };
            string[] acts = { "remove", "block", "report" };
            for (int i = 0; i < 3; i++)
            {
                string key = acts[i];
                if (Button(new Rect(60 + i * 325, 1010, 310, 105), T(key), third)) Do(d => online.Friend(handle, key, d), "done", key == "report" ? (Action)null : OpenFriends);
            }
            Text(new Rect(120, 1130, Width - 240, 130), T("block_info"), small, Soft);
            BackButton();
        }

        // ---------------------------------------------------------------- desafio direto

        Json pickTo = Json0;    // esperando a confirmação
        string pickSent;        // para quem já foi

        /// <summary>Escolher um amigo ou o link. Sem amigos ainda, vai direto para o link.</summary>
        void PickFriend()
        {
            Go(Screens.Pick);
            pickTo = Json0;
            pickSent = null;
            Fetch(online.Friends, () => { if (data["friends"].Items.Count == 0) CreateDuel(); });
        }

        void DrawPick()
        {
            Header("pick");
            if (pickSent != null)
            {
                Icon(Around(new Vector2(Width / 2, 480), 200), "visto");
                Text(new Rect(100, 620, Width - 200, 260), T("pick_sent", pickSent), label);
                if (Button(new Rect(190, 960, 700, 150), T("ok"), action)) BackToGame();
                return;
            }
            bool old = GUI.enabled;
            GUI.enabled = old && pickTo.IsNull;
            string place = board.Campaign ? T("board_level", board.Number) : GameName;
            Text(new Rect(80, 160, Width - 160, 130), T("pick_info", place, Boards.ScoreOf(game).Total), small, Soft);
            if (Ready(640))
                Scroll(new Rect(60, 310, Width - 120, height - 310 - 440), y =>
                {
                    foreach (var f in data["friends"].Items)
                    {
                        if (Button(new Rect(0, y, Width - 120, 112), "")) pickTo = f;
                        Avatar(Around(new Vector2(70, y + 56), 80), f);
                        Text(new Rect(135, y, 700, 112), f["nick"].Text, new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, wordWrap = false });
                        y += 124;
                    }
                    return y;
                });
            if (Button(new Rect(190, height - 410, 700, 115), T("pick_link"))) CreateDuel();
            Text(new Rect(90, height - 292, Width - 180, 60), T("pick_link_info"), small, Soft);
            if (Button(new Rect(60, height - 185, 380, 125), T("back"))) BackToGame();
            GUI.enabled = old;
            if (pickTo.IsNull) return;

            Shade(.7f);
            var box = new Rect(80, height / 2 - 330, Width - 160, 660);
            GUI.Box(box, GUIContent.none, panel);
            Avatar(Around(new Vector2(Width / 2, box.y + 150), 190), pickTo);
            Text(new Rect(box.x + 40, box.y + 265, box.width - 80, 190), T("pick_sure", pickTo["nick"].Text), label);
            if (Button(new Rect(box.x + 40, box.yMax - 165, 380, 130), T("cancel"))) { pickTo = Json0; return; }
            if (Button(new Rect(box.x + 450, box.yMax - 165, box.width - 490, 130), T("pick_send"), action)) SendDuel(pickTo);
        }

        void SendDuel(Json to)
        {
            string handle = to["handle"].Text, nick = to["nick"].Text;
            var played = game;
            var on = board;
            string key = DuelKey(handle);
            pickTo = Json0;
            Fetch(d => online.Challenge(key, on, played, d, handle), () => pickSent = nick);
        }

        // ---------------------------------------------------------------- resgate em dupla

        string rescueCode;
        int rescueSide;

        void BeginRescue(string friend)
        {
            string key = OnlineClient.NewKey();
            Go(Screens.Rescue);
            Fetch(d => online.StartRescue(friend, key, d), () => { rescueCode = data["code"].Text; LoadSocial(); });
        }

        void OpenRescue(string code)
        {
            rescueCode = code;
            Go(Screens.Rescue);
            Fetch(online.Social, () =>
            {
                KeepSocial(data);
                data = data["rescues"].Items.FirstOrDefault(r => r["code"].Text == code) ?? Json0;
                if (data.IsNull) failure = "unknown";
            });
        }

        void PlayRescue(int side)
        {
            var s = data["sides"].Items[side];
            var on = new Board(s["number"].Int, s["seed"].Int);
            if (data["rules"].Int != Boards.Rules || Boards.Print(on.Build()) != s["print"].Text) { Toast(T("e_version")); return; }
            rescueSide = side;
            Play(on, Mode.Rescue);
        }

        /// <summary>As duas partes lado a lado: de quem é cada uma e quantas pessoas ela salvou.</summary>
        void DrawRescueSides(float y, Json r)
        {
            var sides = r["sides"].Items;
            for (int i = 0; i < sides.Count; i++)
            {
                var s = sides[i];
                var box = new Rect(50 + i * 500, y, 480, 400);
                GUI.Box(box, GUIContent.none, panel);
                bool mine = s["mine"].Bool, free = s["who"].IsNull;
                if (free) Icon(Around(new Vector2(box.center.x, y + 95), 130), "pessoa", Soft); else Avatar(Around(new Vector2(box.center.x, y + 95), 130), s["who"]);
                Text(new Rect(box.x + 10, y + 168, box.width - 20, 60), mine && !free ? T("you") : free ? T(mine ? "rescue_mine" : "rescue_free") : s["who"]["nick"].Text, new GUIStyle(small) { wordWrap = false, clipping = TextClipping.Clip });
                Text(new Rect(box.x, y + 220, box.width, 100), (s["done"].Bool ? s["people"].Int : 0) + "/" + s["people"].Int, title, s["done"].Bool ? Good : Soft);
                Text(new Rect(box.x, y + 320, box.width, 60), T(s["done"].Bool ? "board_done" : mine ? "rescue_turn" : "rescue_open"), small, s["done"].Bool ? Good : Soft);
            }
        }

        void DrawRescueGoal(float y, Json r)
        {
            int saved = r["saved"].Int, goal = Mathf.Max(1, r["goal"].Int);
            Bar(new Rect(90, y, Width - 180, 30), saved / (float)goal, saved >= goal ? Good : Orange);
            Text(new Rect(60, y + 36, Width - 120, 60), T("rescue_goal", saved, goal), label, saved >= goal ? Good : Color.white);
        }

        void DrawRescue()
        {
            Header("rescue");
            if (Ready(640))
            {
                var r = data;
                string status = r["status"].Text, with = r["with"]["nick"].Text;
                bool team = !r["with"].IsNull;
                Text(new Rect(60, 150, Width - 120, 60), status == "expired" ? T("duel_over") : status == "done" ? T("rescue_done") : T("duel_left", Span(Left(r["expires"].Long))), small, status == "done" ? Good : Soft);
                Text(new Rect(70, 215, Width - 140, 150), T(status == "invited" ? "rescue_ask" : team ? "rescue_rule" : "rescue_alone", with), status == "invited" ? label : small, status == "invited" ? Orange : Color.white);
                DrawRescueSides(380, r);
                DrawRescueGoal(810, r);
                bool have = HasPrize(Social, "rescue");
                Text(new Rect(70, 915, Width - 140, 110), T(status == "done" && have ? "rescue_new" : have ? "rescue_have" : "rescue_prize"), small, Note);
                string code = r["code"].Text;
                float y = 1050;
                if (status == "invited")
                {
                    if (Button(new Rect(190, y, 700, 140), T("accept"), action)) Fetch(d => online.Rescue(code, "accept", d), () => LoadSocial());
                    if (Button(new Rect(190, y + 160, 700, 115), T("decline"))) Do(d => online.Rescue(code, "leave", d), "declined", OpenFriends);
                }
                else if (status == "open")
                {
                    var sides = r["sides"].Items;
                    int next = sides.ToList().FindIndex(s => s["mine"].Bool && !s["done"].Bool);
                    if (next >= 0) { if (Button(new Rect(190, y, 700, 140), T("rescue_play"), action)) { PlayRescue(next); return; } }
                    else Text(new Rect(90, y, Width - 180, 130), online.Outbox.Count > 0 ? T("queued_part") : T("rescue_wait", with), label, Note);
                    if (Button(new Rect(190, y + 160, 700, 100), T("rescue_left"), new GUIStyle(button) { fontSize = 38 })) Do(d => online.Rescue(code, "leave", d), "done", OpenFriends);
                }
            }
            BackButton();
        }

        /// <summary>A linha de cada resgate na tela de amigos, e o botão da versão para uma pessoa.</summary>
        float DrawRescueList(float y, float w)
        {
            var left = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip };
            foreach (var r in Social["rescues"].Items)
            {
                var row = new Rect(0, y, w, 112);
                if (Button(row, "")) { OpenRescue(r["code"].Text); return y; }
                if (r["with"].IsNull) Icon(Around(new Vector2(62, row.center.y), 76), "onibus"); else Avatar(Around(new Vector2(62, row.center.y), 76), r["with"]);
                string status = r["status"].Text;
                Text(new Rect(120, y + 6, w - 420, 52), r["with"].IsNull ? T("rescue_solo") : r["with"]["nick"].Text, left);
                Text(new Rect(120, y + 56, w - 420, 46), T("rescue_goal", r["saved"].Int, r["goal"].Int), new GUIStyle(left) { fontSize = 32 }, Soft);
                Text(new Rect(w - 320, y, 300, 112), T(status == "done" ? "board_done" : status == "expired" ? "duel_over" : MyTurn(r) ? "rescue_turn" : "duel_wait"), new GUIStyle(small) { alignment = TextAnchor.MiddleRight },
                    status == "done" ? Good : new Color(1, .85f, .45f));
                y += 122;
            }
            if (!Social["rescues"].Items.Any(r => r["with"].IsNull && r["status"].Text == "open"))
            {
                if (Button(new Rect(0, y, w, 92), T("rescue_solo"), new GUIStyle(button) { fontSize = 40 })) { BeginRescue(""); return y; }
                y += 102;
            }
            return y;
        }
    }
}
