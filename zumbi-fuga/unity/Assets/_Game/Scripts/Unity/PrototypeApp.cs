using System;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Telas provisórias desenhadas por código (IMGUI): basta apertar Play em qualquer cena.
    /// Serão trocadas por sprites e interface de verdade.
    /// </summary>
    public sealed class PrototypeApp : MonoBehaviour
    {
        const float Width = 1080f;
        const float ShakeTime = 0.3f, BoardTop = 690;
        static readonly string[] Arrows = { "↑", "→", "↓", "←" };
        readonly Stage stage = new Stage();

        enum Screens { Menu, Levels, Playing }

        Screens screen = Screens.Menu;
        GameState game;
        Language language;
        Sfx sfx;
        IRewardedAds ads;
        int levelNumber;
        string message = "tap_hint";
        int messageArg;
        string tutorial;
        GameStatus lastStatus;
        int shakingCar = -1;
        float animStart, height;
        GUIStyle label, small, title, button;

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
            Sprites.Init();
#if FUGA_ADMOB && !UNITY_EDITOR
            ads = new AdMobAds();
#else
            ads = new FakeAds();
#endif
            sfx = new Sfx(gameObject) { Muted = PlayerPrefs.GetInt("muted", 0) == 1 };
        }

        void Update()
        {
            ads.Tick();
            // Espera a animação terminar antes de comemorar ou lamentar.
            if (screen != Screens.Playing || stage.Busy) return;

            var status = game.Status;
            if (status == lastStatus) return;
            lastStatus = status;
            if (status == GameStatus.Won)
            {
                sfx.Play(sfx.Win);
                SetMax("stars" + levelNumber, game.Stars);
                SetMax("unlocked", Mathf.Min(levelNumber + 1, LevelGenerator.LevelCount));
                PlayerPrefs.Save();
            }
            else if (status != GameStatus.Playing) sfx.Play(sfx.Lose);
        }

        static void SetMax(string key, int value) =>
            PlayerPrefs.SetInt(key, Mathf.Max(value, PlayerPrefs.GetInt(key, 0)));

        static int Unlocked => Mathf.Max(1, PlayerPrefs.GetInt("unlocked", 1));

        void Load(int number)
        {
            levelNumber = Mathf.Clamp(number, 1, LevelGenerator.LevelCount);
            game = new GameState(LevelGenerator.Generate(levelNumber));
            lastStatus = game.Status;
            screen = Screens.Playing;
            message = "tap_hint";
            shakingCar = -1;
            stage.Reset(game);
            tutorial = levelNumber == 1 ? "tut_1"
                : levelNumber == 2 ? "tut_2"
                : levelNumber == 4 ? "tut_horde"
                : levelNumber == LevelGenerator.HiddenFrom ? "tut_hidden"
                : levelNumber == LevelGenerator.LockFrom ? "tut_lock"
                : levelNumber == LevelGenerator.ZombieFrom ? "tut_zombie"
                : null;
        }

        string T(string key, params object[] args) => Texts.Get(language, key, args);

        void OnGUI()
        {
            if (label == null) CreateStyles();

            // Botão voltar do Android (ou Esc).
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                if (ads.Overlay) ads.Cancel();
                else screen = Screens.Menu;
                Event.current.Use();
            }

            GUI.matrix = Matrix4x4.identity;
            Art.Panel(new Rect(-30, -30, Screen.width + 60, Screen.height + 60), new Color(0.10f, 0.12f, 0.16f));

            // Tela virtual em retrato dentro da área segura (fora do entalhe do aparelho).
            var safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / 1920f);
            height = safe.height / scale;
            float left = (safe.x + (safe.width - Width * scale) / 2f) / scale;
            float top = (Screen.height - safe.yMax) / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * Matrix4x4.Translate(new Vector3(left, top, 0));

            if (ads.Overlay) { DrawAd(); return; }
            if (screen == Screens.Menu) DrawMenu();
            else if (screen == Screens.Levels) DrawLevels();
            else DrawGame();
        }

        void CreateStyles()
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 42, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.normal.textColor = Color.white;
            small = new GUIStyle(label) { fontSize = 32, fontStyle = FontStyle.Bold };
            title = new GUIStyle(label) { fontSize = 100, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = 36, wordWrap = true };
        }

        void DrawMenu()
        {
            GUI.Label(new Rect(0, 260, Width, 160), T("title"), title);
            int[] seats = { 4, 6, 10, 4 };
            for (int i = 0; i < 4; i++)
                Sprites.Vehicle(new Rect(150 + i * 210, 480, 120, 240), seats[i], Art.Colors[i], 0);
            for (int i = 0; i < 6; i++)
                Sprites.Zombie(new Rect(120 + i * 140, 90 + (i % 2) * 30, 140, 140), i, Time.unscaledTime);

            if (GUI.Button(new Rect(240, 850, 600, 160), T("play"), button)) Load(Unlocked);
            if (GUI.Button(new Rect(240, 1040, 600, 130), T("levels"), button)) screen = Screens.Levels;
            if (GUI.Button(new Rect(240, 1200, 600, 130), T(sfx.Muted ? "sound_off" : "sound_on"), button))
            {
                sfx.Muted = !sfx.Muted;
                PlayerPrefs.SetInt("muted", sfx.Muted ? 1 : 0);
            }

            string[] names = { "English", "Português", "Español" };
            for (int i = 0; i < names.Length; i++)
            {
                GUI.enabled = i != (int)language;
                if (GUI.Button(new Rect(90 + i * 305, 1380, 290, 100), names[i], button))
                {
                    language = (Language)i;
                    PlayerPrefs.SetInt("language", i);
                }
            }
            GUI.enabled = true;

            if (ads.PrivacyOptionsRequired && GUI.Button(new Rect(290, 1520, 500, 90), T("privacy"), button))
                ads.ShowPrivacyOptions();
        }

        void DrawLevels()
        {
            GUI.Label(new Rect(0, 60, Width, 80), T("levels"), label);
            for (int n = 1; n <= LevelGenerator.LevelCount; n++)
            {
                var rect = new Rect(50 + (n - 1) % 5 * 200, 180 + (n - 1) / 5 * 185, 180, 165);
                int stars = PlayerPrefs.GetInt("stars" + n, 0);
                GUI.enabled = n <= Unlocked;
                if (GUI.Button(rect, $"{n}\n{new string('★', stars)}{new string('☆', 3 - stars)}", button)) Load(n);
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(340, height - 180, 400, 120), T("back"), button)) screen = Screens.Menu;
        }

        void DrawAd()
        {
            GUI.Label(new Rect(0, height * 0.35f, Width, 100), T("ad"), label);
            GUI.Label(new Rect(0, height * 0.45f, Width, 140), Mathf.CeilToInt(ads.Remaining).ToString(), title);
            if (GUI.Button(new Rect(340, height * 0.65f, 400, 120), T("ad_close"), button)) ads.Cancel();
        }

        void DrawGame()
        {
            var level = game.Level;
            if (GUI.Button(new Rect(30, 50, 180, 90), T("menu"), button)) screen = Screens.Menu;
            GUI.Label(new Rect(390, 60, 300, 70), T("level", levelNumber), label);
            stage.DrawHorde(new Rect(30, 155, Width - 60, 135), small,
                level.HordeLimit == 0 ? T("no_horde") : T("horde", game.Horde, level.HordeLimit));
            GUI.Label(new Rect(700, 60, 350, 70), T("queue", game.QueueLength - game.Boarded), small);
            stage.DrawQueue(small);

            GUI.Label(new Rect(30, 605, Width - 60, 80), StatusText(), small);
            DrawBoard(new Rect(30, BoardTop, Width - 60, height - BoardTop - 220));
            // Depois do estacionamento, para os carros em movimento passarem por cima.
            stage.DrawSpots(Width, small, () => sfx.Play(sfx.Board));
            DrawButtons(height - 180);
            if (tutorial != null) DrawTutorial();
        }

        string StatusText()
        {
            switch (game.Status)
            {
                case GameStatus.Won: return T("won") + "  " + new string('★', game.Stars);
                case GameStatus.LostJam: return T("lost_jam");
                case GameStatus.LostHorde: return T("lost_horde");
                default: return T(message, messageArg);
            }
        }

        void DrawBoard(Rect area)
        {
            var level = game.Level;
            float cell = Mathf.Min(area.width / level.Width, area.height / level.Height);
            float x0 = area.x + (area.width - cell * level.Width) / 2f;
            Art.Panel(new Rect(x0 - 8, area.y - 8, cell * level.Width + 16, cell * level.Height + 16),
                new Color(0.22f, 0.24f, 0.28f));

            float elapsed = Time.unscaledTime - animStart;
            foreach (var c in level.Cars)
            {
                if (game.HasLeft(c.Id)) continue;

                var rect = CarRect(c, x0, area.y, cell);
                if (c.Id == shakingCar && elapsed < ShakeTime)
                    rect.x += Mathf.Sin(elapsed * 70) * 8;

                Sprites.Vehicle(rect, c.Capacity, Art.Colors[c.Color], (int)c.Facing * 90);
                var tag = new Rect(rect.x + rect.width / 2 - 45, rect.y + rect.height / 2 - 30, 90, 60);
                Art.Panel(tag, new Color(0, 0, 0, 0.55f));
                GUI.Label(tag, Arrows[(int)c.Facing] + Art.Symbols[c.Color] + c.Capacity, small);

                var corner = new Rect(rect.xMax - 64, rect.yMax - 64, 60, 60);
                if (game.IsLocked(c.Id))
                {
                    Art.Padlock(corner);
                    PairNumber(corner, c.KeyCarId);
                }
                else if (game.HasZombie(c.Id))
                {
                    Sprites.Zombie(new Rect(rect.xMax - 100, rect.yMax - 105, 110, 110), c.Id, Time.unscaledTime);
                    Art.Dot(new Rect(rect.xMax - 40, rect.yMax - 40, 44, 44), new Color(0, 0, 0, 0.75f));
                    GUI.Label(new Rect(rect.xMax - 40, rect.yMax - 40, 44, 44),
                        (c.ZombieUntil - game.CarsLeft).ToString(), small);
                }
                if (HoldsKey(c.Id))
                {
                    var key = new Rect(rect.x + 4, rect.y + 4, 60, 60);
                    Art.Key(key);
                    PairNumber(key, c.Id);
                }

                // Botão invisível sobre o desenho do carro.
                if (tutorial == null && GUI.Button(rect, GUIContent.none, GUIStyle.none)) Tap(c, rect);
            }
        }

        static Rect CarRect(Car car, float x0, float y0, float cell)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = 0, maxY = 0;
            foreach (var p in car.Cells())
            {
                minX = Mathf.Min(minX, p.X); minY = Mathf.Min(minY, p.Y);
                maxX = Mathf.Max(maxX, p.X); maxY = Mathf.Max(maxY, p.Y);
            }
            return new Rect(x0 + minX * cell + 4, y0 + minY * cell + 4,
                (maxX - minX + 1) * cell - 8, (maxY - minY + 1) * cell - 8);
        }

        bool HoldsKey(int carId)
        {
            foreach (var other in game.Level.Cars)
                if (other.KeyCarId == carId && !game.HasLeft(other.Id)) return true;
            return false;
        }

        /// <summary>Com mais de um cadeado, o número liga cada um à sua chave.</summary>
        void PairNumber(Rect icon, int keyCarId)
        {
            int number = 1;
            var seen = new bool[game.Level.Cars.Length];
            foreach (var car in game.Level.Cars)
                if (car.KeyCarId >= 0 && car.KeyCarId < keyCarId && !seen[car.KeyCarId])
                {
                    seen[car.KeyCarId] = true;
                    number++;
                }
            GUI.Label(new Rect(icon.x + 24, icon.y + 20, 44, 44), number.ToString(), small);
        }

        void Tap(Car car, Rect rect)
        {
            var result = game.Tap(car.Id);
            if (result == TapResult.Ignored) return;

            message = result == TapResult.Blocked ? "blocked"
                : result == TapResult.NoSlot ? "no_slot"
                : result == TapResult.Locked ? "locked"
                : result == TapResult.Zombie ? "zombie"
                : "tap_hint";
            messageArg = car.ZombieUntil - game.CarsLeft;
            animStart = Time.unscaledTime;
            if (result == TapResult.Moved) stage.Animate(car.Id, rect, (int)car.Facing * 90);
            shakingCar = result == TapResult.Moved ? -1 : car.Id;
            sfx.Play(result == TapResult.Moved ? sfx.Engine : sfx.Honk);
        }

        void DrawButtons(float y)
        {
            if (game.Status == GameStatus.Won)
            {
                bool last = levelNumber == LevelGenerator.LevelCount;
                if (GUI.Button(new Rect(290, y, 500, 120), T(last ? "levels" : "next"), button))
                {
                    if (last) screen = Screens.Levels;
                    else Load(levelNumber + 1);
                }
                return;
            }

            Help(new Rect(30, y, 250, 120), "undo", game.CanUndo, () => { game.Undo(); stage.Reset(game); });
            Help(new Rect(285, y, 250, 120), "extra",
                !game.ExtraSlotUsed && game.Status != GameStatus.LostHorde, () => game.AddExtraSlot());
            Help(new Rect(540, y, 250, 120), "call", !game.CallUsed && game.Slots.Count > 0
                && game.Status != GameStatus.LostHorde,
                () => { if (game.CallSurvivors()) stage.Animate(-1, default, 0); });
            if (GUI.Button(new Rect(795, y, 255, 120), T("restart"), button)) Load(levelNumber);
        }

        void Help(Rect rect, string key, bool available, Action use)
        {
            GUI.enabled = available && tutorial == null;
            if (GUI.Button(rect, T(key) + " ▶", button))
            {
                if (!ads.Show(() => { use(); message = "tap_hint"; })) message = "no_ad";
            }
            GUI.enabled = true;
        }

        void DrawTutorial()
        {
            var box = new Rect(90, 700, 900, 520);
            Art.Panel(box, new Color(0.05f, 0.06f, 0.09f, 0.97f));
            GUI.Label(new Rect(box.x + 50, box.y + 30, box.width - 100, 330), T(tutorial), label);
            if (GUI.Button(new Rect(340, box.y + 370, 400, 110), T("ok"), button)) tutorial = null;
        }
    }
}
