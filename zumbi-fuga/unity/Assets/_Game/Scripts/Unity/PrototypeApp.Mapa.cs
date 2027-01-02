using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>O mapa das sete regiões e as fichas de cada uma. As regras ficam em Core/Districts.cs e o cenário em Distrito.cs.</summary>
    public sealed partial class PrototypeApp
    {
        enum Ward { None, Mark, Pick, Projects, Missions, Mission, Mural, Vehicles, Trophies, Demo, Photo, Scene, Welcome, Credits }

        Distrito town;
        Ward ward, wardFrom;     // wardFrom: a ficha para onde a atual volta
        Mark wardMark;
        string[] pages;
        int pageAt;
        bool pastShown;          // a foto mostra o antes
        float aimed;             // altura da ficha para a qual a câmera já se ajustou

        static readonly Color Pale = new Color(1, .88f, .6f);

        // ---------------------------------------------------------------- abrir e fechar

        /// <summary>O botão da cidade no menu: um toque leva à região que tem a novidade.</summary>
        void OpenCity()
        {
            var to = progress.BestVisit;
            if (to.No == 1) OpenRefuge(); else OpenDistrict(to);
        }

        void OpenMap()
        {
            CloseRefuge();
            progress.PrepareRegions();
            screen = Screens.Map;
            toast = null;
            world.Show(false);
        }

        Rect DistrictArea => new Rect(left * scale, Screen.safeArea.yMin + 200 * scale, Width * scale, (height - 255 - 200) * scale);

        void OpenDistrict(Region region, bool tell = true)
        {
            CloseRefuge();
            progress.PrepareRegions();
            screen = Screens.District;
            speech = toast = null;
            ward = Ward.None;
            wardMark = null;
            aimed = 0;
            world.Show(false);
            town.Show(progress, region, progress.Won, progress.LookedAt, DistrictArea);
            progress.Look();
            PlayerPrefs.Save();
            if (!tell) return;
            if (progress.WelcomeBack) OpenWard(Ward.Welcome, null);
            else if (progress.Waiting(region) is Mark m) TellMark(m, Ward.None);
        }

        void RebuildDistrict()
        {
            town.Show(progress, town.Region, progress.Won, progress.Won, DistrictArea);
            aimed = 0;
        }

        void OpenWard(Ward kind, Mark mark, Ward from = Ward.None)
        {
            ward = kind;
            wardMark = mark;
            wardFrom = from;
            sheetAt = Time.unscaledTime;
            speech = null;
            scroll = 0;
            aimed = 0;
            if (kind == Ward.None) { aimed = 0; town.Focus(null, DistrictArea); }
        }

        /// <summary>Voltar fecha uma ficha por vez; sem ficha, vai da região para o mapa e do mapa para o menu.</summary>
        bool BackCity()
        {
            if (cine != null) { EndCine(); return true; }
            if (screen == Screens.Map) { CloseRefuge(); OpenMenu(); return true; }
            if (screen != Screens.District) return false;
            switch (ward)
            {
                case Ward.None: OpenMap(); break;
                case Ward.Scene: EndMarkScene(); break;
                case Ward.Welcome: EndWelcome(); break;
                case Ward.Photo: if (pastShown) RebuildDistrict(); pastShown = false; OpenWard(Ward.Mark, wardMark); break;
                case Ward.Mark: OpenWard(Ward.None, null); break;
                default: OpenWard(wardFrom, wardMark); break;
            }
            return true;
        }

        void EndWelcome()
        {
            progress.SeeWelcome();
            PlayerPrefs.Save();
            OpenWard(Ward.None, null);
        }

        // ---------------------------------------------------------------- mapa

        Vector2 NodeAt(int i) => new Vector2(i % 2 == 0 ? 205 : Width - 205, MapTop + MapRow * (Regions.All.Length - 1 - i) + MapRow / 2);
        float MapTop => 168;
        float MapRow => (height - 335 - MapTop) / Regions.All.Length;

        void DrawMap()
        {
            float bottom = height - 175;
            if (Event.current.type == EventType.Repaint) DrawLand();
            Text(new Rect(0, 24, Width, 100), T("map"), new GUIStyle(title) { fontSize = 84 });
            int hole = progress.MissingLevel;
            var next = progress.NextMark;
            Text(new Rect(40, 108, Width - 80, 50), hole > 0 ? T("map_hole", hole) : next == null ? T("map_all") : T("map_next", T("mk" + next.No), next.Level), small, hole > 0 ? Pale : Orange);

            bool teased = false;
            for (int i = 0; i < Regions.All.Length; i++)
            {
                var region = Regions.All[i];
                bool open = progress.RegionOpen(region), now = region == progress.RegionNow;
                var at = NodeAt(i);
                float size = Mathf.Min(MapRow - 4, 260);
                var face = Around(at, size);
                bool right = i % 2 == 0;
                var card = new Rect(right ? 350 : 30, at.y - 82, Width - 380, 164);
                if (GUI.Button(new Rect(20, at.y - MapRow / 2 + 4, Width - 40, MapRow - 8), GUIContent.none, GUIStyle.none))
                {
                    sfx.Play("clique");
                    if (!open) Toast(T("map_level", region.From));
                    else if (region.No == 1) { CloseRefuge(); OpenRefuge(); return; }
                    else { OpenDistrict(region); return; }
                }
                if (now) Icon(Around(at, size * 1.25f), "brilho", new Color(1, .7f, .25f, .55f + .2f * Mathf.Sin(Time.unscaledTime * 3)));
                MapPicture(face, region, open);
                Slab(new Rect(card.x - 3, card.y - 3, card.width + 6, card.height + 6), now ? Edge : new Color(0, 0, 0, .35f));
                Slab(card, new Color(.05f, .06f, .08f, open ? .92f : .72f));
                var side = new GUIStyle(title) { fontSize = 56, alignment = TextAnchor.MiddleLeft };
                Text(new Rect(card.x + 24, card.y + 6, card.width - 48, 64), T("rg" + region.No), side, open ? now ? Orange : Color.white : Soft);
                string line = !open ? teased ? T("map_level", region.From) : T("rt" + region.No) + "\n" + T("map_level", region.From) : MapLine(region);
                if (!open) teased = true;
                Text(new Rect(card.x + 24, card.y + 66, card.width - 48, 62), line, Fit(new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft }, line, card.width - 48, 62), Soft);
                if (open)
                {
                    float part = region.No == 1 ? Mathf.Clamp01(progress.Won / (float)region.To) : progress.RegionPart(region);
                    Bar(new Rect(card.x + 26, card.yMax - 28, card.width - 52, 12), part, part >= 1 ? Good : Orange);
                }
                else Icon(Around(at, 74), "cadeado", new Color(1, .85f, .5f));
                bool news = region.No == 1 ? progress.RefugeNews : open && progress.Waiting(region) != null;
                if (news) Icon(Around(new Vector2(at.x + (right ? size * .36f : -size * .36f), at.y - size * .36f + Mathf.Sin(Time.unscaledTime * 3.4f) * 5), 70), "novo");
            }
            DrawReceipt();

            Icon(new Rect(-left, bottom - 145, Screen.width / scale, 380), null, new Color(.04f, .05f, .06f, .82f));
            var current = progress.RegionOpen(progress.RegionNow) ? progress.RegionNow : Regions.All[Mathf.Max(0, progress.RegionNow.No - 2)];
            if (Button(new Rect(90, bottom - 125, 435, 105), T("map_old"), new GUIStyle(button) { fontSize = 38 })) { CloseRefuge(); OpenRefuge(); return; }
            if (Button(new Rect(555, bottom - 125, 435, 105), T("map_now"), new GUIStyle(button) { fontSize = 38 })) { if (current.No == 1) { CloseRefuge(); OpenRefuge(); } else OpenDistrict(current); return; }
            if (Button(new Rect(90, bottom, 380, 130), T("back"))) { CloseRefuge(); OpenMenu(); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("play"), action)) { CloseRefuge(); Load(NextLevel); }
        }

        /// <summary>A fase que o botão Jogar abre: a que ficou para trás, se houver, ou a próxima.</summary>
        int NextLevel => progress.Unlocked;

        string MapLine(Region region)
        {
            if (region.No == 1)
                return progress.BuiltCount < Progress.Buildings.Length ? T("city_goal", Progress.Buildings[progress.BuiltCount] - progress.Rescued, T("b" + progress.BuiltCount)) : T("map_done");
            foreach (var m in region.Marks) if (!progress.Reached(m)) return T("map_next", T("mk" + m.No), m.Level);
            return T("map_done");
        }

        /// <summary>O terreno, a estrada e o que as obras já ligaram nela. Só imagens simples: a tela não mantém nenhuma região carregada.</summary>
        void DrawLand()
        {
            Icon(new Rect(-left, -top, Screen.width / scale, Screen.height / scale), null, new Color(.13f, .19f, .13f));
            for (int i = 0; i < 26; i++)
            {
                float y = (i * 167 + 90) % height, x = i * 397 % 1080;
                Icon(Around(new Vector2(x, y), 190 + i % 5 * 70), "brilho", i % 3 == 0 ? new Color(.25f, .36f, .18f, .5f) : new Color(.07f, .11f, .08f, .55f));
            }
            bool buses = progress.Won >= 650, grid = progress.Won >= 750;
            for (int i = 0; i + 1 < Regions.All.Length; i++)
            {
                Vector2 a = NodeAt(i), b = NodeAt(i + 1);
                bool open = progress.RegionOpen(Regions.All[i + 1]);
                for (int pass = 0; pass < 2; pass++)
                    for (int s = 0; s < 12; s++)
                        Strip(Road(a, b, s / 12f), Road(a, b, (s + 1) / 12f), pass == 0 ? 74 : 58, pass == 0 ? new Color(.06f, .07f, .07f) : open ? new Color(.36f, .36f, .38f) : new Color(.17f, .18f, .19f));
                for (int s = 1; s < 12; s += 2) Icon(Around(Road(a, b, s / 12f), 13), "disco", open ? new Color(1, .84f, .35f) : new Color(.3f, .3f, .28f));
                if (!open) continue;
                if (grid) for (int s = 1; s < 7; s++) Icon(Around(Road(a, b, s / 7f) + Vector2.up * -34, 46), "brilho", new Color(1, .85f, .5f, .8f));
                if (buses) Icon(Around(Road(a, b, Mathf.PingPong(Time.unscaledTime * .11f + i * .37f, 1)), 52), "onibus", new Color(1, .75f, .2f));
            }
            // As linhas de ônibus escolhidas na Central de Transporte.
            var walls = Regions.All[5];
            for (int p = 0; p < walls.Projects.Length; p++)
            {
                if (!progress.ProjectDone(walls.Projects[p])) continue;
                var (from, to, color) = p == 0 ? (0, 1, new Color(1, .8f, .2f)) : p == 1 ? (2, 4, new Color(.3f, .7f, 1)) : (4, 5, new Color(1, .45f, .35f));
                for (int i = from; i < to; i++)
                    for (int s = 0; s <= 16; s++) Icon(Around(Road(NodeAt(i), NodeAt(i + 1), s / 16f) + new Vector2(22, 0), 11), "disco", color);
            }
        }

        /// <summary>Um trecho reto de estrada, em qualquer direção.</summary>
        static void Strip(Vector2 a, Vector2 b, float w, Color color)
        {
            var old = GUI.matrix;
            var d = b - a;
            GUI.matrix = old * Matrix4x4.TRS((a + b) / 2, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            Icon(new Rect(-d.magnitude / 2 - w * .18f, -w / 2, d.magnitude + w * .36f, w), null, color);
            GUI.matrix = old;
        }

        static Vector2 Road(Vector2 a, Vector2 b, float t) => new Vector2(Mathf.Lerp(a.x, b.x, Mathf.SmoothStep(0, 1, t)), Mathf.Lerp(a.y, b.y, t));

        /// <summary>Miniatura da região; fechada, só a silhueta.</summary>
        void MapPicture(Rect r, Region region, bool open)
        {
            if (Event.current.type != EventType.Repaint) return;
            var picture = Modelos.Texture(region.No == 1 ? "Refugio/r11" : "Refugio/d" + region.No);
            var old = GUI.color;
            GUI.color = (open ? Color.white : new Color(.03f, .04f, .05f, .92f)) * old;
            if (picture != null) GUI.DrawTexture(r, picture, ScaleMode.ScaleToFit);
            else Icon(r, "casa");
            GUI.color = old;
        }

        // ---------------------------------------------------------------- a região

        void DrawDistrict()
        {
            bool free = GUI.enabled;
            float now = Time.unscaledTime, bottom = height - 175;
            var region = town.Region;
            Icon(new Rect(-left, -top, Screen.width / scale, top + 245), null, new Color(.04f, .05f, .06f, .86f));
            Text(new Rect(20, 12, Width - 40, 92), T("rg" + region.No), refugeTitle ??= new GUIStyle(title) { fontSize = 78 });
            float part = progress.RegionPart(region);
            Bar(new Rect(120, 112, Width - 240, 20), part, part >= 1 ? Good : Orange);
            Text(new Rect(30, 140, Width - 60, 90), part >= 1 && region.No < 7 && !progress.RegionOpen(Regions.All[region.No])
                ? T("map_done") + ". " + T("rg" + (region.No + 1)) + ": " + T("map_level", Regions.All[region.No].From) : MapLine(region), small, Orange);

            if (ward == Ward.None) DrawTownMarks();
            if (speech != null && now < speechAt + 3.6f && ward == Ward.None) Balloon(Point(town.Head(speaker)), speech);

            Icon(new Rect(-left, bottom - 25, Screen.width / scale, 260), null, new Color(.04f, .05f, .06f, .82f));
            if (ward == Ward.Scene) { DrawMarkScene(bottom); SwallowWard(); return; }
            if (ward == Ward.Photo) { DrawPhoto(bottom); SwallowWard(); return; }
            if (Button(new Rect(90, bottom, 380, 130), T("map_open"))) { OpenMap(); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("play"), action)) { CloseRefuge(); Load(NextLevel); return; }
            if (ward != Ward.None)
            {
                DrawWard(bottom);
                DrawReceipt();
                SwallowWard();
                return;
            }
            DrawReceipt();

            var e = Event.current;
            if (!free || e.type != EventType.MouseDown || e.button != 0 || e.mousePosition.y < 245 || e.mousePosition.y > bottom - 25) return;
            foreach (var m in region.Marks)
                if (Vector2.Distance(e.mousePosition, TownPoint(m)) < 56) { TouchMark(m); e.Use(); return; }
            var (person, mark) = town.Pick2(new Vector2((e.mousePosition.x + left) * scale, Screen.height - (e.mousePosition.y + top) * scale));
            if (person >= 0) { sfx.Play("clique"); TalkTown(person); }
            else if (mark != null) TouchMark(mark);
            e.Use();
        }

        /// <summary>Uma obra com história nova conta a história; as outras abrem a ficha.</summary>
        void TouchMark(Mark m)
        {
            sfx.Play("clique");
            if (progress.Waiting(town.Region) == m) TellMark(m, Ward.Mark); else OpenWard(Ward.Mark, m);
        }

        void TalkTown(int person)
        {
            int pick = (person + Mathf.FloorToInt(Time.unscaledTime)) % 3;
            string line = null;
            // Uma fala da região que a campanha já liberou, ou o que vem a seguir.
            if (pick > 0)
            {
                var heard = Talks(town.Region);
                if (heard.Count > 0) line = T(heard[UnityEngine.Random.Range(0, heard.Count)].key);
            }
            speech = line ?? MapLine(town.Region);
            speaker = person;
            speechAt = Time.unscaledTime;
        }

        List<(int level, string key)> Talks(Region region)
        {
            var list = new List<(int, string)>();
            for (int n = region.From / 10 * 10; n <= Mathf.Min(progress.Won, region.To); n += 10)
                if (n >= region.From && Regions.NewsAt(n, out var kind, out int index) && kind == Regions.NewsKind.Talk) list.Add((n, "xl" + region.No + "_" + index));
            return list;
        }

        Vector2 TownPoint(Mark m)
        {
            var p = Point(town.Top(m));
            return new Vector2(Mathf.Clamp(p.x, 60, Width - 60), Mathf.Clamp(p.y - 26, 300, height - 260));
        }

        /// <summary>História nova: exclamação. Algo para fazer: alvo pequeno. Obra futura: o número da fase.</summary>
        void DrawTownMarks()
        {
            float now = Time.unscaledTime;
            var waiting = progress.Waiting(town.Region);
            bool first = true;
            foreach (var m in town.Region.Marks)
            {
                var at = TownPoint(m);
                if (!progress.Reached(m))
                {
                    float w = first ? 120 : 92, h = first ? 60 : 46;
                    Slab(new Rect(at.x - w / 2, at.y - h / 2, w, h), new Color(.03f, .03f, .04f, .82f));
                    Icon(new Rect(at.x - w / 2 + 8, at.y - h * .32f, h * .64f, h * .64f), "cadeado", first ? new Color(1, .85f, .5f) : Soft);
                    Text(new Rect(at.x - w / 2 + h * .6f, at.y - h / 2, w - h * .6f, h), m.Level.ToString(), first ? small : tiny, first ? Orange : Soft);
                    first = false;
                    continue;
                }
                if (m == waiting)
                {
                    at.y += Mathf.Sin(now * 3.4f) * 7;
                    Icon(Around(at, 96), "disco", new Color(.03f, .03f, .04f, .85f));
                    Icon(Around(at, 80), "novo");
                }
                else if (Todo(m) is string icon)
                {
                    Icon(Around(at, 58), "disco", new Color(.03f, .03f, .04f, .75f));
                    Icon(Around(at, 42), icon, new Color(1, 1, 1, .9f));
                }
            }
        }

        /// <summary>O que ainda dá para fazer numa obra aberta, como ícone, ou null.</summary>
        string Todo(Mark m)
        {
            if ((m.Feature == Feature.Choice || m.Feature == Feature.Ending) && progress.Chosen(m.Pick) == 0) return "pincel";
            if (m.Feature == Feature.Projects)
            {
                var region = Regions.Of(m);
                var working = progress.Working(region);
                if (Array.Exists(region.Projects, p => !progress.ProjectDone(p)) && (working == null || progress.ProjectDone(working))) return "engrenagem";
            }
            return Array.Exists(m.Missions, s => !progress.MissionWon(s)) ? "alvo" : null;
        }

        void SwallowWard()
        {
            var e = Event.current;
            if (!e.isMouse && e.type != EventType.ScrollWheel) return;
            if (e.type == EventType.MouseDown && GUI.enabled && ward != Ward.Scene && ward != Ward.Welcome && ward != Ward.Photo && ward != Ward.None
                && Time.unscaledTime > sheetAt + .25f && !sheetBox.Contains(e.mousePosition) && e.mousePosition.y < height - 200) { sfx.Play("clique"); BackCity(); }
            if (e.type != EventType.Used) e.Use();
        }

        // ---------------------------------------------------------------- fichas da região

        void DrawWard(float bottom)
        {
            switch (ward)
            {
                case Ward.Mark: DrawMark(bottom); break;
                case Ward.Pick: DrawPick(bottom); break;
                case Ward.Projects: DrawProjects(bottom); break;
                case Ward.Missions: DrawMissionList(bottom); break;
                case Ward.Mission: DrawMission(bottom); break;
                case Ward.Mural: DrawMural(bottom); break;
                case Ward.Vehicles: DrawVehicles(bottom); break;
                case Ward.Trophies: DrawTrophies(bottom); break;
                case Ward.Demo: DrawDemo(bottom); break;
                case Ward.Welcome: DrawWelcome(bottom); break;
                case Ward.Credits: DrawCredits(bottom); break;
            }
        }

        /// <summary>O quadro da ficha; a câmera mostra a obra no espaço que sobra em cima.</summary>
        Rect WardFrame(float bottom, float size)
        {
            if (wardMark != null && aimed != size && Event.current.type == EventType.Repaint)
            {
                aimed = size;
                float free = bottom - 45 - size - 260;
                if (free > 260) town.Focus(wardMark, new Rect(left * scale, Screen.height - (bottom - 55 - size + top) * scale, Width * scale, free * scale));
                else town.Focus(null, DistrictArea);
            }
            return Frame(bottom, size);
        }

        void CloseWard(Rect box) { if (Button(new Rect(box.xMax - 200, box.y + 20, 180, 76), T("close"), new GUIStyle(button) { fontSize = 36 })) BackCity(); }

        void Head(Rect box, string text, float size = 64) => Text(new Rect(box.x + 30, box.y + 14, box.width - 250, 90), text, new GUIStyle(title) { fontSize = Mathf.RoundToInt(size), alignment = TextAnchor.MiddleLeft }, Orange);

        static readonly string[] VoicePictures = { "nando", "helena", "joao", "marcos", "sofia", "max", "ines", "jade", "iris", "dalva", "otto" };
        string VoiceName(Voice v) => T(((int)v < 6 ? "rn" : "vn") + (int)v);

        static void Face(Rect r, Voice v)
        {
            if (Event.current.type != EventType.Repaint) return;
            Icon(r, "disco", new Color(.17f, .21f, .26f));
            var picture = Modelos.Texture("Refugio/m_" + VoicePictures[(int)v]);
            if (picture != null) GUI.DrawTexture(r, picture, ScaleMode.ScaleToFit); else Icon(new Rect(r.x + r.width * .2f, r.y + r.height * .2f, r.width * .6f, r.height * .6f), "pessoa");
        }

        string Gives(Mark m)
        {
            switch (m.Perk)
            {
                case Perk.Pantry: return T("mb" + m.No, RefugeConfig.PantryRoom);
                case Perk.Recycling: return T("mb" + m.No, Progress.RecycledEffort, Progress.TripEffort);
                case Perk.Storage: return T("mb" + m.No, 1);
                case Perk.Shield: return T("mb" + m.No, RefugeConfig.ShieldEverySafe);
                case Perk.Calls: return T("mb" + m.No, RefugeConfig.CallFood + 1);
                default: return T("mb" + m.No);
            }
        }

        void DrawMark(float bottom)
        {
            var m = wardMark;
            bool open = progress.Reached(m);
            acts.Clear();
            if (open) OfferMark(m);
            const float line = 118;
            string gives = Gives(m);
            float w = Width - 80 - 60, body = small.CalcHeight(new GUIContent(gives), w) + 20;
            var box = WardFrame(bottom, 250 + body + (open ? 0 : 60) + acts.Count * line);
            Face(new Rect(box.x + 24, box.y + 24, 190, 190), m.Voice);
            CloseWard(box);
            Text(new Rect(box.x + 235, box.y + 20, box.width - 450, 110), T("mk" + m.No), Fit(new GUIStyle(title) { fontSize = 60, alignment = TextAnchor.MiddleLeft }, T("mk" + m.No), box.width - 450, 110), Orange);
            int stage = progress.WorkStage(m);
            Text(new Rect(box.x + 235, box.y + 126, box.width - 260, 50), T("work" + stage), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, open ? Good : Pale);
            for (int i = 0; i < Progress.Ready; i++) Icon(new Rect(box.x + 237 + i * 92, box.y + 186, 84, 14), null, i < stage ? open ? Good : Orange : new Color(.22f, .25f, .30f));
            float y = box.y + 232;
            if (!open) { Text(new Rect(box.x + 30, y, box.width - 60, 54), T("d_level", m.Level), label, Orange); y += 60; }
            Text(new Rect(box.x + 30, y, w, body), gives, small);
            y += body + 4;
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

        void OfferMark(Mark m)
        {
            void To(Ward w) => OpenWard(w, m, Ward.Mark);
            switch (m.Feature)
            {
                case Feature.Choice: Offer(T("d_pick"), () => To(Ward.Pick)); break;
                case Feature.Projects: Offer(T("d_project"), () => To(Ward.Projects)); break;
                case Feature.Mural: Offer(T("d_mural"), () => To(Ward.Mural)); break;
                case Feature.Vehicles: Offer(T("d_cars"), () => To(Ward.Vehicles)); break;
                case Feature.Trophies: Offer(T("d_trophies"), () => To(Ward.Trophies)); break;
                case Feature.Demo: Offer(T("d_demo"), () => { demoStep = 0; To(Ward.Demo); }); break;
                case Feature.Trips: Offer(T("d_trip"), () => { CloseRefuge(); OpenRefuge(); if (sheet == Sheet.None) OpenSheet(progress.TripBack ? Sheet.Back : Sheet.Trips); }); break;
                case Feature.Ending:
                    Offer(T("d_ending"), () => StartCine(m, false));
                    Offer(T("d_pick"), () => To(Ward.Pick), false);
                    Offer(T("d_credits"), () => To(Ward.Credits), false);
                    break;
            }
            if (m.Missions.Length == 1) Offer(T("ms" + (int)m.Missions[0]), () => OpenTownMission(m, m.Missions[0]), !progress.MissionWon(m.Missions[0]));
            else if (m.Missions.Length > 1) Offer(T("d_missions"), () => To(Ward.Missions));
            if (m.Feature == Feature.Joint && Online) Offer(T("d_joint"), () => { CloseRefuge(); OpenFriends(); }, false);
            if (m.Level == Regions.Of(m).To) Offer(T("d_photo"), () => To(Ward.Photo), m.Feature == Feature.Photo);
            Offer(T(progress.Told(m) ? "d_again" : "d_scene"), () => { if (m.Level == 100) StartCine(m, false); else TellMark(m, Ward.Mark); }, false);
        }

        void OpenTownMission(Mark m, Special s)
        {
            sheetOf = (int)s;
            OpenWard(Ward.Mission, m, m.Missions.Length > 1 ? Ward.Missions : Ward.Mark);
        }

        void DrawPick(float bottom)
        {
            var p = wardMark.Pick;
            var box = WardFrame(bottom, 400);
            Head(box, T("pk" + (int)p));
            CloseWard(box);
            for (int i = 1; i <= Regions.Options; i++)
            {
                bool on = progress.Chosen(p) == i;
                var r = new Rect(box.x + 24 + (i - 1) * 322, box.y + 125, 308, 170);
                if (Button(r, T("pk" + (int)p + "_" + i), on ? new GUIStyle(action) { fontSize = 38 } : new GUIStyle(button) { fontSize = 36 }) && progress.Choose(p, i))
                {
                    PlayerPrefs.Save();
                    RebuildDistrict();
                    town.Sparkle(wardMark);
                    return;
                }
                if (on) Icon(new Rect(r.xMax - 56, r.y + 8, 46, 46), "visto");
            }
            Text(new Rect(box.x + 30, box.y + 308, box.width - 60, 70), T("d_free"), small, Soft);
        }

        void DrawProjects(float bottom)
        {
            var region = town.Region;
            const float row = 190;
            bool trips = region.No == 3;
            var box = WardFrame(bottom, 260 + region.Projects.Length * row);
            Head(box, T("d_project"));
            CloseWard(box);
            int stored = progress.Effort(region);
            Text(new Rect(box.x + 30, box.y + 104, box.width - 60, 96), T("d_projects") + " " + T(trips ? "d_trips3" : "d_trips"), new GUIStyle(small) { fontSize = 34 }, Soft);
            float y = box.y + 205;
            var side = new GUIStyle(label) { alignment = TextAnchor.MiddleLeft };
            foreach (var p in region.Projects)
            {
                var r = new Rect(box.x + 20, y, box.width - 40, row - 12);
                y += row;
                bool done = progress.ProjectDone(p), on = progress.Working(region) == p && !done;
                Slab(r, on ? new Color(.20f, .17f, .10f, 1) : new Color(.12f, .15f, .19f, 1));
                Text(new Rect(r.x + 24, r.y + 6, r.width - 350, 56), T("pj" + p.No), side, done ? Good : on ? Orange : Color.white);
                Text(new Rect(r.x + 24, r.y + 60, r.width - 350, 78), T("pd" + p.No), new GUIStyle(tiny) { alignment = TextAnchor.UpperLeft }, Soft);
                Bar(new Rect(r.x + 26, r.yMax - 32, r.width - 380, 18), progress.Points(p) / (float)p.Need, done ? Good : Orange);
                Text(new Rect(r.xMax - 316, r.y + 8, 300, 50), T("d_points", progress.Points(p), p.Need), small);
                var button2 = new Rect(r.xMax - 316, r.y + 66, 300, 96);
                if (done || on) Text(button2, T(done ? "d_ready" : "d_working"), label, done ? Good : Orange);
                else if (Button(button2, T("d_start"), new GUIStyle(action) { fontSize = 38 }) && progress.Work(region, p))
                {
                    PlayerPrefs.Save();
                    RebuildDistrict();
                    sfx.Play("obra");
                    if (progress.ProjectDone(p)) { sfx.Play("vitoria"); town.Sparkle(wardMark); }
                    return;
                }
            }
            if (stored > 0) Text(new Rect(box.x + 30, y - 2, box.width - 60, 50), T("d_stored", stored), small, Pale);
        }

        void DrawMissionList(float bottom)
        {
            var list = wardMark.Missions;
            float row = list.Length > 4 ? 104 : 130;
            var box = WardFrame(bottom, 130 + list.Length * row);
            Head(box, T("mk" + wardMark.No));
            CloseWard(box);
            for (int i = 0; i < list.Length; i++)
            {
                var s = list[i];
                var r = new Rect(box.x + 20, box.y + 118 + i * row, box.width - 40, row - 10);
                bool won = progress.MissionWon(s);
                Slab(r, new Color(.12f, .15f, .19f, 1));
                Icon(new Rect(r.x + 20, r.center.y - 28, 56, 56), won ? "visto" : "alvo");
                Text(new Rect(r.x + 95, r.y, r.width - 330, r.height), T("ms" + (int)s), new GUIStyle(label) { fontSize = 42, alignment = TextAnchor.MiddleLeft }, won ? Good : Color.white);
                if (Button(new Rect(r.xMax - 230, r.y + 6, 214, r.height - 12), T("start"), new GUIStyle(won ? button : action) { fontSize = 42 })) { OpenTownMission(wardMark, s); return; }
            }
        }

        // ---------------------------------------------------------------- mural, veículos, troféus e sensores

        void DrawMural(float bottom)
        {
            var talks = new List<(int level, string key)>();
            int all = 0;
            foreach (var r in Regions.All)
            {
                talks.AddRange(Talks(r));
                for (int n = (r.From + 9) / 10 * 10; n <= r.To; n += 10) if (Regions.NewsAt(n, out var kind, out _) && kind == Regions.NewsKind.Talk) all++;
            }
            float size = Mathf.Min(1350, height - 560);
            var box = WardFrame(bottom, size);
            Head(box, T("mural"));
            CloseWard(box);
            Text(new Rect(box.x + 30, box.y + 98, box.width - 60, 50), T("mural_sub", talks.Count, all), small, Soft);
            var quote = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft };
            Mark told = null;
            Scroll(new Rect(box.x + 20, box.y + 156, box.width - 40, box.height - 176), _ =>
            {
                float y = 0, w = box.width - 40;
                for (int i = talks.Count - 1; i >= 0; i--)
                {
                    string text = "“" + T(talks[i].key) + "”";
                    float h = quote.CalcHeight(new GUIContent(text), w - 150) + 62;
                    Slab(new Rect(0, y, w, h - 10), new Color(.12f, .15f, .19f, 1));
                    Icon(new Rect(22, y + h / 2 - 45, 80, 80), "disco", new Color(.17f, .21f, .26f));
                    Icon(new Rect(38, y + h / 2 - 29, 48, 48), "pessoa", new[] { Orange, new Color(.5f, .8f, 1), Good, new Color(1, .7f, .8f) }[i % 4]);
                    Text(new Rect(125, y + 6, w - 150, h - 56), text, quote);
                    Text(new Rect(125, y + h - 54, w - 150, 40), T("rg" + Regions.Of(talks[i].level).No) + ", " + T("level", talks[i].level), new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft }, Soft);
                    y += h;
                }
                Text(new Rect(0, y + 8, w, 64), T("mural_scene"), label, Orange);
                y += 80;
                foreach (var m in Regions.Marks)
                {
                    if (!progress.Reached(m)) continue;
                    Slab(new Rect(0, y, w, 92), new Color(.12f, .15f, .19f, 1));
                    Face(new Rect(14, y + 6, 80, 80), m.Voice);
                    Text(new Rect(112, y, w - 300, 92), T("mk" + m.No), new GUIStyle(label) { fontSize = 40, alignment = TextAnchor.MiddleLeft });
                    if (Button(new Rect(w - 180, y + 8, 166, 76), "", button)) told = m;
                    Icon(Around(new Vector2(w - 97, y + 46), 52), "play");
                    y += 100;
                }
                return y;
            });
            if (told != null) { var home = wardMark; TellMark(told, Ward.Mural); sceneHome = home; }
        }

        void DrawVehicles(float bottom)
        {
            var region = Regions.All[2];
            const float row = 150;
            var box = WardFrame(bottom, 130 + region.Projects.Length * row);
            Head(box, T("mk" + wardMark.No), 58);
            CloseWard(box);
            for (int i = 0; i < region.Projects.Length; i++)
            {
                var p = region.Projects[i];
                bool done = progress.ProjectDone(p);
                var r = new Rect(box.x + 20, box.y + 118 + i * row, box.width - 40, row - 12);
                Slab(r, new Color(.12f, .15f, .19f, 1));
                Icon(new Rect(r.x + 24, r.center.y - 42, 84, 84), done ? "onibus" : "cadeado", done ? Orange : Soft);
                Text(new Rect(r.x + 132, r.y + 6, r.width - 160, 54), T("pj" + p.No), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }, done ? Good : Soft);
                Text(new Rect(r.x + 132, r.y + 58, r.width - 160, 76), done ? T("pd" + p.No) : T("d_points", progress.Points(p), p.Need), new GUIStyle(small) { fontSize = 35, alignment = TextAnchor.UpperLeft }, done ? Color.white : Soft);
            }
        }

        void DrawTrophies(float bottom)
        {
            const float row = 92;
            var box = WardFrame(bottom, 330 + Progress.Badges.Length * row);
            Head(box, T("mk" + wardMark.No));
            CloseWard(box);
            float y = box.y + 118;
            foreach (int b in Progress.Badges)
            {
                bool on = progress.Won >= b;
                Icon(new Rect(box.x + 50, y + 4, 76, 76), "trofeu_claro", on ? Metals[0] : new Color(.25f, .28f, .32f));
                Text(new Rect(box.x + 150, y, 560, row), on ? T("bd" + b) : "?", new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }, on ? Color.white : Soft);
                Text(new Rect(box.xMax - 300, y, 260, row), T("level", b), new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, Soft);
                y += row;
            }
            Totals(new Rect(box.x + 30, y + 10, box.width - 60, 180));
        }

        void Totals(Rect r)
        {
            int stars = StarsWon();
            string[] lines = { T("total_people", progress.Rescued.ToString("N0", Culture)), T("total_cars", progress.CarsOut.ToString("N0", Culture)), T("total_stars", stars.ToString("N0", Culture), (LevelGenerator.LevelCount * 3).ToString("N0", Culture)) };
            string[] icons = { "pessoa", "onibus", "estrela" };
            for (int i = 0; i < 3; i++)
            {
                Icon(new Rect(r.x + 170, r.y + i * 58 + 4, 46, 46), icons[i], i < 2 ? Orange : Color.white);
                Text(new Rect(r.x + 236, r.y + i * 58, r.width - 260, 54), lines[i], new GUIStyle(label) { fontSize = 42, alignment = TextAnchor.MiddleLeft });
            }
        }

        System.Globalization.CultureInfo Culture => System.Globalization.CultureInfo.InvariantCulture is var c && language == Language.En ? c : Dotted;
        static readonly System.Globalization.CultureInfo Dotted = MakeDotted();
        static System.Globalization.CultureInfo MakeDotted()
        {
            var c = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
            c.NumberFormat.NumberGroupSeparator = ".";
            return c;
        }

        int demoStep, demoAdd;
        float demoAt;

        /// <summary>Os sensores mostram quantos passos cada barulho vale, com os sons das fases.</summary>
        void DrawDemo(float bottom)
        {
            var box = WardFrame(bottom, 480);
            Head(box, T("mk" + wardMark.No));
            CloseWard(box);
            const int lights = 8;
            float t = Time.unscaledTime - demoAt;
            int shown = Mathf.Min(demoStep, demoStep - demoAdd + Mathf.FloorToInt(t / .45f));
            if (demoStep >= lights && t > 2.4f) { demoStep = demoAdd = 0; shown = 0; }
            for (int i = 0; i < lights; i++)
            {
                var at = new Vector2(box.x + 80 + i * (box.width - 160) / (lights - 1), box.y + 190);
                Icon(Around(at, 88), "disco", i < shown ? Color.Lerp(new Color(1, .75f, .2f), Danger, i / 7f) : new Color(.17f, .2f, .24f));
                if (i == shown - 1) Icon(Around(at, 66), "caveira");
            }
            string[] sounds = { "buzina", "motor", "alarme" };
            int[] noise = { 1, 1, GameState.AlarmNoise };
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(box.x + 24 + i * 322, box.y + 275, 308, 175);
                if (!GUI.Button(r, GUIContent.none, button)) { }
                else { sfx.Play(sounds[i]); if (demoStep >= lights) demoStep = 0; demoAdd = noise[i]; demoStep = Mathf.Min(lights, demoStep + demoAdd); demoAt = Time.unscaledTime; }
                Text(new Rect(r.x + 10, r.y + 12, r.width - 20, 90), T("demo" + i), label);
                Text(new Rect(r.x + 10, r.y + 100, r.width - 20, 60), T("demo_steps", noise[i]), small, Pale);
            }
        }

        void DrawWelcome(float bottom)
        {
            int open = 0, works = 0;
            foreach (var r in Regions.All) if (progress.RegionOpen(r)) open++;
            foreach (var m in Regions.Marks) if (progress.Reached(m)) works++;
            var box = Frame(bottom, 560);
            Text(new Rect(box.x + 20, box.y + 16, box.width - 40, 90), T("welcome"), new GUIStyle(title) { fontSize = 56 }, Orange);
            Text(new Rect(box.x + 40, box.y + 110, box.width - 80, 290), T("welcome1", progress.Won, open, works), label);
            if (Button(new Rect(box.center.x - 230, box.yMax - 125, 460, 105), T("city_look"), action)) EndWelcome();
        }

        void DrawCredits(float bottom)
        {
            var box = Frame(bottom, Mathf.Min(1150, height - 520));
            Head(box, T("d_credits"));
            CloseWard(box);
            Text(new Rect(box.x + 40, box.y + 120, box.width - 80, box.height - 150), T("credits_text").Replace("~", "\n"), new GUIStyle(small) { alignment = TextAnchor.UpperCenter });
        }

        /// <summary>A mesma câmera, antes e depois.</summary>
        void DrawPhoto(float bottom)
        {
            if (Button(new Rect(40, bottom, 300, 130), T("back"))) { BackCity(); return; }
            for (int i = 0; i < 2; i++)
            {
                bool past = i == 0;
                if (!Button(new Rect(365 + i * 345, bottom, 330, 130), T(past ? "before" : "after"), past == pastShown ? action : button) || past == pastShown) continue;
                pastShown = past;
                aimed = 0;
                town.Show(progress, town.Region, past ? town.Region.From - 1 : progress.Won, past ? town.Region.From - 1 : progress.Won, DistrictArea);
            }
        }

        // ---------------------------------------------------------------- a cena de um marco

        Mark sceneHome;

        void TellMark(Mark m, Ward from)
        {
            pages = T("mc" + m.No).Split('~');
            pageAt = 0;
            sceneHome = m;
            OpenWard(Ward.Scene, m, from);
        }

        void EndMarkScene()
        {
            progress.Tell(wardMark);
            PlayerPrefs.Save();
            OpenWard(wardFrom, sceneHome);
        }

        void DrawMarkScene(float bottom)
        {
            var box = WardFrame(bottom, 330);
            Face(new Rect(box.x + 24, box.y + 40, 250, 250), wardMark.Voice);
            Text(new Rect(box.x + 290, box.y + 14, box.width - 320, 50), VoiceName(wardMark.Voice), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Orange);
            Text(new Rect(box.x + 290, box.y + 62, box.width - 320, box.height - 96), pages[pageAt], new GUIStyle(label) { alignment = TextAnchor.MiddleLeft });
            for (int i = 0; i < pages.Length; i++) Icon(Around(new Vector2(box.center.x + (i - (pages.Length - 1) / 2f) * 34, box.yMax - 18), i == pageAt ? 18 : 12), "disco", i == pageAt ? Orange : Soft);
            if (Button(new Rect(90, bottom, 380, 130), T("skip"))) { EndMarkScene(); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("go_on"), action) && ++pageAt >= pages.Length) { pageAt = pages.Length - 1; EndMarkScene(); }
        }

        // ---------------------------------------------------------------- o que a vitória mudou na cidade

        Mark openedMark;
        readonly List<(string icon, string text, bool loud)> cityLines = new List<(string, string, bool)>();

        /// <summary>Depois de uma fase nova: no máximo uma obra inaugurada, uma novidade e o próximo objetivo, tudo no mesmo quadro.</summary>
        void FindNews()
        {
            openedMark = null;
            cityLines.Clear();
            if (!reward.FirstWin) return;
            int n = levelNumber, won = progress.Won;
            if (n == Regions.All[0].To && won >= n) { cityLines.Add(("casa", T("city_first"), true)); cityLines.Add(("brilho", T("city_across", n + 1), true)); }
            if (n <= Regions.All[0].To || won < n) return;
            var region = Regions.Of(n);
            openedMark = Array.Find(region.Marks, m => m.Level == n);
            if (n == region.From) cityLines.Add(("mapa", T("win_region", T("rg" + region.No)), true));
            if (Array.IndexOf(Progress.Badges, n) >= 0) cityLines.Add(("trofeu", T("badge", T("bd" + n)), true));
            if (n == 100 || n == 1000)
            {
                cityLines.Insert(0, ("estrela", T("plaque" + n), true));
                cityLines.Add(("pessoa", T("total_people", progress.Rescued.ToString("N0", Culture)), true));
                cityLines.Add(("onibus", T("total_cars", progress.CarsOut.ToString("N0", Culture)), true));
            }
            if (Regions.NewsAt(n, out var kind, out int index))
                cityLines.Add(kind == Regions.NewsKind.Object ? ("presente", T("news_object", T("xo" + region.No + "_" + index)), true)
                    : kind == Regions.NewsKind.Talk ? ("pessoa", "“" + T("xl" + region.No + "_" + index) + "”", true) : ("disco", T("news_photo", T("rg" + region.No)), true));
            if (openedMark == null)
                foreach (var m in region.Marks)
                {
                    if (m.Level < n) continue;
                    if (Progress.WorkStage(m, n) > Progress.WorkStage(m, n - 1)) cityLines.Add(("casa", T("win_work", T("mk" + m.No), T("work" + Progress.WorkStage(m, n))), true));
                    break;
                }
            if (progress.NextMark is Mark next) cityLines.Add(("alvo", T("win_goal", next.Level - won, T("mk" + next.No)), false));

            // A cena do reencontro e o encerramento tocam uma vez; fechar o jogo no meio não perde nada, porque a vitória já foi salva.
            var show = n == 100 ? Progress.Once.Scene100 : Progress.Once.SceneFinal;
            if ((n == 100 || n == 1000) && !progress.Did(show)) { progress.Do(show); StartCine(openedMark, true); }
        }

        /// <summary>Diminui a letra até o texto caber no lugar.</summary>
        static GUIStyle Fit(GUIStyle style, string text, float width, float height)
        {
            var content = new GUIContent(text);
            while (style.fontSize > 22 && style.CalcHeight(content, width) > height) style.fontSize -= 2;
            return style;
        }

        // ---------------------------------------------------------------- depois da fase 1.000

        int encorePaid;

        /// <summary>O botão Jogar: a próxima fase ou, com a campanha concluída, as opções de quem terminou.</summary>
        void PlayOn()
        {
            if (!progress.EncoreOpen) { Load(progress.Unlocked); return; }
            CloseRefuge();
            OpenMenu();
            screen = Screens.After;
        }

        int encoreDay = -1;
        Progress.Encore encore;

        void DrawAfter()
        {
            Shade(.82f);
            Icon(Around(new Vector2(Width / 2, 150), 190), "trofeu_claro", Metals[0]);
            Text(new Rect(20, 250, Width - 40, 110), T("after_title"), new GUIStyle(title) { fontSize = 80 }, Orange);
            Text(new Rect(80, 358, Width - 160, 100), T("after_text"), small, Soft);
            Totals(new Rect(60, 475, Width - 120, 180));

            if (encoreDay != Today) { encoreDay = Today; encore = Progress.EncoreOf(Today); }
            bool done = progress.EncoreDone(Today);
            var card = new Rect(60, 680, Width - 120, 330);
            GUI.Box(card, GUIContent.none, panel);
            Text(new Rect(card.x + 30, card.y + 18, card.width - 60, 64), T("enc"), label, Orange);
            Text(new Rect(card.x + 30, card.y + 84, card.width - 60, 96), done ? T("enc_done") : T("enc" + (int)encore.Goal, encore.Level, encore.Target), small);
            if (!done)
            {
                if (Button(new Rect(card.x + 150, card.y + 190, 460, 115), T("play"), action)) { Load(encore.Level); return; }
                Icon(new Rect(card.x + 650, card.y + 210, 76, 76), "moeda");
                Text(new Rect(card.x + 735, card.y + 210, 160, 80), "+" + Progress.EncoreCoins, new GUIStyle(number) { alignment = TextAnchor.MiddleLeft }, new Color(1, .85f, .35f));
            }

            float y = 1050;
            int imperfect = progress.NextToPerfect;
            string left = imperfect == 0 ? T("after_all") : T("after_stars", LevelGenerator.LevelCount * 3 - StarsWon());
            if (Button(new Rect(140, y, 800, 125), left) && imperfect > 0) { Load(imperfect); return; }
            if (Button(new Rect(140, y + 145, 800, 125), T("after_levels"))) { page = 0; screen = Screens.Levels; return; }
            if (Button(new Rect(140, y + 290, 800, 125), T("after_city"))) { OpenMap(); return; }
            if (Button(new Rect(140, y + 435, 800, 125), T("after_missions"))) { screen = Screens.Missions; return; }
            if (Button(new Rect(340, height - 180, 400, 120), T("back"))) screen = Screens.Menu;
        }

        int StarsWon()
        {
            int stars = 0;
            for (int n = 1; n <= progress.Won; n++) stars += progress.Stars(n);
            return stars;
        }

        // ---------------------------------------------------------------- filmes da fase 100 e da 1.000

        sealed class Cine { public Mark Mark; public string[] Pages; public bool Won; public float Start; }
        Cine cine;

        /// <summary>won: a cena toca logo depois da vitória e termina no quadro dela. O prêmio já está salvo.</summary>
        void StartCine(Mark m, bool won)
        {
            if (won || town.Region != Regions.Of(m) || !town.Open)
            {
                world.Show(false);
            }
            town.Evening = true;
            town.Show(progress, Regions.Of(m), progress.Won, progress.Won, DistrictArea);
            ward = Ward.None;
            cine = new Cine { Mark = m, Won = won, Start = Time.unscaledTime, Pages = T("mc" + m.No).Split('~') };
            town.Film(m);
        }

        void EndCine()
        {
            var was = cine;
            cine = null;
            town.EndFilm();
            town.Evening = false;
            progress.Tell(was.Mark);
            progress.Look();
            PlayerPrefs.Save();
            if (was.Won) finishedAt = Time.unscaledTime; // as estrelas do quadro começam agora
            else { RebuildDistrict(); OpenWard(Ward.Mark, was.Mark); }
        }

        void DrawCine()
        {
            float t = town.FilmTime, all = town.FilmSeconds, bottom = height - 175;
            if (!town.Filming) { if (Event.current.type == EventType.Repaint) EndCine(); return; }
            Icon(new Rect(-left, -top, Screen.width / scale, top + 150), null, new Color(.02f, .02f, .03f, .92f));
            Icon(new Rect(-left, bottom - 190, Screen.width / scale, 500), null, new Color(.02f, .02f, .03f, .92f));
            Text(new Rect(20, 24, Width - 40, 100), T("mk" + cine.Mark.No), new GUIStyle(title) { fontSize = 78 }, Orange);
            int page = Mathf.Clamp(Mathf.FloorToInt(t / all * cine.Pages.Length), 0, cine.Pages.Length - 1);
            Text(new Rect(60, bottom - 180, Width - 120, 165), cine.Pages[page], label);
            if (Button(new Rect(Width / 2 - 230, bottom, 460, 130), T("skip"))) EndCine();
        }
    }
}
