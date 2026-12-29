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
        const float ExitTime = 0.3f, ShakeTime = 0.3f;
        static readonly string[] Arrows = { "↑", "→", "↓", "←" };

        enum Screens { Menu, Levels, Playing }

        Screens screen = Screens.Menu;
        GameState game;
        Language language;
        Sfx sfx;
        readonly FakeAds ads = new FakeAds();
        int levelNumber;
        string message = "tap_hint";
        int messageArg;
        string tutorial;
        GameStatus lastStatus;
        int exitingCar = -1, shakingCar = -1;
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
            language = (Language)PlayerPrefs.GetInt("language", (int)device);
            sfx = new Sfx(gameObject) { Muted = PlayerPrefs.GetInt("muted", 0) == 1 };
        }

        void Update()
        {
            ads.Tick();
            if (screen != Screens.Playing) return;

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
            exitingCar = shakingCar = -1;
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

            // Tela virtual em retrato, centralizada, que cabe também em telas mais largas.
            float scale = Mathf.Min(Screen.width / Width, Screen.height / 1920f);
            height = Screen.height / scale;
            float offset = (Screen.width / scale - Width) / 2f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * Matrix4x4.Translate(new Vector3(offset, 0, 0));
            Art.Panel(new Rect(-20, -20, Width + 40, height + 40), new Color(0.10f, 0.12f, 0.16f));

            if (ads.Showing) { DrawAd(); return; }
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
            for (int i = 0; i < 4; i++)
                Art.Car(new Rect(150 + i * 210, 480, 120, 240), Art.Colors[i], 0);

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
            GUI.Label(new Rect(230, 60, 300, 70), T("level", levelNumber), label);
            DrawHorde(new Rect(560, 55, 490, 80));

            GUI.Label(new Rect(0, 150, Width, 60), T("queue", game.QueueLength - game.Boarded), small);
            for (int i = 0; i < 14 && game.Boarded + i < game.QueueLength; i++)
                DrawSurvivor(new Rect(36 + i * 72, 215, 66, 90), game.ColorAt(game.Boarded + i),
                    level.HiddenQueue && i >= 5);

            float slotWidth = (Width - 60) / game.SlotCount;
            for (int i = 0; i < game.SlotCount; i++)
            {
                var rect = new Rect(30 + i * slotWidth + 6, 325, slotWidth - 12, 150);
                Art.Panel(rect, new Color(1, 1, 1, 0.10f));
                if (i >= game.Slots.Count) continue;
                var parked = game.Slots[i];
                var c = level.Cars[parked.CarId];
                Art.Car(rect, Art.Colors[c.Color], 0);
                GUI.Label(rect, $"{Art.Symbols[c.Color]}\n{parked.Filled}/{c.Capacity}", small);
            }

            GUI.Label(new Rect(30, 485, Width - 60, 90), StatusText(), small);
            DrawBoard(new Rect(30, 580, Width - 60, height - 580 - 220));
            DrawButtons(height - 180);
            if (tutorial != null) DrawTutorial();
        }

        void DrawHorde(Rect r)
        {
            if (game.Level.HordeLimit == 0) { GUI.Label(r, T("no_horde"), small); return; }
            float danger = Mathf.Clamp01((float)game.Horde / game.Level.HordeLimit);
            Art.Panel(r, new Color(1, 1, 1, 0.12f));
            if (danger > 0)
                Art.Panel(new Rect(r.x, r.y, r.width * danger, r.height), new Color(0.45f, 0.7f, 0.2f, 0.9f));
            GUI.Label(r, T("horde", game.Horde, game.Level.HordeLimit), small);
        }

        void DrawSurvivor(Rect r, int color, bool hidden)
        {
            var shirt = hidden ? Color.gray : Art.Colors[color];
            Art.Dot(new Rect(r.x + 17, r.y, 32, 32), new Color(1f, 0.85f, 0.7f));
            Art.Panel(new Rect(r.x + 6, r.y + 30, r.width - 12, r.height - 30), shirt);
            GUI.Label(new Rect(r.x, r.y + 30, r.width, r.height - 30), hidden ? "?" : Art.Symbols[color], small);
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
                bool exiting = c.Id == exitingCar && elapsed < ExitTime;
                if (game.HasLeft(c.Id) && !exiting) continue;

                float minX = float.MaxValue, minY = float.MaxValue, maxX = 0, maxY = 0;
                foreach (var p in c.Cells())
                {
                    minX = Mathf.Min(minX, p.X); minY = Mathf.Min(minY, p.Y);
                    maxX = Mathf.Max(maxX, p.X); maxY = Mathf.Max(maxY, p.Y);
                }
                var rect = new Rect(x0 + minX * cell + 4, area.y + minY * cell + 4,
                    (maxX - minX + 1) * cell - 8, (maxY - minY + 1) * cell - 8);

                if (exiting)
                {
                    float travel = elapsed / ExitTime * cell * level.Height;
                    int d = (int)c.Facing;
                    rect.x += d == 1 ? travel : d == 3 ? -travel : 0;
                    rect.y += d == 2 ? travel : d == 0 ? -travel : 0;
                }
                else if (c.Id == shakingCar && elapsed < ShakeTime)
                    rect.x += Mathf.Sin(elapsed * 70) * 8;

                Art.Car(rect, Art.Colors[c.Color], (int)c.Facing);
                GUI.Label(rect, $"{Arrows[(int)c.Facing]}{Art.Symbols[c.Color]}\n{c.Capacity}", small);
                if (exiting) continue;

                var corner = new Rect(rect.xMax - 64, rect.yMax - 64, 60, 60);
                if (game.IsLocked(c.Id))
                {
                    Art.Padlock(corner);
                    PairNumber(corner, c.KeyCarId);
                }
                else if (game.HasZombie(c.Id))
                {
                    Art.Dot(corner, new Color(0.3f, 0.55f, 0.15f));
                    GUI.Label(corner, "Z" + (c.ZombieUntil - game.CarsLeft), small);
                }
                if (HoldsKey(c.Id))
                {
                    var key = new Rect(rect.x + 4, rect.y + 4, 60, 60);
                    Art.Key(key);
                    PairNumber(key, c.Id);
                }

                // Botão invisível sobre o desenho do carro.
                if (tutorial == null && GUI.Button(rect, GUIContent.none, GUIStyle.none)) Tap(c);
            }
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

        void Tap(Car car)
        {
            int before = game.Boarded;
            var result = game.Tap(car.Id);
            if (result == TapResult.Ignored) return;

            message = result == TapResult.Blocked ? "blocked"
                : result == TapResult.NoSlot ? "no_slot"
                : result == TapResult.Locked ? "locked"
                : result == TapResult.Zombie ? "zombie"
                : "tap_hint";
            messageArg = car.ZombieUntil - game.CarsLeft;
            animStart = Time.unscaledTime;
            exitingCar = result == TapResult.Moved ? car.Id : -1;
            shakingCar = result == TapResult.Moved ? -1 : car.Id;
            sfx.Play(result == TapResult.Moved ? sfx.Engine : sfx.Honk);
            if (game.Boarded > before) sfx.Play(sfx.Board);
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

            Help(new Rect(30, y, 250, 120), "undo", game.CanUndo, () => game.Undo());
            Help(new Rect(285, y, 250, 120), "extra", !game.ExtraSlotUsed, () => game.AddExtraSlot());
            Help(new Rect(540, y, 250, 120), "call", !game.CallUsed && game.Slots.Count > 0
                && game.Status != GameStatus.LostHorde, () => game.CallSurvivors());
            if (GUI.Button(new Rect(795, y, 255, 120), T("restart"), button)) Load(levelNumber);
        }

        void Help(Rect rect, string key, bool available, Action use)
        {
            GUI.enabled = available && tutorial == null;
            if (GUI.Button(rect, T(key) + " ▶", button))
                ads.Show(() => { use(); message = "tap_hint"; });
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
