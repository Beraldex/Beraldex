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

        enum Screens { Menu, Levels, Playing, Refuge }

        Screens screen = Screens.Menu;
        GameState game;
        Language language;
        Sfx sfx;
        IRewardedAds ads;
        readonly Progress progress = new Progress(new PrefsStore());
        Core.Reward reward;
        int page;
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
                reward = progress.Win(levelNumber, game.Stars, game.QueueLength);
                PlayerPrefs.Save();
            }
            else if (status != GameStatus.Playing) sfx.Play(sfx.Lose);
        }

        /// <summary>Número do dia no calendário do aparelho.</summary>
        static int Today => (int)(DateTime.Today - new DateTime(2020, 1, 1)).TotalDays;

        void Load(int number)
        {
            levelNumber = Mathf.Clamp(number, 1, LevelGenerator.LevelCount);
            game = new GameState(LevelGenerator.Generate(levelNumber));
            lastStatus = game.Status;
            screen = Screens.Playing;
            message = "tap_hint";
            shakingCar = -1;
            stage.Reset(game);
            progress.StartLevel();
            PlayerPrefs.Save();
            tutorial = TutorialFor(levelNumber);
        }

        static string TutorialFor(int number)
        {
            switch (number)
            {
                case 1: return "tut_1";
                case 2: return "tut_2";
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
            else if (screen == Screens.Refuge) DrawRefuge();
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

            DrawCoins(new Rect(40, 30, 300, 70));
            if (progress.Streak > 1) GUI.Label(new Rect(640, 30, 400, 70), T("streak", progress.Streak), small);
            if (progress.DailyAvailable(Today)
                && GUI.Button(new Rect(240, 740, 600, 100), T("daily", progress.DailyPrize(Today)), button))
            {
                progress.ClaimDaily(Today);
                PlayerPrefs.Save();
                sfx.Play(sfx.Win);
            }

            if (GUI.Button(new Rect(240, 860, 600, 160), T("play") + "  " + progress.Unlocked, button))
                Load(progress.Unlocked);
            if (GUI.Button(new Rect(240, 1040, 290, 130), T("levels"), button))
            {
                page = (progress.Unlocked - 1) / PerPage;
                screen = Screens.Levels;
            }
            if (GUI.Button(new Rect(550, 1040, 290, 130), T("refuge"), button)) screen = Screens.Refuge;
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

        const int PerPage = 25;

        void DrawCoins(Rect r)
        {
            Art.Panel(r, new Color(0, 0, 0, 0.5f));
            Sprites.Coin(new Rect(r.x + 10, r.y + 5, r.height - 10, r.height - 10));
            GUI.Label(new Rect(r.x + r.height, r.y, r.width - r.height, r.height), progress.Coins.ToString(), label);
        }

        void DrawLevels()
        {
            GUI.Label(new Rect(0, 60, Width, 80), T("levels"), label);
            for (int i = 0; i < PerPage; i++)
            {
                int n = page * PerPage + i + 1;
                if (n > LevelGenerator.LevelCount) break;
                var rect = new Rect(50 + i % 5 * 200, 200 + i / 5 * 220, 180, 190);
                int stars = progress.Stars(n);
                if (LevelGenerator.IsHard(n))
                    Art.Panel(new Rect(rect.x - 7, rect.y - 7, rect.width + 14, rect.height + 14),
                        new Color(0.85f, 0.25f, 0.2f));
                GUI.enabled = n <= progress.Unlocked;
                if (GUI.Button(rect, $"{n}\n{new string('★', stars)}{new string('☆', 3 - stars)}", button)) Load(n);
            }

            int pages = (LevelGenerator.LevelCount + PerPage - 1) / PerPage;
            GUI.enabled = page > 0;
            if (GUI.Button(new Rect(50, 1340, 200, 120), "←", button)) page--;
            GUI.enabled = page < pages - 1;
            if (GUI.Button(new Rect(830, 1340, 200, 120), "→", button)) page++;
            GUI.enabled = true;
            GUI.Label(new Rect(300, 1340, 480, 120), (page + 1) + " / " + pages, label);
            if (GUI.Button(new Rect(340, height - 180, 400, 120), T("back"), button)) screen = Screens.Menu;
        }

        void DrawRefuge()
        {
            GUI.Label(new Rect(0, 50, Width, 80), T("refuge"), title);
            GUI.Label(new Rect(0, 180, Width, 60), T("rescued", progress.Rescued), label);
            int built = progress.BuiltCount;
            string next = built == Progress.Buildings.Length ? T("refuge_done")
                : T("next_build", T("b" + built), Progress.Buildings[built]);
            GUI.Label(new Rect(40, 250, Width - 80, 60), next, small);

            Art.Panel(new Rect(30, 340, Width - 60, 1380), new Color(0.24f, 0.36f, 0.2f));
            for (int i = 0; i < Progress.Buildings.Length; i++)
            {
                var spot = new Rect(70 + i % 3 * 325, 370 + i / 3 * 315, 290, 290);
                var picture = new Rect(spot.x + 25, spot.y + 10, 240, 240);
                if (i < built)
                {
                    Sprites.Building(picture, i, Color.white);
                    GUI.Label(new Rect(spot.x, spot.y + 235, spot.width, 55), T("b" + i), small);
                }
                else
                {
                    Art.Panel(spot, new Color(0, 0, 0, 0.18f));
                    Sprites.Building(picture, i, new Color(0, 0, 0, 0.35f));
                    GUI.Label(new Rect(spot.x, spot.y + 235, spot.width, 55), Progress.Buildings[i].ToString(), small);
                }
            }
            // Os moradores passeiam conforme o refúgio cresce.
            for (int i = 0; i < Math.Min(built * 2, 14); i++)
            {
                float x = 60 + Mathf.PingPong(Time.unscaledTime * (25 + i * 3) + i * 137, 860);
                Sprites.Survivor(new Rect(x, 1630 - i % 2 * 20, 90, 90), i, Art.Colors[i % 6]);
            }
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
            GUI.Label(new Rect(230, 45, 260, 60), T("level", levelNumber), label);
            if (level.Hard)
            {
                Art.Panel(new Rect(275, 105, 170, 42), new Color(0.85f, 0.25f, 0.2f));
                GUI.Label(new Rect(275, 105, 170, 42), T("hard"), small);
            }
            DrawCoins(new Rect(495, 55, 230, 70));
            stage.DrawHorde(new Rect(30, 155, Width - 60, 135), small,
                level.HordeLimit == 0 ? T("no_horde") : T("horde", game.Horde, level.HordeLimit));
            GUI.Label(new Rect(730, 60, 320, 70), T("queue", game.QueueLength - game.Boarded), small);
            stage.DrawQueue(small);

            GUI.Label(new Rect(30, 605, Width - 60, 80), StatusText(), small);
            DrawBoard(new Rect(30, BoardTop, Width - 60, height - BoardTop - 220));
            // Depois do estacionamento, para os carros em movimento passarem por cima.
            stage.DrawSpots(Width, small, () => sfx.Play(sfx.Board));
            DrawButtons(height - 180);
            if (game.Status == GameStatus.Won && !stage.Busy) DrawVictory();
            if (tutorial != null) DrawTutorial();
        }

        string StatusText()
        {
            switch (game.Status)
            {
                case GameStatus.Won: return T("won");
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

                bool mystery = c.Mystery && !game.IsExitClear(c.Id);
                Sprites.Vehicle(rect, c.Capacity, mystery ? Color.gray : Art.Colors[c.Color], (int)c.Facing * 90);
                var tag = new Rect(rect.x + rect.width / 2 - 45, rect.y + rect.height / 2 - 30, 90, 60);
                Art.Panel(tag, new Color(0, 0, 0, 0.55f));
                GUI.Label(tag, Arrows[(int)c.Facing] + (mystery ? "?" : Art.Symbols[c.Color]) + c.Capacity, small);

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
                if (tutorial == null && game.Status != GameStatus.Won
                    && GUI.Button(rect, GUIContent.none, GUIStyle.none)) Tap(c, rect);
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
            if (result == TapResult.Moved || result == TapResult.Blocked) progress.MarkPlayed();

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
            if (game.Status == GameStatus.Won) return;

            Help(new Rect(30, y, 250, 130), "undo", Progress.UndoPrice, game.CanUndo, () =>
            {
                if (!game.Undo()) return false;
                stage.Reset(game);
                return true;
            });
            Help(new Rect(285, y, 250, 130), "extra", Progress.ExtraSlotPrice,
                !game.ExtraSlotUsed && game.Status != GameStatus.LostHorde, () => game.AddExtraSlot());
            Help(new Rect(540, y, 250, 130), "call", Progress.CallPrice,
                !game.CallUsed && game.Slots.Count > 0 && game.Status != GameStatus.LostHorde, () =>
            {
                if (!game.CallSurvivors()) return false;
                stage.Animate(-1, default, 0);
                return true;
            });
            if (GUI.Button(new Rect(795, y, 255, 130), T("restart"), button)) Load(levelNumber);
        }

        /// <summary>Paga com moedas; sem moedas suficientes, oferece um anúncio.</summary>
        void Help(Rect rect, string key, int price, bool available, Func<bool> use)
        {
            bool canPay = progress.Coins >= price;
            GUI.enabled = available && tutorial == null;
            if (GUI.Button(rect, T(key) + "\n" + (canPay ? "● " + price : "▶"), button))
            {
                if (canPay)
                {
                    if (use()) { progress.Spend(price); message = "tap_hint"; PlayerPrefs.Save(); }
                }
                else if (!ads.Show(() => { if (use()) message = "tap_hint"; })) message = "no_ad";
            }
            GUI.enabled = true;
        }

        void DrawVictory()
        {
            var box = new Rect(90, 560, 900, 900);
            Art.Panel(box, new Color(0.05f, 0.06f, 0.09f, 0.97f));
            GUI.Label(new Rect(box.x, box.y + 30, box.width, 80), T("won"), label);
            GUI.Label(new Rect(box.x, box.y + 110, box.width, 140),
                new string('★', game.Stars) + new string('☆', 3 - game.Stars), title);

            float y = box.y + 270;
            if (reward.Survivors > 0)
            {
                GUI.Label(new Rect(box.x, y, box.width, 60), T("saved", reward.Survivors), label);
                y += 70;
            }
            if (reward.Coins > 0)
            {
                Sprites.Coin(new Rect(box.x + 340, y, 70, 70));
                GUI.Label(new Rect(box.x + 420, y, 200, 70), "+" + reward.Coins, label);
                y += 80;
            }
            if (reward.StreakBonus > 0)
            {
                GUI.Label(new Rect(box.x, y, box.width, 60), T("streak_bonus", reward.StreakBonus), small);
                y += 60;
            }
            if (reward.Building >= 0)
            {
                Sprites.Building(new Rect(box.x + 375, y, 150, 150), reward.Building, Color.white);
                GUI.Label(new Rect(box.x, y + 145, box.width, 55), T("built", T("b" + reward.Building)), small);
            }

            bool last = levelNumber == LevelGenerator.LevelCount;
            if (GUI.Button(new Rect(box.x + 60, box.yMax - 150, 370, 110), T("replay"), button)) Load(levelNumber);
            if (GUI.Button(new Rect(box.xMax - 430, box.yMax - 150, 370, 110), T(last ? "levels" : "next"), button))
            {
                if (last) screen = Screens.Levels;
                else Load(levelNumber + 1);
            }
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
