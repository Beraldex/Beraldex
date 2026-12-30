using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// O jogo: liga as regras (Core) ao estacionamento 3D (Cenario) e desenha o painel, os menus e os
    /// avisos por cima. Basta apertar Play em qualquer cena.
    /// </summary>
    public sealed class PrototypeApp : MonoBehaviour
    {
        const float Width = 1080f;
        enum Screens { Menu, Levels, Playing, Refuge }
        enum Info { None, Coins }

        sealed class KeyFlight { public Vector3 From; public int To; public Color Color; public float Start; }

        static readonly Color Orange = new Color(1f, .55f, .15f), Soft = new Color(.78f, .81f, .85f),
            Danger = new Color(.92f, .18f, .12f);
        /// <summary>Cada par de chave e cadeado tem uma cor que não se confunde com as dos carros.</summary>
        static readonly Color[] PairColors =
            { new Color(1, .92f, .35f), new Color(.35f, .95f, 1), new Color(1, .55f, .85f), new Color(.65f, 1, .5f) };

        Cenario world;
        Screens screen = Screens.Menu;
        Info info;
        GameState game;
        Language language;
        Sfx sfx;
        IRewardedAds ads;
        readonly Progress progress = new Progress(new PrefsStore());
        Core.Reward reward;
        readonly List<KeyFlight> keys = new List<KeyFlight>();
        int page, levelNumber, messageArg;
        string message = "tap_hint", tutorial;
        GameStatus lastStatus;
        bool finished; // a animação do fim da fase já terminou
        float finishedAt, height, scale, left, top;
        Rect lastArea;
        GUIStyle label, small, tiny, title, number, button, action, panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => DontDestroyOnLoad(new GameObject("FugaLotada", typeof(PrototypeApp)));

        void Awake()
        {
            Application.targetFrameRate = 60;
            if (Camera.main == null)
                new GameObject("Camera", typeof(Camera), typeof(AudioListener)).tag = "MainCamera";

            var device = Application.systemLanguage == SystemLanguage.Portuguese ? Language.PtBr
                : Application.systemLanguage == SystemLanguage.Spanish ? Language.Es
                : Language.En;
            language = (Language)Mathf.Clamp(PlayerPrefs.GetInt("language", (int)device), 0, 2);
#if FUGA_ADMOB && !UNITY_EDITOR
            ads = new AdMobAds();
#else
            ads = new FakeAds();
#endif
            sfx = new Sfx(gameObject) { Muted = PlayerPrefs.GetInt("muted", 0) == 1 };
            world = new Cenario { Sound = name => { if (screen == Screens.Playing) sfx.Play(name); } };
            OpenMenu();
        }

        /// <summary>O menu mostra ao fundo o estacionamento da próxima fase.</summary>
        void OpenMenu()
        {
            screen = Screens.Menu;
            info = Info.None;
            tutorial = null;
            keys.Clear();
            game = new GameState(LevelGenerator.Generate(progress.Unlocked));
            world.Reset(game);
        }

        void Update()
        {
            ads.Tick();
            Measure();
            world.Update();
            bool playing = screen == Screens.Playing;
            sfx.Music(!playing ? "m_menu" : world.Danger > .6f && game.Status != GameStatus.Won ? "m_perigo" : "m_jogo");
            sfx.Update(Time.unscaledDeltaTime, playing && game.Level.HordeLimit > 0 ? .3f + world.Danger * .7f : 0);

            // Espera a animação terminar antes de comemorar ou lamentar.
            if (!playing || world.Busy) return;
            var status = game.Status;
            if (status == lastStatus) return;
            lastStatus = status;
            finished = status != GameStatus.Playing;
            finishedAt = Time.unscaledTime;
            if (status == GameStatus.Won)
            {
                sfx.Play("vitoria");
                reward = progress.Win(levelNumber, game.Stars, game.QueueLength);
                PlayerPrefs.Save();
            }
            else if (finished) sfx.Play("fim");
        }

        void LateUpdate() => world.LateUpdate();

        /// <summary>Tela virtual em retrato dentro da área segura (fora do entalhe do aparelho).</summary>
        void Measure()
        {
            var safe = Screen.safeArea;
            scale = Mathf.Min(safe.width / Width, safe.height / 1920f);
            height = safe.height / scale;
            left = (safe.x + (safe.width - Width * scale) / 2f) / scale;
            top = (Screen.height - safe.yMax) / scale;

            float above = game.Level.HordeLimit > 0 ? 235 : 150, below = 300;
            var area = new Rect(left * scale, safe.yMin + below * scale, Width * scale, (height - above - below) * scale);
            if (area == lastArea) return;
            lastArea = area;
            world.Fit(area);
        }

        /// <summary>Número do dia no calendário do aparelho.</summary>
        static int Today => (int)(DateTime.Today - new DateTime(2020, 1, 1)).TotalDays;

        void Load(int level)
        {
            levelNumber = Mathf.Clamp(level, 1, LevelGenerator.LevelCount);
            game = new GameState(LevelGenerator.Generate(levelNumber));
            lastStatus = game.Status;
            finished = false;
            screen = Screens.Playing;
            info = Info.None;
            message = "tap_hint";
            keys.Clear();
            Measure();
            world.Reset(game);
            progress.StartLevel();
            PlayerPrefs.Save();
            tutorial = TutorialFor(levelNumber);
        }

        static string TutorialFor(int level)
        {
            switch (level)
            {
                case 1: return "tut_1";
                case 2: return "tut_2";
                case 3: return "tut_van";
                case 4: return "tut_horde";
                case LevelGenerator.HiddenFrom: return "tut_hidden";
                case LevelGenerator.LockFrom: return "tut_lock";
                case LevelGenerator.ZombieFrom: return "tut_zombie";
                case LevelGenerator.MysteryFrom: return "tut_mystery";
                case LevelGenerator.NarrowFrom: return "tut_narrow";
                case LevelGenerator.BigFrom: return "tut_big";
                case LevelGenerator.NightFrom: return "tut_night";
                default: return null;
            }
        }

        string T(string key, params object[] args) => Texts.Get(language, key, args);

        // ---------------------------------------------------------------- desenho

        void OnGUI()
        {
            if (label == null) CreateStyles();
            if (scale <= 0) return;

            // Botão voltar do Android (ou Esc).
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                if (ads.Overlay) ads.Cancel();
                else if (info != Info.None) info = Info.None;
                else if (screen != Screens.Menu) OpenMenu();
                Event.current.Use();
            }

            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * Matrix4x4.Translate(new Vector3(left, top, 0));

            if (ads.Overlay) { DrawAd(); return; }
            GUI.enabled = info == Info.None;
            if (screen == Screens.Menu) DrawMenu();
            else if (screen == Screens.Levels) DrawLevels();
            else if (screen == Screens.Refuge) DrawRefuge();
            else DrawGame();
            GUI.enabled = true;
            if (info == Info.Coins) DrawCoinsInfo();
        }

        void CreateStyles()
        {
            var body = Resources.Load<Font>("Fonte/BarlowCondensed-SemiBold");
            var head = Resources.Load<Font>("Fonte/BebasNeue-Regular");
            label = new GUIStyle { font = body, fontSize = 46, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.normal.textColor = Color.white;
            small = new GUIStyle(label) { fontSize = 38 };
            tiny = new GUIStyle(label) { fontSize = 32 };
            title = new GUIStyle(label) { font = head, fontSize = 92 };
            number = new GUIStyle(label) { font = head, fontSize = 60 };
            button = Slice("botao", 44);
            action = Slice("acao", 60);
            action.font = head;
            panel = Slice("painel", 40);
        }

        GUIStyle Slice(string image, int size)
        {
            var s = new GUIStyle(label) { fontSize = size, border = new RectOffset(24, 24, 24, 24), padding = new RectOffset(14, 14, 6, 6) };
            s.normal.background = s.hover.background = Modelos.Ui(image);
            s.active.background = Modelos.Ui(image + "_on") ?? s.normal.background;
            s.hover.textColor = s.active.textColor = Color.white;
            return s;
        }

        static void Icon(Rect r, string image, Color? tint = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = (tint ?? Color.white) * old;
            GUI.DrawTexture(r, image == null ? Texture2D.whiteTexture : Modelos.Ui(image), ScaleMode.StretchToFill);
            GUI.color = old;
        }

        static void Text(Rect r, string text, GUIStyle style, Color? color = null)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, .75f * old.a);
            GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), text, style);
            GUI.color = (color ?? Color.white) * old;
            GUI.Label(r, text, style);
            GUI.color = old;
        }

        bool Button(Rect r, string text, GUIStyle style = null)
        {
            if (!GUI.Button(r, text, style ?? button)) return false;
            sfx.Play("clique");
            return true;
        }

        void Shade(float alpha) => Icon(new Rect(-left - 10, -top - 10, Screen.width / scale + 20, Screen.height / scale + 20), null, new Color(.02f, .03f, .04f, alpha));

        void DrawMenu()
        {
            Shade(.5f);
            Text(new Rect(0, 210, Width, 230), T("title"), new GUIStyle(title) { fontSize = 200 }, new Color(1, .93f, .85f));
            Icon(new Rect(Width / 2 - 170, 432, 340, 6), null, Orange);

            DrawCoins(new Rect(40, 40, 270, 84));
            if (progress.Streak > 1) Text(new Rect(600, 40, 440, 84), T("streak", progress.Streak), small, Soft);
            if (progress.DailyAvailable(Today)
                && GUI.Button(new Rect(220, 660, 640, 110), T("daily", progress.DailyPrize(Today)), button))
            {
                progress.ClaimDaily(Today);
                PlayerPrefs.Save();
                sfx.Play("moeda");
            }

            float y = 820;
            if (Button(new Rect(220, y, 640, 190), T("play"), new GUIStyle(action) { fontSize = 110 })) { Load(progress.Unlocked); return; }
            Text(new Rect(220, y + 196, 640, 60), T("level", progress.Unlocked), small, Soft);
            if (Button(new Rect(220, y + 280, 310, 130), T("levels")))
            {
                page = (progress.Unlocked - 1) / PerPage;
                screen = Screens.Levels;
                return;
            }
            if (Button(new Rect(550, y + 280, 310, 130), T("refuge"))) { screen = Screens.Refuge; return; }
            if (Button(new Rect(220, y + 430, 640, 110), T(sfx.Muted ? "sound_off" : "sound_on")))
            {
                sfx.Muted = !sfx.Muted;
                PlayerPrefs.SetInt("muted", sfx.Muted ? 1 : 0);
            }

            string[] names = { "English", "Português", "Español" };
            for (int i = 0; i < names.Length; i++)
            {
                var r = new Rect(110 + i * 290, height - 190, 280, 90);
                if (i == (int)language) Icon(new Rect(r.x + 70, r.yMax - 12, r.width - 140, 5), null, Orange);
                Text(r, names[i], small, i == (int)language ? Color.white : Soft);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    language = (Language)i;
                    PlayerPrefs.SetInt("language", i);
                    sfx.Play("clique");
                }
            }

            if (ads.PrivacyOptionsRequired && Button(new Rect(290, y + 570, 500, 90), T("privacy")))
                ads.ShowPrivacyOptions();
        }

        const int PerPage = 25;

        void DrawCoins(Rect r)
        {
            if (Button(r, "")) info = Info.Coins;
            Icon(new Rect(r.x + 10, r.y + 10, r.height - 20, r.height - 20), "moeda");
            Text(new Rect(r.x + r.height - 8, r.y + 3, r.width - r.height, r.height), progress.Coins.ToString(), number);
        }

        void DrawCoinsInfo()
        {
            Shade(.6f);
            var box = new Rect(80, height / 2 - 390, Width - 160, 780);
            GUI.Box(box, GUIContent.none, panel);
            Icon(new Rect(Width / 2 - 65, box.y + 40, 130, 130), "moeda");
            Text(new Rect(box.x, box.y + 175, box.width, 100), T("coins"), title);
            Text(new Rect(box.x + 60, box.y + 275, box.width - 120, 340),
                T("coins_info", Progress.UndoPrice, Progress.ExtraSlotPrice, Progress.CallPrice), label);
            if (Button(new Rect(Width / 2 - 210, box.yMax - 150, 420, 110), T("ok"), action)) info = Info.None;
        }

        void DrawLevels()
        {
            Shade(.72f);
            Text(new Rect(0, 60, Width, 120), T("levels"), title);
            for (int i = 0; i < PerPage; i++)
            {
                int n = page * PerPage + i + 1;
                if (n > LevelGenerator.LevelCount) break;
                var rect = new Rect(50 + i % 5 * 200, 220 + i / 5 * 220, 180, 195);
                int stars = progress.Stars(n);
                bool open = n <= progress.Unlocked;
                bool old = GUI.enabled;
                GUI.enabled = open && old;
                if (Button(rect, "", n == progress.Unlocked ? action : button)) { Load(n); return; }
                GUI.enabled = old;
                if (LevelGenerator.IsHard(n)) Icon(new Rect(rect.x + 124, rect.y + 8, 48, 48), "caveira", Danger);
                if (open)
                {
                    Text(new Rect(rect.x, rect.y + 55, rect.width, 80), n.ToString(), title);
                    for (int s = 0; s < 3; s++)
                        Icon(new Rect(rect.x + 24 + s * 45, rect.y + 138, 44, 44), s < stars ? "estrela" : "estrela_vazia");
                }
                else
                {
                    Text(new Rect(rect.x, rect.y + 55, rect.width, 80), n.ToString(), number, new Color(1, 1, 1, .35f));
                    Icon(new Rect(rect.x + 65, rect.y + 130, 50, 50), "cadeado", new Color(1, 1, 1, .35f));
                }
            }

            int pages = (LevelGenerator.LevelCount + PerPage - 1) / PerPage;
            if (page > 0 && Button(new Rect(50, 1350, 200, 120), "<", action)) page--;
            if (page < pages - 1 && Button(new Rect(830, 1350, 200, 120), ">", action)) page++;
            Text(new Rect(300, 1350, 480, 120), (page + 1) + " / " + pages, label);
            if (Button(new Rect(340, height - 180, 400, 120), T("back"))) screen = Screens.Menu;
        }

        void DrawRefuge()
        {
            Shade(.86f);
            Text(new Rect(0, 40, Width, 120), T("refuge"), title);
            Text(new Rect(70, 155, Width - 140, 150), T("refuge_info", Progress.BuildingBonus), small, Soft);
            int built = progress.BuiltCount;
            Text(new Rect(0, 310, Width, 60), T("rescued", progress.Rescued), label);
            if (built < Progress.Buildings.Length)
            {
                int from = built == 0 ? 0 : Progress.Buildings[built - 1], to = Progress.Buildings[built];
                Bar(new Rect(120, 378, Width - 240, 24), (progress.Rescued - from) / (float)(to - from), Orange);
                Text(new Rect(40, 408, Width - 80, 55), T("build_left", to - progress.Rescued, T("b" + built)), small, Orange);
            }
            else Text(new Rect(40, 390, Width - 80, 60), T("refuge_done"), small, Orange);

            for (int i = 0; i < Progress.Buildings.Length; i++)
            {
                var spot = new Rect(45 + i % 3 * 335, 480 + i / 3 * 305, 320, 292);
                GUI.Box(spot, GUIContent.none, panel);
                var picture = new Rect(spot.x + 48, spot.y + 8, 224, 224);
                bool done = i < built;
                var old = GUI.color;
                GUI.color = done ? Color.white : new Color(.12f, .14f, .17f, .9f);
                GUI.DrawTexture(picture, Modelos.Texture("Refugio/r" + i), ScaleMode.ScaleToFit);
                GUI.color = old;
                if (!done)
                {
                    Icon(new Rect(spot.x + 120, spot.y + 60, 80, 80), "cadeado", new Color(1, 1, 1, .6f));
                    Text(new Rect(spot.x, spot.y + 145, spot.width, 50), Progress.Buildings[i].ToString(), small, Soft);
                }
                Text(new Rect(spot.x, spot.y + 230, spot.width, 55), T("b" + i), small, done ? Color.white : Soft);
            }
            if (Button(new Rect(340, height - 165, 400, 115), T("back"))) screen = Screens.Menu;
        }

        void DrawAd()
        {
            Shade(1);
            Text(new Rect(0, height * 0.35f, Width, 100), T("ad"), label);
            Text(new Rect(0, height * 0.45f, Width, 140), Mathf.CeilToInt(ads.Remaining).ToString(), title);
            if (Button(new Rect(340, height * 0.65f, 400, 120), T("ad_close"))) ads.Cancel();
        }

        static void Bar(Rect r, float value, Color color)
        {
            Icon(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), null, new Color(0, 0, 0, .7f));
            Icon(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), null, color);
        }

        // ---------------------------------------------------------------- a partida

        void DrawGame()
        {
            var level = game.Level;
            DrawMarks();

            // Faixa escura atrás do painel do alto.
            Icon(new Rect(-left, -top, Screen.width / scale, top + (level.HordeLimit > 0 ? 235 : 150)), null, new Color(.04f, .05f, .06f, .82f));
            if (Button(new Rect(30, 30, 170, 90), T("menu"))) { OpenMenu(); return; }
            Text(new Rect(215, 22, 330, 75), T("level", levelNumber), title.fontSize > 70 ? new GUIStyle(title) { fontSize = 74 } : title);
            Text(new Rect(215, 92, 330, 40), level.Hard ? T("hard") : T("queue", game.QueueLength - game.Boarded), tiny, level.Hard ? Danger : Soft);
            if (level.Hard) Text(new Rect(545, 92, 210, 40), T("queue", game.QueueLength - game.Boarded), tiny, Soft);
            DrawCoins(new Rect(780, 33, 270, 84));
            if (level.HordeLimit > 0) DrawDanger(new Rect(120, 172, Width - 240, 30));

            if (!finished)
            {
                Icon(new Rect(-left, height - 290, Screen.width / scale, 320 + top), null, new Color(.04f, .05f, .06f, .82f));
                Text(new Rect(30, height - 285, Width - 60, 90), T(message, messageArg), small,
                    message == "blocked" || message == "waited" ? new Color(1, .6f, .35f) : Color.white);
                DrawButtons(height - 185);
            }
            if (tutorial != null) DrawTutorial();
            else if (finished && game.Status == GameStatus.Won) DrawVictory();
            else if (finished) DrawGameOver();

            // O que sobrou do toque é para o estacionamento.
            var e = Event.current;
            if (GUI.enabled && tutorial == null && !finished && e.type == EventType.MouseDown && e.button == 0
                && e.mousePosition.y > 150 && e.mousePosition.y < height - 290)
            {
                var p = new Vector2((e.mousePosition.x + left) * scale, Screen.height - (e.mousePosition.y + top) * scale);
                int car = world.Pick(p);
                if (car >= 0) Tap(level.Cars[car]);
                e.Use();
            }
        }

        void DrawDanger(Rect r)
        {
            float danger = world.Danger;
            var color = Color.Lerp(new Color(.95f, .75f, .2f), Danger, danger * 1.3f);
            Bar(r, danger, color);
            // Um traço por barulho que ainda cabe.
            for (int i = 1; i < game.Level.HordeLimit; i++)
                Icon(new Rect(r.x + r.width * i / game.Level.HordeLimit - 2, r.y, 4, r.height), null, new Color(1, 1, 1, .3f));
            float beat = danger > .6f ? 1 + .12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6)) : 1;
            Icon(new Rect(r.x - 45 - 32 * beat, r.center.y - 32 * beat, 64 * beat, 64 * beat), "caveira", color);
            Text(new Rect(r.x, r.y - 2, r.width, r.height), T("horde"), new GUIStyle(tiny) { fontSize = 26 });
        }

        Vector2 Point(Vector3 at)
        {
            var s = world.Screen2(at);
            return new Vector2(s.x / scale - left, (Screen.height - s.y) / scale - top);
        }

        static Rect Around(Vector2 c, float size) => new Rect(c.x - size / 2, c.y - size / 2, size, size);

        /// <summary>Cadeados, chaves, a linha que liga os dois e quantos carros faltam para o zumbi soltar.</summary>
        void DrawMarks()
        {
            if (Event.current.type != EventType.Repaint) return;
            var cars = game.Level.Cars;
            float time = Time.unscaledTime;
            foreach (var car in cars)
            {
                if (!game.IsLocked(car.Id)) continue;
                var color = PairColor(car.KeyCarId);
                Vector2 a = Point(world.CarTop(car.KeyCarId)), b = Point(world.CarTop(car.Id));
                float length = Vector2.Distance(a, b);
                for (float d = 50 + time * 40 % 34; d < length - 55; d += 34)
                {
                    var dot = Vector2.Lerp(a, b, d / length);
                    Icon(Around(dot, 19), "disco", new Color(0, 0, 0, .7f));
                    Icon(Around(dot, 13), "disco", color);
                }
            }
            foreach (var car in cars)
            {
                if (game.HasLeft(car.Id)) continue;
                var at = Point(world.CarTop(car.Id));
                if (game.IsLocked(car.Id))
                {
                    Icon(Around(at, 96), "disco", new Color(.03f, .03f, .04f, .85f));
                    Icon(Around(at, 82), "cadeado", PairColor(car.KeyCarId));
                }
                if (HoldsKey(car.Id))
                {
                    Icon(Around(at, 92 + 5 * Mathf.Sin(time * 4)), "disco", new Color(.03f, .03f, .04f, .85f));
                    Icon(Around(at, 78), "chave", PairColor(car.Id));
                }
                if (game.HasZombie(car.Id))
                {
                    var pill = new Rect(at.x - 85, at.y + 8, 170, 54);
                    Icon(pill, "cheio", new Color(.55f, .06f, .04f, .95f));
                    Text(pill, T("zombie_left", car.ZombieUntil - game.CarsLeft), tiny);
                }
            }
            for (int i = keys.Count - 1; i >= 0; i--)
            {
                var k = keys[i];
                float t = (time - k.Start) / .7f;
                if (t > 1.6f) { keys.RemoveAt(i); continue; }
                Vector2 from = Point(k.From), to = Point(world.CarTop(k.To));
                float fade = t > 1 ? 1 - (t - 1) / .6f : 1;
                Icon(Around(to, 98 * (2 - fade)), "cadeado", new Color(k.Color.r, k.Color.g, k.Color.b, fade));
                if (t >= 1) continue;
                float e = t * t * (3 - 2 * t);
                var at = Vector2.Lerp(from, to, e) + Vector2.down * Mathf.Sin(e * Mathf.PI) * 120;
                Icon(Around(at, 120), "chave", k.Color);
            }
        }

        bool HoldsKey(int carId)
        {
            foreach (var other in game.Level.Cars)
                if (other.KeyCarId == carId && !game.HasLeft(other.Id)) return true;
            return false;
        }

        Color PairColor(int keyCarId)
        {
            int index = 0;
            var seen = new HashSet<int>();
            foreach (var car in game.Level.Cars)
                if (car.KeyCarId >= 0 && car.KeyCarId < keyCarId && seen.Add(car.KeyCarId)) index++;
            return PairColors[index % PairColors.Length];
        }

        void Tap(Car car)
        {
            bool holdsKey = HoldsKey(car.Id);
            var from = world.CarTop(car.Id);
            int noise = game.Horde;
            var result = game.Tap(car.Id);
            if (result == TapResult.Ignored) return;
            if (result == TapResult.Moved || result == TapResult.Blocked) progress.MarkPlayed();

            bool horde = game.Level.HordeLimit > 0;
            message = result == TapResult.Blocked ? horde ? "blocked" : "blocked_safe"
                : result == TapResult.NoSlot ? "no_slot"
                : result == TapResult.Locked ? "locked"
                : result == TapResult.Zombie ? "zombie"
                : horde && game.Horde > noise ? "waited"
                : "tap_hint";
            messageArg = car.ZombieUntil - game.CarsLeft;
            if (result != TapResult.Moved)
            {
                world.Honk(car.Id, result == TapResult.Blocked && horde);
                sfx.Play(result == TapResult.Blocked ? "buzina" : result == TapResult.Zombie ? "zumbi" : "clique");
                return;
            }
            if (holdsKey)
            {
                foreach (var other in game.Level.Cars)
                    if (other.KeyCarId == car.Id && !game.HasLeft(other.Id))
                        keys.Add(new KeyFlight { From = from, To = other.Id, Color = PairColor(car.Id), Start = Time.unscaledTime });
                message = "unlocked";
            }
            world.Animate(car.Id);
            sfx.Play("motor");
        }

        void DrawButtons(float y)
        {
            Help(new Rect(30, y, 250, 150), "undo", Progress.UndoPrice, game.CanUndo, Undo);
            Help(new Rect(287, y, 250, 150), "extra", Progress.ExtraSlotPrice, !game.ExtraSlotUsed, ExtraSlot);
            Help(new Rect(544, y, 250, 150), "call", Progress.CallPrice, !game.CallUsed && game.Slots.Count > 0, Call);
            if (Button(new Rect(801, y, 249, 150), T("restart"))) Load(levelNumber);
        }

        bool Undo()
        {
            if (!game.Undo()) return false;
            keys.Clear();
            world.Reset(game);
            return true;
        }

        bool ExtraSlot()
        {
            if (!game.AddExtraSlot()) return false;
            world.Reset(game);
            return true;
        }

        bool Call()
        {
            if (!game.CallSurvivors()) return false;
            world.Animate(-1);
            return true;
        }

        /// <summary>Paga com moedas; sem moedas suficientes, oferece um anúncio.</summary>
        void Help(Rect rect, string key, int price, bool available, Func<bool> use)
        {
            bool canPay = progress.Coins >= price, old = GUI.enabled;
            available &= finished || game.Status == GameStatus.Playing;
            GUI.enabled = old && available && tutorial == null;
            bool pressed = GUI.Button(rect, "", button);
            var fade = GUI.color;
            if (!available) GUI.color = new Color(1, 1, 1, .35f);
            Text(new Rect(rect.x, rect.y + 12, rect.width, 62), T(key), label);
            float x = rect.center.x - 62;
            Icon(new Rect(x, rect.y + 84, 46, 46), canPay ? "moeda" : "play", canPay ? Color.white : Orange);
            Text(new Rect(x + 50, rect.y + 80, 110, 56), canPay ? price.ToString() : T("watch"), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft });
            GUI.color = fade;
            GUI.enabled = old;
            if (!pressed) return;

            sfx.Play("clique");
            void Done() { message = "tap_hint"; finished = false; lastStatus = GameStatus.Playing; }
            if (canPay)
            {
                if (use()) { progress.Spend(price); sfx.Play("moeda"); Done(); PlayerPrefs.Save(); }
            }
            else if (!ads.Show(() => { if (use()) Done(); })) message = "no_ad";
        }

        float Appear(float delay) => Mathf.Clamp01((Time.unscaledTime - finishedAt - delay) / .25f);

        void DrawGameOver()
        {
            bool jam = game.Status == GameStatus.LostJam;
            Shade(.55f * Appear(0));
            var box = new Rect(60, height - 860, Width - 120, 800);
            GUI.Box(box, GUIContent.none, panel);
            Icon(Around(new Vector2(Width / 2, box.y + 5), 170), "disco", new Color(.06f, .07f, .08f));
            Icon(Around(new Vector2(Width / 2, box.y), 130), "caveira", Danger);
            Text(new Rect(box.x, box.y + 85, box.width, 120), T(jam ? "lost_jam" : "lost_horde"), new GUIStyle(title) { fontSize = 104 }, Danger);
            Text(new Rect(box.x + 60, box.y + 205, box.width - 120, 210), T(jam ? "over_jam" : "over_horde"), label, Soft);

            float y = box.y + 430;
            if (jam)
            {
                Help(new Rect(box.x + 45, y, 280, 150), "undo", Progress.UndoPrice, game.CanUndo, Undo);
                Help(new Rect(box.x + 340, y, 280, 150), "extra", Progress.ExtraSlotPrice, !game.ExtraSlotUsed, ExtraSlot);
                Help(new Rect(box.x + 635, y, 280, 150), "call", Progress.CallPrice, !game.CallUsed && game.Slots.Count > 0, Call);
            }
            else Help(new Rect(Width / 2 - 170, y, 340, 150), "undo", Progress.UndoPrice, game.CanUndo, Undo);
            if (!finished) return;
            if (Button(new Rect(box.x + 45, box.yMax - 180, 300, 140), T("menu"))) { OpenMenu(); return; }
            if (Button(new Rect(box.x + 365, box.yMax - 180, 550, 140), T("retry"), action)) Load(levelNumber);
        }

        void DrawVictory()
        {
            Shade(.45f * Appear(0));
            bool building = reward.Building >= 0;
            var box = new Rect(70, height / 2 - (building ? 560 : 400), Width - 140, building ? 1120 : 800);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x, box.y + 35, box.width, 110), T("won"), title);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < game.Stars;
                float pop = on ? Appear(.25f + i * .25f) : 1;
                var at = new Vector2(Width / 2 + (i - 1) * 190, box.y + 250 - (i == 1 ? 18 : 0));
                Icon(Around(at, 170), "estrela_vazia");
                if (on && pop > 0) Icon(Around(at, 170 * (1.5f - .5f * pop)), "estrela", new Color(1, 1, 1, pop));
            }

            float y = box.y + 360;
            if (reward.Survivors > 0) Text(new Rect(box.x, y, box.width, 60), T("saved", reward.Survivors), label);
            y += 65;
            if (reward.Coins > 0)
            {
                Icon(new Rect(Width / 2 - 100, y + 4, 76, 76), "moeda");
                Text(new Rect(Width / 2 - 10, y + 6, 180, 80), "+" + reward.Coins, new GUIStyle(title) { alignment = TextAnchor.MiddleLeft, fontSize = 80 });
            }
            y += 90;
            if (reward.StreakBonus > 0) Text(new Rect(box.x, y, box.width, 50), T("streak_bonus", reward.StreakBonus), small, Soft);
            y += 55;
            if (building)
            {
                GUI.DrawTexture(new Rect(Width / 2 - 130, y, 260, 260), Modelos.Texture("Refugio/r" + reward.Building), ScaleMode.ScaleToFit);
                Text(new Rect(box.x + 30, y + 255, box.width - 60, 60), T("built", T("b" + reward.Building)), small, Orange);
            }
            else if (progress.BuiltCount < Progress.Buildings.Length)
                Text(new Rect(box.x + 30, y, box.width - 60, 50),
                    T("build_left", Progress.Buildings[progress.BuiltCount] - progress.Rescued, T("b" + progress.BuiltCount)), tiny, Soft);

            bool last = levelNumber == LevelGenerator.LevelCount;
            if (Button(new Rect(box.x + 45, box.yMax - 170, 330, 130), T("replay"))) { Load(levelNumber); return; }
            if (Button(new Rect(box.x + 395, box.yMax - 170, 500, 130), T(last ? "levels" : "next"), action))
            {
                if (last) { OpenMenu(); screen = Screens.Levels; }
                else Load(levelNumber + 1);
            }
        }

        void DrawTutorial()
        {
            Shade(.35f);
            var box = new Rect(70, height / 2 - 300, Width - 140, 600);
            GUI.Box(box, GUIContent.none, panel);
            string[] icons = tutorial == "tut_lock" ? new[] { "chave", "play", "cadeado" }
                : tutorial == "tut_horde" || tutorial == "tut_zombie" ? new[] { "caveira" }
                : tutorial == "tut_hidden" || tutorial == "tut_mystery" || tutorial == "tut_night" ? new[] { "s6" }
                : tutorial == "tut_van" ? new[] { "banco", "banco_ocupado", "banco_ocupado" }
                : new[] { "seta" };
            for (int i = 0; i < icons.Length; i++)
            {
                var r = Around(new Vector2(Width / 2 + (i - (icons.Length - 1) / 2f) * 125, box.y + 90), 110);
                var color = icons[i] == "caveira" ? Danger : tutorial == "tut_lock" && i != 1 ? PairColors[0] : Color.white;
                Icon(r, icons[i], color);
            }
            Text(new Rect(box.x + 50, box.y + 160, box.width - 100, 290), T(tutorial), label);
            if (Button(new Rect(Width / 2 - 210, box.yMax - 140, 420, 110), T("ok"), action)) tutorial = null;
        }
    }
}
