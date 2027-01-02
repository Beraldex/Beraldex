using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// As telas do refúgio: visita, fichas, moradores e missões. As regras ficam em Core/Refuge.cs e o cenário em Refugio.cs.
    /// Com uma ficha aberta, só ela e os botões de baixo respondem ao toque.
    /// </summary>
    public sealed partial class PrototypeApp
    {
        enum Sheet { None, Arrivals, Building, Person, Album, Homes, Mission, Scene, Trips, Back, Upgrade, Training, Cups }
        Sheet sheet;
        int sheetOf;               // construção, morador ou missão da ficha
        Scene scene = Scene.None;
        int sceneLine, sceneFrom;  // sceneFrom: ficha que abriu a cena, -1, ou -10 menos o morador
        Special special;
        Haul haul;                 // o que a última missão rendeu
        float sheetAt;
        bool refugeNews;           // o ponto no botão do menu
        readonly int[] marks = new int[Progress.Buildings.Length]; // 0 nada, 1 oferta já lida, 2 novidade, 3 entrega

        static readonly string[] ResidentPictures = { "nando", "helena", "joao", "marcos", "sofia", "max" };
        static readonly Color Dark = new Color(.05f, .06f, .08f, .97f), Edge = new Color(1, .6f, .2f, .95f), Good = new Color(.62f, 1, .68f);

        // ---------------------------------------------------------------- abrir e fechar

        /// <summary>Abre a cidade; o que foi construído desde a última visita surge na frente do jogador.</summary>
        void OpenRefuge()
        {
            if (town.Open) town.Hide();
            screen = Screens.Refuge;
            plan = null;
            refuge.Close = false;
            LoadSocial();
            progress.PrepareRefuge();
            speech = toast = null;
            world.Show(false);
            refuge.Show(progress.BuiltCount, progress.SeenBuildings, RefugeArea, Town());
            RefreshMarks();
            bool firstLook = store.Get("cityPeople", 0) == 0 && progress.Rescued > 0;
            // A chegada só fica marcada como vista quando o jogador fecha o quadro.
            if (progress.SeenBuildings < progress.BuiltCount || firstLook) OpenSheet(Sheet.Arrivals, firstLook && progress.SeenBuildings > 0 ? 1 : 0);
            else { progress.SeeArrivals(); Welcome(); }
            PlayerPrefs.Save();
        }

        void CloseRefuge()
        {
            sheet = Sheet.None;
            ward = Ward.None;
            plan = null;
            cine = null;
            pastShown = false;
            refuge.Close = false;
            if (!refuge.Open && !town.Open && screen != Screens.Map) return;
            if (refuge.Open) refuge.Hide();
            if (town.Open) town.Hide();
            world.Show(true);
        }

        /// <summary>Monta a cidade de novo depois de algo mudar nela.</summary>
        void RebuildRefuge()
        {
            refuge.Show(progress.BuiltCount, progress.BuiltCount, RefugeArea, Town());
            RefreshMarks();
        }

        void RefreshMarks()
        {
            for (int i = 0; i < marks.Length; i++)
                marks[i] = progress.DeliveryAt(i) ? 3 : progress.Unread(i) ? 2 : progress.HasOffer(i) ? 1 : 0;
            refugeNews = progress.RefugeNews;
        }

        Rect RefugeArea => new Rect(left * scale, Screen.safeArea.yMin + 200 * scale, Width * scale, (height - (Decorating ? 520 : screen == Screens.Visit ? 225 : 320) - 200) * scale);

        void OpenSheet(Sheet kind, int of = 0)
        {
            sheet = kind;
            sheetOf = of;
            sheetAt = Time.unscaledTime;
            speech = null;
            if (kind != Sheet.Building || !progress.Unread(of)) return;
            progress.Read(of);
            PlayerPrefs.Save();
            RefreshMarks();
        }

        /// <summary>O botão voltar do aparelho fecha a ficha antes de sair do refúgio.</summary>
        bool CloseSheet()
        {
            if (screen == Screens.Refuge && Decorating) { CloseDecor(false); return true; }
            if (screen != Screens.Refuge || sheet == Sheet.None) return false;
            if (sheet == Sheet.Arrivals) EndArrivals();
            else if (sheet == Sheet.Back) EndTrip();
            else if (sheet == Sheet.Trips) OpenSheet(Sheet.Building, Progress.Tower);
            else if (sheet == Sheet.Upgrade) OpenSheet(Sheet.Building, Progress.UpgradePlace[sheetOf]);
            else if (sheet == Sheet.Training) OpenSheet(Sheet.Building, Progress.School);
            else if (sheet == Sheet.Mission && Progress.IsTraining((Special)sheetOf)) OpenSheet(Sheet.Training);
            else if (sheet == Sheet.Scene) EndScene();
            else if (sheet == Sheet.Album || sheet == Sheet.Mission) OpenSheet(Sheet.Building, sheet == Sheet.Album ? Progress.Tent : Progress.MissionPlace[sheetOf]);
            else if (sheet == Sheet.Homes) OpenSheet(Sheet.Building, Progress.House);
            else sheet = Sheet.None;
            return true;
        }

        void EndArrivals()
        {
            progress.SeeArrivals();
            PlayerPrefs.Save();
            RefreshMarks();
            Welcome();
        }

        /// <summary>Depois da chegada: a expedição que voltou, se houver, e então no máximo uma cena.</summary>
        void Welcome()
        {
            sheet = Sheet.None;
            tellAfter = progress.TripBack;
            if (tellAfter) OpenSheet(Sheet.Back); else TellNext();
        }

        // ---------------------------------------------------------------- cenas

        /// <summary>No máximo uma cena se conta sozinha por visita; as outras esperam na ficha da construção.</summary>
        void TellNext() { if (progress.NextScene != Scene.None) Tell(progress.NextScene, -1); }

        void Tell(Scene s, int from)
        {
            scene = s;
            sceneLine = 0;
            sceneFrom = from;
            OpenSheet(Sheet.Scene);
        }

        void EndScene()
        {
            progress.See(scene);
            PlayerPrefs.Save();
            bool dog = scene == Scene.Max || scene == Scene.MaxFamily;
            scene = Scene.None;
            sheet = Sheet.None;
            RebuildRefuge();
            if (dog) refuge.CheerMax();
            if (sceneFrom <= -10) OpenSheet(Sheet.Person, -10 - sceneFrom); // revendo pelo álbum
            else if (sceneFrom >= 0) OpenSheet(Sheet.Building, sceneFrom);
        }

        static int SceneFace(Scene s)
        {
            switch (s)
            {
                case Scene.Nando: case Scene.Ambulance: return 0;
                case Scene.Helena: case Scene.HelenaCamp: return 1;
                case Scene.Joao: return 2;
                case Scene.Marcos: return 3;
                case Scene.Sofia: case Scene.SofiaRadio: return 4;
                case Scene.Max: case Scene.MaxFamily: return 5;
                default: return -1;
            }
        }

        void DrawScene(float bottom)
        {
            var box = Frame(bottom, 330);
            int face = SceneFace(scene);
            Picture(new Rect(box.x + 24, box.y + 40, 250, 250), face, Progress.ScenePlace(scene));
            string key = scene == Scene.Nando ? "st1_" : scene == Scene.Ambulance ? "st2_" : "sc" + (int)scene + "_";
            Text(new Rect(box.x + 290, box.y + 20, box.width - 320, box.height - 40), T(key + sceneLine), label);
            for (int i = 0; i < 3; i++) Icon(Around(new Vector2(box.center.x + (i - 1) * 34, box.yMax - 18), i == sceneLine ? 18 : 12), "disco", i == sceneLine ? Orange : Soft);
            if (Button(new Rect(90, bottom, 380, 130), T("skip"))) { EndScene(); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("go_on"), action) && ++sceneLine > 2) EndScene();
        }

        // ---------------------------------------------------------------- a tela

        string speech;
        int speaker;
        float speechAt;

        void DrawRefuge()
        {
            bool free = GUI.enabled;
            float now = Time.unscaledTime, bottom = height - 175;
            if (Decorating) { DrawDecor(); DrawReceipt(); return; }
            DrawRefugeTop();
            if (sheet == Sheet.None || sheet == Sheet.Arrivals) DrawFresh();
            if (sheet == Sheet.None) DrawMarkers();
            if (speech != null && now < speechAt + 3.6f) Balloon(Point(refuge.Head(speaker)), speech);

            Icon(new Rect(-left, bottom - 25, Screen.width / scale, 260), null, new Color(.04f, .05f, .06f, .82f));
            if (sheet == Sheet.Scene) { DrawScene(bottom); Swallow(); return; }
            if (Button(new Rect(90, bottom, 380, 130), T("back"))) { CloseRefuge(); OpenMenu(); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("play"), action)) { CloseRefuge(); PlayOn(); return; }

            if (sheet == Sheet.None)
            {
                DrawCityTools();
                if (sheet != Sheet.None || Decorating) return;
                int ready = progress.Deliveries;
                if (ready > 0 && Button(new Rect(240, bottom - 150, 600, 110), ready > 1 ? T("city_all", ready) : T("city_one"), action)) { Received(progress.TakeAll()); return; }
            }
            else
            {
                DrawSheet(bottom);
                DrawReceipt();
                Swallow();
                return;
            }
            DrawReceipt();

            var e = Event.current;
            if (!free || e.type != EventType.MouseDown || e.button != 0 || e.mousePosition.y < 312 || e.mousePosition.y > bottom - 25) return;
            for (int i = 0; i < marks.Length; i++)
                if (marks[i] > 0 && Vector2.Distance(e.mousePosition, MarkPoint(i)) < 58) { sfx.Play("clique"); OpenSheet(Sheet.Building, i); e.Use(); return; }
            var (person, building, resident) = refuge.Pick(new Vector2((e.mousePosition.x + left) * scale, Screen.height - (e.mousePosition.y + top) * scale));
            if (resident >= 0) { sfx.Play("clique"); OpenSheet(Sheet.Person, resident); }
            else if (person >= 0) { sfx.Play("clique"); Talk(person); }
            else if (building >= 0) { sfx.Play("clique"); OpenSheet(Sheet.Building, building); }
            e.Use();
        }

        /// <summary>Com uma ficha aberta, nenhum toque passa para o cenário. Tocar fora fecha a ficha.</summary>
        void Swallow()
        {
            var e = Event.current;
            if (!e.isMouse && e.type != EventType.ScrollWheel) return;
            if (e.type == EventType.MouseDown && GUI.enabled && sheet != Sheet.Scene && sheet != Sheet.Arrivals && sheet != Sheet.Back && sheet != Sheet.None
                && Time.unscaledTime > sheetAt + .25f && !sheetBox.Contains(e.mousePosition) && e.mousePosition.y < height - 200) { sfx.Play("clique"); CloseSheet(); }
            if (e.type != EventType.Used) e.Use();
        }

        GUIStyle refugeTitle, foodStyle;

        void DrawRefugeTop()
        {
            int built = progress.BuiltCount;
            // fundo
            Icon(new Rect(-left, -top, Screen.width / scale, top + 312), null, new Color(.04f, .05f, .06f, .86f));
            Text(new Rect(0, 10, Width, 90), T("refuge"), refugeTitle ??= new GUIStyle(title) { fontSize = 78 });
            Text(new Rect(0, 88, Width, 46), T("city_people", progress.Rescued.ToString("N0", Culture)), small, Soft);
            DrawTripChip();
            if (progress.Built(Progress.Garden))
            {
                Icon(new Rect(850, 26, 62, 62), "comida");
                Text(new Rect(910, 24, 160, 66), progress.Food + "/" + progress.FoodCap, foodStyle ??= new GUIStyle(number) { alignment = TextAnchor.MiddleLeft, fontSize = 52 });
            }
            if (built < Progress.Buildings.Length)
            {
                int from = built == 0 ? 0 : Progress.Buildings[built - 1], to = Progress.Buildings[built];
                Bar(new Rect(120, 142, Width - 240, 22), (progress.Rescued - from) / (float)(to - from), Orange);
                Text(new Rect(30, 170, Width - 60, 50), T("city_goal", to - progress.Rescued, T("b" + built)), label, Orange);
                Text(new Rect(50, 220, Width - 100, 88), Purpose(built), small);
            }
            else
            {
                Bar(new Rect(120, 142, Width - 240, 22), 1 - progress.ToNextSupply / (float)Progress.SupplyEvery, Orange);
                var next = Regions.All[1];
                Text(new Rect(30, 172, Width - 60, 54), T("city_first"), label, Orange);
                Text(new Rect(40, 222, Width - 80, 86), progress.RegionOpen(next) ? T("city_supply2", progress.ToNextSupply, Progress.SupplyCoins) : T("city_across", next.From), small);
            }
        }

        /// <summary>O que a construção faz, com os números da configuração.</summary>
        string Purpose(int building) => T("bf" + building, building == Progress.Barricade ? progress.ShieldEvery : RefugeConfig.StockEvery);

        void DrawFresh()
        {
            if (refuge.Fresh < 0 || progress.BuiltCount - progress.SeenBuildings > 3) return;
            Text(new Rect(20, 330, Width - 40, 110), T("fresh", T("b" + refuge.Fresh)), new GUIStyle(title) { fontSize = 78 }, Orange);
        }

        Vector2 MarkPoint(int building)
        {
            var p = Point(refuge.Top(building));
            return new Vector2(Mathf.Clamp(p.x, 60, Width - 60), Mathf.Max(365, p.y - 30));
        }

        /// <summary>Entrega pronta: caixa que balança. Novidade: exclamação. Missão já lida: alvo pequeno. Obra futura: cadeado.</summary>
        void DrawMarkers()
        {
            float now = Time.unscaledTime;
            int built = progress.BuiltCount;
            if (built < Progress.Buildings.Length)
            {
                var at = Point(Vector3.Scale(refuge.Top(built), new Vector3(1, .12f, 1)));
                Icon(Around(at, 78), "disco", new Color(.03f, .03f, .04f, .8f));
                Icon(Around(at, 58), "cadeado", new Color(1, .85f, .5f));
            }
            int loud = 0; // num refúgio avançado, só três novidades por vez ganham destaque
            for (int i = 0; i < built; i++)
            {
                if (marks[i] == 0) continue;
                bool quiet = marks[i] == 1 || marks[i] == 2 && ++loud > 3;
                var at = MarkPoint(i) + Vector2.up * (!quiet ? Mathf.Sin(now * 3.4f + i) * 7 : 0);
                if (quiet) { Icon(Around(at, 58), "disco", new Color(.03f, .03f, .04f, .75f)); Icon(Around(at, 42), "alvo", new Color(1, 1, 1, .85f)); continue; }
                Icon(Around(at, 96), "disco", new Color(.03f, .03f, .04f, .85f));
                Icon(Around(at, marks[i] == 3 ? 72 : 80), marks[i] == 3 ? "caixa" : "novo");
            }
        }

        // ---------------------------------------------------------------- recebimentos

        void Received(Haul got)
        {
            if (!got.Any) return;
            PlayerPrefs.Save();
            sfx.Play("moeda");
            Toast(T("city_got", Contents(got)));
            RefreshMarks();
        }

        string Contents(Haul got)
        {
            var parts = new List<string>();
            if (got.Coins > 0) parts.Add(T("n_coins", got.Coins));
            for (int i = 0; got.Items != null && i < got.Items.Length; i++) if (got.Items[i] > 0) parts.Add(got.Items[i] + " " + T("item" + i));
            if (got.Supplies > 0) parts.Add(T("g_supply"));
            if (got.Food > 0) parts.Add(T("n_food", got.Food));
            return string.Join(", ", parts);
        }

        void DrawReceipt()
        {
            float t = Time.unscaledTime - toastAt;
            if (toast == null || t > 3) return;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(t * 6, (3 - t) * 2)));
            var r = new Rect(60, 330, Width - 120, 120);
            Slab(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(.35f, .85f, .45f, .95f));
            Slab(r, Dark);
            Text(new Rect(r.x + 20, r.y, r.width - 40, r.height), toast, label, Good);
            GUI.color = old;
        }

        // ---------------------------------------------------------------- moradores comuns

        static readonly string[] Women = { "Ana", "Bia", "Clara", "Duda", "Elisa", "Lia", "Nina", "Rosa", "Teresa", "Vera" },
            Men = { "Beto", "Caio", "Davi", "Edu", "Gil", "Ivo", "Leo", "Nico", "Raul", "Tito" };

        void Talk(int person)
        {
            int role = refuge.RoleOf(person), built = progress.BuiltCount;
            var names = refuge.IsFemale(person) ? Women : Men;
            string line = role == 1 ? T("sp_garden") : role == 2 ? T("sp_fire") : role == 3 ? T("sp_kid") : role == 4 ? T("sp_guard") : role == 5 ? T("sp_doctor") : null;
            if (line == null)
            {
                // Quem passeia comenta o momento da cidade.
                var talk = new List<string> { T("sp" + UnityEngine.Random.Range(0, 6)) };
                if (refuge.Night) talk.Add(T("sp_night"));
                if (progress.TripOut && !progress.TripBack) talk.Add(T("sp_trip"));
                if (progress.Stock > 0) { talk.Add(T("sp_stock")); talk.Add(T("sp_stock")); }
                if (built > 0) talk.Add(T("sp_new", T("b" + (built - 1))));
                if (built < Progress.Buildings.Length) talk.Add(T("sp_goal", Progress.Buildings[built] - progress.Rescued, T("b" + built)));
                line = talk[UnityEngine.Random.Range(0, talk.Count)];
            }
            speech = names[person % names.Length] + ", " + T("ro" + Mathf.Clamp(role, 0, 5)) + "\n" + line;
            speaker = person;
            speechAt = Time.unscaledTime;
        }

        // ---------------------------------------------------------------- fichas

        Rect sheetBox;

        /// <summary>Quadro apoiado acima dos botões de baixo.</summary>
        Rect Frame(float bottom, float size)
        {
            float rise = 1 - Mathf.Clamp01((Time.unscaledTime - sheetAt) / .16f);
            sheetBox = new Rect(40, bottom - 45 - size + rise * rise * 60, Width - 80, size);
            Slab(new Rect(sheetBox.x - 4, sheetBox.y - 4, sheetBox.width + 8, sheetBox.height + 8), Edge);
            Slab(sheetBox, Dark);
            return sheetBox;
        }

        /// <summary>Retrato do morador ou, sem ele, a imagem da construção.</summary>
        static void Picture(Rect r, int resident, int building, bool shadow = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            if (resident >= 0) Icon(r, "disco", new Color(.17f, .21f, .26f));
            GUI.color = shadow ? new Color(0, 0, 0, .8f * old.a) : old;
            GUI.DrawTexture(r, Modelos.Texture(resident >= 0 ? "Refugio/m_" + ResidentPictures[resident] : "Refugio/r" + building), ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        void CloseButton(Rect box)
        {
            if (Button(new Rect(box.xMax - 200, box.y + 20, 180, 76), T("close"), new GUIStyle(button) { fontSize = 36 })) CloseSheet();
        }

        void DrawSheet(float bottom)
        {
            switch (sheet)
            {
                case Sheet.Arrivals: DrawArrivals(bottom); break;
                case Sheet.Building: DrawBuilding(bottom); break;
                case Sheet.Person: DrawResident(bottom); break;
                case Sheet.Album: DrawAlbum(bottom); break;
                case Sheet.Homes: DrawHomes(bottom); break;
                case Sheet.Mission: DrawMission(bottom); break;
                case Sheet.Trips: DrawTrips(bottom); break;
                case Sheet.Back: DrawBack(bottom); break;
                case Sheet.Upgrade: DrawUpgrade(bottom); break;
                case Sheet.Training: DrawTraining(bottom); break;
                case Sheet.Cups: DrawCups(bottom); break;
            }
        }

        void DrawArrivals(float bottom)
        {
            int seen = progress.SeenBuildings, built = progress.BuiltCount, news = built - seen;
            bool known = sheetOf == 1; // já visitava o refúgio antes de ele ter funções
            var box = Frame(bottom, news > 0 ? 560 : 360);
            Text(new Rect(box.x + 20, box.y + 16, box.width - 40, 84), known ? T("city_now") : T("city_came", progress.NewPeople), new GUIStyle(title) { fontSize = 66 }, Orange);
            Text(new Rect(box.x + 40, box.y + 100, box.width - 80, 110), T(known ? "city_now1" : "city_came1"), small);
            if (news > 0)
            {
                int shown = Mathf.Min(news, 5);
                for (int i = 0; i < shown; i++) Picture(new Rect(box.center.x + (i - shown / 2f) * 175, box.y + 205, 170, 170), -1, built - shown + i);
                string names = "";
                for (int i = 0; i < Mathf.Min(news, 3); i++) names += (i > 0 ? ", " : "") + T("b" + (built - 1 - i));
                if (news > 3) names = T("city_more", names, news - 3);
                Text(new Rect(box.x + 30, box.y + 372, box.width - 60, 60), T("city_built", names), small, Orange);
            }
            if (Button(new Rect(box.center.x - 230, box.yMax - 125, 460, 105), T("city_look"), action)) EndArrivals();
        }

        // ---------------------------------------------------------------- construções

        sealed class Act { public string Text; public Action Do; public bool Main, On = true; }
        readonly List<Act> acts = new List<Act>();
        string sheetNote;
        void Offer(string text, Action run, bool main = true, bool on = true) => acts.Add(new Act { Text = text, Do = run, Main = main, On = on });

        void DrawBuilding(float bottom)
        {
            int b = sheetOf;
            bool built = progress.Built(b), stock = built && (b == Progress.Campfire || b == Progress.Well || b == Progress.Clinic);
            acts.Clear();
            sheetNote = null;
            if (built) Describe(b); else sheetNote = T("c_future");
            const float line = 118;
            float extra = stock ? 270 : 0;
            string status = built ? sheetNote : T("city_goal", Progress.Buildings[b] - progress.Rescued, T("b" + b)) + "\n" + sheetNote;
            float noteSize = status == null ? 0 : small.CalcHeight(new GUIContent(status), Width - 140) + 22;
            var box = Frame(bottom, 300 + noteSize + acts.Count * line + extra);
            Picture(new Rect(box.x + 24, box.y + 24, 240, 240), -1, b);
            if (!built) Icon(new Rect(box.x + 170, box.y + 170, 90, 90), "cadeado", new Color(1, .85f, .5f));
            CloseButton(box);
            var leftSide = new GUIStyle(small) { alignment = TextAnchor.UpperLeft };
            Text(new Rect(box.x + 285, box.y + 24, box.width - 500, 80), T("b" + b), new GUIStyle(title) { fontSize = 70, alignment = TextAnchor.MiddleLeft }, Orange);
            Text(new Rect(box.x + 285, box.y + 112, box.width - 315, 150), Purpose(b), leftSide);
            float y = box.y + 275;
            if (status != null) Text(new Rect(box.x + 30, y, box.width - 60, noteSize - 8), status, small, new Color(1, .88f, .6f));
            y += noteSize;
            if (stock) { DrawStock(new Rect(box.x + 25, y, box.width - 50, extra - 15)); y += extra; }
            for (int i = 0; i < acts.Count; i++, y += line)
            {
                var act = acts[i];
                bool old = GUI.enabled;
                GUI.enabled = old && act.On;
                bool hit = Button(new Rect(box.x + 60, y, box.width - 120, 104), act.Text, act.Main ? new GUIStyle(action) { fontSize = 50 } : button);
                GUI.enabled = old;
                if (hit) { act.Do(); return; }
            }
        }

        /// <summary>Estado e ações de uma construção pronta.</summary>
        void Describe(int b)
        {
            var told = progress.SceneAt(b);
            if (told != Scene.None) Offer(T(told == Scene.House ? "c_house_scene" : "c_scene"), () => Tell(told, b));
            switch (b)
            {
                case Progress.Barricade:
                    sheetNote = progress.CanTakeShield ? T("c_shield_ready") : progress.ShieldReady ? T("c_shield_wait", Progress.ItemFrom[(int)Item.Barricade]) : T("c_shield_left", progress.ShieldLeft);
                    if (progress.CanTakeShield) Offer(T("c_take"), () => Received(progress.TakeShield()));
                    break;
                case Progress.Tent:
                    OfferMission(Special.Max);
                    int met = 0;
                    foreach (Resident r in Enum.GetValues(typeof(Resident))) if (progress.Met(r)) met++;
                    Offer(T("c_album", met, 6), () => OpenSheet(Sheet.Album), false);
                    break;
                case Progress.Well:
                    sheetNote = StockNote;
                    if (progress.Story > 0) OfferMission(Special.Ambulance);
                    OfferUpgrade(Upgrade.Workshop);
                    break;
                case Progress.Campfire: sheetNote = StockNote; break;
                case Progress.Clinic:
                    sheetNote = progress.Met(Resident.Helena) || told != Scene.None ? StockNote : T("c_helena");
                    break;
                case Progress.Garden:
                    sheetNote = progress.Food >= progress.FoodCap ? T("c_food_full", progress.Food, progress.FoodCap) : T("c_food", progress.Food, progress.FoodCap, RefugeConfig.FoodPerWin);
                    Offer(progress.MealsPaying > 0 ? T("c_cook", RefugeConfig.MealCost, RefugeConfig.MealCoins) : T("c_meal", RefugeConfig.MealCost), Cook, told == Scene.None, progress.CanCook);
                    OfferUpgrade(Upgrade.Garden);
                    break;
                case Progress.Tower:
                    if (progress.TripOut) sheetNote = progress.TripBack ? T("trip_back") : T("trip_out", T("tn" + (int)progress.CurrentTrip.To)) + ". " + T("trip_left", Span(progress.TripLeft));
                    Offer(T(progress.TripBack ? "trip_get" : "trips"), () => OpenSheet(progress.TripBack ? Sheet.Back : Sheet.Trips));
                    OfferMission(Special.Escort);
                    OfferUpgrade(Upgrade.Tower);
                    break;
                case Progress.House:
                    bool any = false;
                    foreach (Resident r in Enum.GetValues(typeof(Resident))) any |= progress.Met(r);
                    if (any) Offer(T("c_homes"), () => OpenSheet(Sheet.Homes), told == Scene.None); else sheetNote = T("c_homes_none");
                    break;
                case Progress.Generator:
                    Offer(T("c_lights" + progress.Lights), () => { progress.SwitchLights(); PlayerPrefs.Save(); RebuildRefuge(); }, told == Scene.None);
                    break;
                case Progress.School:
                    if (progress.MissionWon(Special.Training) && Known().Count > 0) Offer(T("train"), () => OpenSheet(Sheet.Training));
                    OfferMission(Special.Training);
                    break;
                case Progress.Antenna:
                    if (progress.CallsOpen)
                    {
                        if (progress.CallsAnswered > 0) sheetNote = T("call_count", progress.CallsAnswered);
                        OfferMission(progress.CallNow);
                        Offer(T("call_other"), () => { progress.NextCall(); PlayerPrefs.Save(); }, false);
                    }
                    else OfferMission(Special.Radio);
                    break;
                case Progress.Fountain:
                    sheetNote = (progress.Celebrated ? T("c_party_done") + "\n" : "") + T("city_supply", progress.ToNextSupply, Progress.SupplyCoins);
                    Offer(T(progress.Celebrated ? "c_party2" : "c_party"), Party);
                    break;
            }
        }

        string StockNote => progress.Stock >= progress.StockCap ? T("c_stock_full", progress.Stock, progress.StockCap)
            : T("c_stock", progress.Stock, progress.StockCap, progress.StockLeft);

        void OfferMission(Special s)
        {
            bool won = progress.MissionWon(s) && !Progress.IsCall(s);
            Offer(won ? T("c_again") : MissionText("ms", s), () => OpenSheet(Sheet.Mission, (int)s), !won);
        }

        /// <summary>A reserva que três construções dividem: as escolhas aparecem lado a lado.</summary>
        void DrawStock(Rect r)
        {
            Text(new Rect(r.x, r.y - 6, r.width, 92), T("c_shared"), small, Soft);
            var options = new List<(Supply supply, string icon, string text)>();
            if (progress.Offers(Supply.Coins)) options.Add((Supply.Coins, "moeda", T("n_coins", RefugeConfig.StockCoins)));
            if (progress.Offers(Supply.Flare)) options.Add((Supply.Flare, ItemIcons[0], "1 " + T("item0")));
            if (progress.Offers(Supply.Kit)) options.Add((Supply.Kit, "cruz", "1 " + T("item" + progress.KitItem)));
            float w = r.width / options.Count;
            for (int i = 0; i < options.Count; i++)
            {
                var o = options[i];
                var at = new Rect(r.x + i * w + 8, r.y + 92, w - 16, 150);
                bool old = GUI.enabled;
                GUI.enabled = old && progress.Stock > 0;
                bool hit = Button(at, "");
                Icon(new Rect(at.center.x - 38, at.y + 14, 76, 76), o.icon, new Color(1, 1, 1, progress.Stock > 0 ? 1 : .4f));
                Text(new Rect(at.x, at.y + 92, at.width, 50), o.text, small, progress.Stock > 0 ? Color.white : Soft);
                GUI.enabled = old;
                if (hit) { Received(progress.TakeStock(o.supply)); return; }
            }
        }

        void Cook()
        {
            if (!progress.CanCook) return;
            int coins = progress.Cook();
            PlayerPrefs.Save();
            sfx.Play("moeda");
            Toast(coins > 0 ? T("c_cooked", coins) : T("c_cooked0"));
            RefreshMarks();
            sheet = Sheet.None;
            refuge.Gather();
        }

        void Party()
        {
            bool first = !progress.Celebrated;
            progress.Celebrate();
            PlayerPrefs.Save();
            sheet = Sheet.None;
            if (first) RebuildRefuge(); else RefreshMarks();
            sfx.Play("vitoria");
            refuge.Fireworks();
        }

        // ---------------------------------------------------------------- moradores especiais

        string Benefit(int r) => T("rb" + r, RefugeConfig.FoodCapJoao);

        /// <summary>Ficha do morador: função, de onde veio, a história dele, o que já fez e as cenas para rever.</summary>
        void DrawResident(float bottom)
        {
            int r = sheetOf, scenes = 0;
            var who = (Resident)r;
            foreach (var s in Memories[r]) if (progress.SceneSeen(s)) scenes++;
            var box = Frame(bottom, 790 + (scenes > 0 ? 120 : 0));
            Picture(new Rect(box.x + 24, box.y + 30, 250, 250), r, 0);
            CloseButton(box);
            Text(new Rect(box.x + 300, box.y + 22, box.width - 520, 80), T("rn" + r), new GUIStyle(title) { fontSize = 76, alignment = TextAnchor.MiddleLeft }, Orange);
            Text(new Rect(box.x + 300, box.y + 100, box.width - 330, 50), T("rj" + r), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }, Soft);
            Text(new Rect(box.x + 300, box.y + 154, box.width - 330, 130), Benefit(r), new GUIStyle(small) { alignment = TextAnchor.UpperLeft });
            Text(new Rect(box.x + 40, box.y + 296, box.width - 80, 120), progress.Away(who) ? T("al_away") : T("rl" + r + "_" + (int)(sheetAt * 10) % 2), label, Note);
            Slab(new Rect(box.x + 24, box.y + 430, box.width - 48, 230), new Color(.12f, .15f, .19f, 1));
            Text(new Rect(box.x + 45, box.y + 436, box.width - 90, 48), T("al_from", T("rh" + r)), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Soft);
            Text(new Rect(box.x + 45, box.y + 486, box.width - 90, 170), T("rs" + r), new GUIStyle(small) { alignment = TextAnchor.UpperLeft });
            Icon(new Rect(box.x + 40, box.y + 684, 56, 56), "onibus", Soft);
            Text(new Rect(box.x + 108, box.y + 680, 420, 64), T("al_trips", progress.TripsOf(who)), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft });
            if (progress.Trained(who)) { Icon(new Rect(box.x + 560, box.y + 684, 54, 54), "visto"); Text(new Rect(box.x + 625, box.y + 680, 330, 64), T("train_done"), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Good); }
            if (scenes == 0 || !Button(new Rect(box.x + 60, box.yMax - 125, box.width - 120, 104), T("al_scene"))) return;
            // Com mais de uma história, cada toque mostra a seguinte.
            var seen = Array.FindAll(Memories[r], progress.SceneSeen);
            Tell(seen[replay++ % seen.Length], -10 - r);
        }

        void DrawAlbum(float bottom)
        {
            var box = Frame(bottom, Mathf.Min(1210, bottom - 380));
            Text(new Rect(box.x + 30, box.y + 14, box.width - 250, 90), T("album"), new GUIStyle(title) { fontSize = 72, alignment = TextAnchor.MiddleLeft }, Orange);
            CloseButton(box);
            float h = (box.height - 125) / 3, w = (box.width - 50) / 2;
            for (int r = 0; r < 6; r++)
            {
                var cell = new Rect(box.x + 20 + r % 2 * (w + 10), box.y + 112 + r / 2 * h, w, h - 10);
                bool met = progress.Met((Resident)r);
                Slab(cell, new Color(.12f, .15f, .19f, 1));
                float size = Mathf.Min(150, cell.height - 150);
                Picture(new Rect(cell.x + 14, cell.y + 14, size, size), r, 0, !met);
                var side = new GUIStyle(label) { alignment = TextAnchor.MiddleLeft };
                Text(new Rect(cell.x + size + 28, cell.y + 14, w - size - 36, 60), met ? T("rn" + r) : "?", new GUIStyle(title) { fontSize = 58, alignment = TextAnchor.MiddleLeft }, met ? Color.white : Soft);
                Text(new Rect(cell.x + size + 28, cell.y + 70, w - size - 36, 84), T(met ? "rj" + r : "unknown_one"), new GUIStyle(small) { alignment = TextAnchor.UpperLeft }, Soft);
                Text(new Rect(cell.x + 16, cell.y + size + 18, w - 32, cell.height - size - 24), met ? Benefit(r) : T("rc" + r), new GUIStyle(small) { fontSize = 34, alignment = TextAnchor.UpperLeft });
                if (met && GUI.Button(cell, GUIContent.none, GUIStyle.none)) { sfx.Play("clique"); OpenSheet(Sheet.Person, r); return; }
            }
        }

        void DrawHomes(float bottom)
        {
            var list = Known();
            var box = Frame(bottom, 140 + list.Count * 132);
            Text(new Rect(box.x + 30, box.y + 14, box.width - 250, 90), T("c_homes"), new GUIStyle(title) { fontSize = 66, alignment = TextAnchor.MiddleLeft }, Orange);
            CloseButton(box);
            for (int i = 0; i < list.Count; i++)
            {
                float y = box.y + 122 + i * 132;
                Picture(new Rect(box.x + 30, y, 116, 116), (int)list[i], 0);
                Text(new Rect(box.x + 170, y, 300, 116), T("rn" + (int)list[i]), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft });
                if (Button(new Rect(box.x + 470, y + 6, box.width - 500, 104), T("spot" + progress.SpotOf(list[i])) + "  >")) { progress.MoveNext(list[i]); PlayerPrefs.Save(); RebuildRefuge(); return; }
            }
        }

        // ---------------------------------------------------------------- missões

        Level missionLevel;
        int missionLevelOf = -1;

        string Goal(Special s)
        {
            if (missionLevelOf != (int)s) { missionLevel = SpecialMission.Build(s); missionLevelOf = (int)s; }
            int number = s == Special.Radio || s == Special.CallNight ? missionLevel.VisibleQueue : missionLevel.HordeLimit;
            return s == Special.TrainMax ? T("mo_tmax") : Progress.IsTraining(s) ? T("mo_t", number) : T("mo" + (int)s, number);
        }

        string Prize(Special s)
        {
            if (Progress.IsCall(s)) return T("n_food", progress.CallFood);
            if (Progress.IsTraining(s)) return TrainingGift(s - Special.TrainNando);
            var (coins, item) = RefugeConfig.Prizes[(int)s];
            return T("n_coins", coins) + (item >= 0 ? ", 1 " + T("item" + item) : "");
        }

        void DrawMission(float bottom)
        {
            var s = (Special)sheetOf;
            bool won = progress.MissionWon(s) && !Progress.IsCall(s);
            var box = Frame(bottom, 830);
            int who = Hero(s);
            if (Progress.IsDistrict(s)) Face(new Rect(box.x + 24, box.y + 24, 250, 250), Regions.Of(s).Voice);
            else Picture(new Rect(box.x + 24, box.y + 24, 250, 250), who, Progress.MissionPlace[sheetOf]);
            Text(new Rect(box.x + 295, box.y + 20, box.width - 320, 84), MissionText("ms", s), Fit(new GUIStyle(title) { fontSize = 70, alignment = TextAnchor.MiddleLeft }, MissionText("ms", s), box.width - 320, 84), Orange);
            Text(new Rect(box.x + 295, box.y + 106, box.width - 320, 190), MissionText("mi", s), new GUIStyle(small) { alignment = TextAnchor.UpperLeft });
            Slab(new Rect(box.x + 24, box.y + 305, box.width - 48, 170), new Color(.14f, .18f, .23f, 1));
            Icon(new Rect(box.x + 44, box.y + 350, 80, 80), "alvo");
            Text(new Rect(box.x + 145, box.y + 305, box.width - 185, 170), Goal(s), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft });
            Text(new Rect(box.x + 30, box.y + 485, box.width - 60, 80), won ? T("m_paid") : Prize(s).StartsWith("0 ") ? T("m_free") : T("m_prize", Prize(s)), label, won ? Soft : new Color(1, .85f, .35f));
            Text(new Rect(box.x + 40, box.y + 565, box.width - 80, 100), T("m_safe"), small, Soft);
            if (Button(new Rect(box.x + 40, box.yMax - 145, 380, 120), T("later"))) { if (!BackCity()) CloseSheet(); return; }
            if (Button(new Rect(box.x + 450, box.yMax - 145, box.width - 490, 120), T("start"), action)) StartSpecial(s);
        }

        /// <summary>O retrato de quem a missão procura, em cima do carro ou da pessoa marcada.</summary>
        void DrawMissionMark()
        {
            if (Event.current.type != EventType.Repaint) return;
            var level = game.Level;
            for (int i = 0; level.Group != null && i < level.Group.Length; i++)
                if (world.InLine(level.Group[i]) is Vector3 head) Symbol(Point(head) + Vector2.down * 50, GroupIcons[i % GroupIcons.Length]);
            if (level.Flagged != null) foreach (int car in level.Flagged) if (!game.HasLeft(car)) Symbol(Point(world.CarTop(car)) + Vector2.down * 30, special == Special.Corridor ? "cruz" : "engrenagem");
            if (mode != Mode.Special) return;
            if (level.Marked >= 0 && !game.HasLeft(level.Marked)) Badge(Point(world.CarTop(level.Marked)) + Vector2.down * 58, "m_max");
            if (level.Guest >= 0 && world.InLine(level.Guest) is Vector3 at) Badge(Point(at) + Vector2.down * 62, special == Special.Escort ? "m_marcos" : null);
        }

        static readonly string[] GroupIcons = { "coracao", "estrela", "losango", "casa", "raio" };

        /// <summary>Marca pequena em cima de quem importa para a história. Não muda nada na fase.</summary>
        void Symbol(Vector2 at, string icon)
        {
            Icon(Around(at, 66), "disco", Orange);
            Icon(Around(at, 58), "disco", new Color(.10f, .12f, .15f));
            Icon(Around(at, 42), icon);
        }

        void Badge(Vector2 at, string picture)
        {
            at.y += Mathf.Sin(Time.unscaledTime * 4) * 5;
            Icon(Around(at + Vector2.up * 52, 26), "disco", Orange);
            Icon(Around(at, 100), "disco", Orange);
            Icon(Around(at, 88), "disco", new Color(.12f, .15f, .19f));
            if (picture == null) Icon(Around(at, 58), "i_chamar");
            else GUI.DrawTexture(Around(at, 84), Modelos.Texture("Refugio/" + picture), ScaleMode.ScaleToFit);
        }
    }
}
