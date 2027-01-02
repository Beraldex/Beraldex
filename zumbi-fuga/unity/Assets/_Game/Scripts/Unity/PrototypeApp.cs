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
    public sealed partial class PrototypeApp : MonoBehaviour
    {
        const float Width = 1080f;
        enum Screens { Menu, Levels, Playing, Refuge, Map, District, Missions, Join, Ranking, Week, Friends, Person, Profile, Invite, Duel, Share, Visit, Pick, Rescue, After }
        enum Info { None, Coins, Rules, Opinion, Thanks, Data }

        sealed class KeyFlight { public Vector3 From; public int To; public Color Color; public float Start; }

        sealed class Popup { public string Text; public int Combo; public float Start; public Vector2 At; }
        sealed class Flight { public Vector2 From; public float Start; }

        static readonly Color Orange = new Color(1f, .55f, .15f), Soft = new Color(.78f, .81f, .85f),
            Danger = new Color(.92f, .18f, .12f);
        /// <summary>Cada par de chave e cadeado tem uma cor que não se confunde com as dos carros.</summary>
        static readonly Color[] PairColors =
            { new Color(1, .92f, .35f), new Color(.35f, .95f, 1), new Color(1, .55f, .85f), new Color(.65f, 1, .5f) };

        Cenario world;
        Refugio refuge;
        Screens screen = Screens.Menu;
        Info info;
        GameState game;
        Language language;
        Sfx sfx;
        IRewardedAds ads;
        readonly PrefsStore store = new PrefsStore();
        Progress progress;
        Metrics metrics;
        Core.Reward reward;
        readonly List<KeyFlight> keys = new List<KeyFlight>();
        int page, levelNumber, messageArg, pending = -1, pot, counted, starsShown, reported;
        string message = "tap_hint", tutorial;
        readonly Queue<string> tutorials = new Queue<string>();
        readonly List<Popup> popups = new List<Popup>();
        readonly List<Flight> flights = new List<Flight>();
        (float at, int combo, int car) celebration = (-1, 0, -1);
        float bannerAt;
        GameStatus lastStatus;
        LossReport loss;
        // Dica guiada aceita para esta tentativa: quantas restam, o que está sendo olhado e o carro marcado.
        Guide guide;
        int guideLeft, guideAt = -1, guideCar = -1;
        bool lossCounted;
        int held = -1;      // carro sob o dedo
        float heldAt;
        Vector2 heldFrom;
        bool narrow;   // venceu com a horda a um passo
        bool finished; // a animação do fim da fase já terminou
        float finishedAt, height, scale, left, top;
        Rect lastArea;
        GUIStyle label, small, tiny, title, number, button, action, panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => DontDestroyOnLoad(new GameObject("FugaLotada", typeof(PrototypeApp)));

        void Awake()
        {
            PrepareStudio();
#if !UNITY_WEBGL
            Application.targetFrameRate = 60; // no navegador, quem dita o ritmo é ele
#endif
            useGUILayout = false; // tudo tem lugar fixo: dispensa uma passada inteira da interface por quadro
            if (Camera.main == null)
                new GameObject("Camera", typeof(Camera), typeof(AudioListener)).tag = "MainCamera";

            PrefsStore.BringOldProgress();
            var device = Application.systemLanguage == SystemLanguage.Portuguese ? Language.PtBr
                : Application.systemLanguage == SystemLanguage.Spanish ? Language.Es
                : Language.En;
            progress = new Progress(store) { Clock = TrustedNow };
            metrics = new Metrics(store);
            language = (Language)Mathf.Clamp(PlayerPrefs.GetInt("language", (int)device), 0, 2);
#if FUGA_ADMOB && !UNITY_EDITOR
            ads = new AdMobAds();
#else
            ads = new FakeAds();
#endif
            Veiculo.Symbols = PlayerPrefs.GetInt("symbols", 0) == 1;
            sfx = new Sfx(gameObject) { Muted = PlayerPrefs.GetInt("muted", 0) == 1 };
            world = new Cenario { Sound = name => { if (screen == Screens.Playing) sfx.Play(name); } };
            refuge = new Refugio(world.Camera) { Sound = name => sfx.Play(name) };
            town = new Distrito(world.Camera) { Sound = name => sfx.Play(name) };
            OpenMenu();
            Dados.Watch();
            StartOnline();
            StartOpinion();
        }

        /// <summary>O menu mostra ao fundo o estacionamento da próxima fase.</summary>
        void OpenMenu()
        {
            screen = Screens.Menu;
            info = Info.None;
            tutorial = null;
            tutorials.Clear();
            ClearPlay();
            game = new GameState(LevelGenerator.Generate(progress.Unlocked));
            world.Reset(game);
            progress.PrepareRefuge();
            progress.PrepareRegions();
            refugeNews = progress.CityNews;
            SyncOnline();
        }

        void ClearPlay()
        {
            keys.Clear();
            popups.Clear();
            flights.Clear();
            pending = held = guideAt = guideCar = -1;
            guide = null;
            pot = reported = 0;
            celebration = (-1, 0, -1);
        }

        void Update()
        {
            ads.Tick();
            Measure();
            Ritmo.Tick(Time.unscaledDeltaTime);
            UpdateOnline();
            TickRefuge();
            if (town.Open) town.Update(); else if (refuge.Open) refuge.Update(); else world.Update();
            bool playing = screen == Screens.Playing;
            sfx.Music(!playing ? "m_menu" : world.Alert > 0 || world.Attacking ? "m_perigo" : "m_jogo");
            sfx.Update(Time.unscaledDeltaTime, playing && game.Level.HordeLimit > 0 ? (world.Alert == 2 ? 1.6f : .3f + world.Danger * .7f) : 0,
                playing && game.Level.ThunderEvery > 0);
            if (playing) UpdatePlay();

            // Espera a animação terminar antes de comemorar ou lamentar.
            if (!playing || world.Busy) return;
            var status = game.Status;
            if (status == lastStatus) return;
            lastStatus = status;
            finished = status != GameStatus.Playing;
            finishedAt = Time.unscaledTime;
            if (finished) DataEnd();
            if (status == GameStatus.Won)
            {
                sfx.Play("vitoria");
                narrow = game.NoiseLeft <= 1;
                counted = starsShown = 0;
                if (mode != Mode.Campaign) { reward = default; WonOutside(); PlayerPrefs.Save(); return; }
                progress.KeepRun(game);
                reward = progress.Win(levelNumber, game.Stars, game.QueueLength, game.ComboCoins, new Match
                {
                    Helps = game.Helps, BestCombo = game.BestCombo, Honks = game.HonkNoise, RunOver = world.RunOver - reported,
                    BigCars = Array.FindAll(game.Level.Cars, c => c.Capacity >= 6).Length
                });
                reported = world.RunOver;
                encorePaid = progress.WinEncore(Today, game);
                FindNews();
                PlayerPrefs.Save();
                SyncOnline();
            }
            else if (finished)
            {
                sfx.Play("fim");
                loss = Advisor.Explain(game);
                if (mode != Mode.Campaign) return;
                if (!lossCounted) progress.AddLoss(levelNumber);
                lossCounted = true;
                progress.AddRunOver(levelNumber, world.RunOver - reported);
                reported = world.RunOver;
                PlayerPrefs.Save();
            }
        }

        /// <summary>O que acontece com o tempo: toque guardado, festa do combo e contagem da vitória.</summary>
        void UpdatePlay()
        {
            float now = Time.unscaledTime;
            if (pending >= 0 && world.BayFree)
            {
                int car = pending;
                pending = -1;
                Tap(game.Level.Cars[car]);
            }
            if (guideLeft > 0 && !world.Busy && pending < 0 && !finished && tutorial == null) TickGuide();
            if (celebration.at > 0 && now >= celebration.at)
            {
                var (_, combo, car) = celebration;
                celebration = (-1, 0, -1);
                var at = Point(world.CarTop(car));
                world.Celebrate(car, combo);
                sfx.Play("combo", Mathf.Pow(2, Mathf.Min(combo - 2, 7) * 2 / 12f)); // sobe um tom a cada carro
                popups.Add(new Popup { Text = T("combo" + (combo >= 15 ? 15 : combo >= 10 ? 10 : combo >= 8 ? 8 : Mathf.Min(combo, 6))), Combo = combo, Start = now, At = at });
                for (int i = 0; i < game.ComboCoins - pot; i++) flights.Add(new Flight { From = at, Start = now + .25f + i * .09f });
                pot = game.ComboCoins;
            }
            if (!finished || game.Status != GameStatus.Won) return;
            if (starsShown < game.Stars && now > finishedAt + .3f + starsShown * .3f)
                sfx.Play("combo", 1 + .2f * starsShown++);
            int target = Mathf.RoundToInt(reward.Total * Mathf.Clamp01((now - finishedAt - 1.4f) / .9f));
            if (target > counted) { counted = target; sfx.Play("conta"); }
        }

        /// <summary>Olha um carro por quadro depois de cada jogada e marca o que ainda leva à saída, se a escolha importa.</summary>
        void TickGuide()
        {
            if (guideAt != game.Moves.Count) { guideAt = game.Moves.Count; guide = new Guide(game); }
            if (guide == null) return;
            guide.Step();
            if (!guide.Done) return;
            guideCar = guide.Car;
            guide = null;
            if (guideCar < 0) return;
            guideLeft--;
            game.CountHelp();
            message = "guide_on";
            sfx.Play("conta");
        }

        void LateUpdate()
        {
            if (town.Open) town.LateUpdate(); else if (refuge.Open) refuge.LateUpdate(); else world.LateUpdate();
        }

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
            aimed = 0;
            if (town.Open) town.Fit(DistrictArea); else if (refuge.Open) refuge.Fit(RefugeArea); else world.Fit(area);
        }

        /// <summary>Número do dia no calendário do aparelho.</summary>
        static int Today => (int)(DateTime.Today - new DateTime(2020, 1, 1)).TotalDays;

        void Load(int level)
        {
            level = Mathf.Clamp(level, 1, LevelGenerator.LevelCount);
            var board = LevelGenerator.Generate(level);
            if (level == 100 || level == LevelGenerator.LevelCount) board.Group = SpecialMission.Spread(board, 3); // só os símbolos da família: a fase é a mesma
            Begin(board, Mode.Campaign);
            progress.StartLevel();
            PlayerPrefs.Save();
        }

        void Begin(Level level, Mode kind)
        {
            CloseRefuge();
            mode = kind;
            lossCounted = false;
            guideLeft = 0;
            levelNumber = level.Number;
            game = new GameState(level);
            lastStatus = game.Status;
            finished = false;
            screen = Screens.Playing;
            info = Info.None;
            message = "tap_hint";
            ClearPlay();
            Measure();
            world.Reset(game);
            tutorials.Clear();
            foreach (var key in kind == Mode.Campaign ? TutorialsFor(levelNumber) : TutorialsOutside(level)) tutorials.Enqueue(key);
            tutorial = tutorials.Count > 0 ? tutorials.Dequeue() : null;
            bannerAt = playedFrom = Time.unscaledTime;
            Dados.Event("comecou:" + DataLevel);
            PlayerPrefs.Save();
        }

        /// <summary>As explicações da fase. As mais novas aparecem no primeiro encontro, seja em que fase for.</summary>
        IEnumerable<string> TutorialsFor(int number)
        {
            var level = game.Level;
            if (number == 100 && !progress.Did(Progress.Once.Call100)) { progress.Do(Progress.Once.Call100); yield return "call100_1"; }
            if (number == LevelGenerator.LevelCount && !progress.Did(Progress.Once.CallFinal)) { progress.Do(Progress.Once.CallFinal); yield return "call1000_1"; }
            var fixedOne = TutorialFor(number);
            if (fixedOne != null) { FirstTime(fixedOne); yield return fixedOne; }
            if (number >= 5 && FirstTime("tut_hold")) yield return "tut_hold";
            if (number >= 3 && FirstTime("tut_combo")) yield return "tut_combo";
            foreach (Item item in Enum.GetValues(typeof(Item)))
                if (progress.GiftItem(item, number)) yield return "tut_item" + (int)item;
            foreach (var key in Novelties(level)) yield return key;
        }

        /// <summary>O que a fase tem de especial e o jogador ainda não conhece.</summary>
        static IEnumerable<string> Novelties(Level level)
        {
            if (level.Mega && FirstTime("tut_mega")) yield return "tut_mega";
            if (level.Mix == Mix.Buses && FirstTime("tut_buses")) yield return "tut_buses";
            if (Array.Exists(level.Cars, c => c.AlarmAt > 0) && FirstTime("tut_alarm")) yield return "tut_alarm";
            if (level.GateUntil > 0 && FirstTime("tut_gate")) yield return "tut_gate";
            if (level.SlotOpensAt > 0 && FirstTime("tut_closed")) yield return "tut_closed";
            if (level.ThunderEvery > 0 && FirstTime("tut_thunder")) yield return "tut_thunder";
        }

        static bool FirstTime(string key)
        {
            if (PlayerPrefs.GetInt("seen_" + key, 0) == 1) return false;
            PlayerPrefs.SetInt("seen_" + key, 1);
            return true;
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
                else if (info == Info.Opinion) CloseOpinion();
                else if (info != Info.None) info = Info.None;
                else if (BackCity()) { }
                else if (screen == Screens.Playing) Leave();
                else if (CloseSheet()) { }
                else if (screen != Screens.Menu && !BackOnline()) { CloseRefuge(); OpenMenu(); }
                Event.current.Use();
            }

            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * Matrix4x4.Translate(new Vector3(left, top, 0));

            if (DrawStudio()) return;
            if (ads.Overlay) { DrawAd(); return; }
            GUI.enabled = info == Info.None;
            if (cine != null) DrawCine();
            else if (screen == Screens.Menu) DrawMenu();
            else if (screen == Screens.Map) DrawMap();
            else if (screen == Screens.District) DrawDistrict();
            else if (screen == Screens.Levels) DrawLevels();
            else if (screen == Screens.Refuge) DrawRefuge();
            else if (screen == Screens.Missions) DrawMissions();
            else if (screen == Screens.After) DrawAfter();
            else if (screen == Screens.Playing) DrawGame();
            else DrawOnline();
            GUI.enabled = true;
            if (info == Info.Coins) DrawCoinsInfo();
            else if (info == Info.Rules) DrawRules();
            else if (info == Info.Opinion) DrawOpinion();
            else if (info == Info.Thanks) DrawThanks();
            else if (info == Info.Data) DrawData();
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

        void PrepareStudio()
        {
#if !UNITY_WEBGL
            studio = gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
            studio.playOnAwake = false;
            studio.renderMode = UnityEngine.Video.VideoRenderMode.APIOnly;
            studio.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None;
            studio.url = System.IO.Path.Combine(Application.streamingAssetsPath, "abertura.mp4");
            studio.errorReceived += (v, why) => studioStart = -1;
            studio.Prepare();
#endif
        }

        float studioFrom = -1, studioStart;
        bool studioDone;
#if !UNITY_WEBGL
        UnityEngine.Video.VideoPlayer studio;
#endif

        /// <summary>A abertura da Beraldex Studios. No navegador ela toca na página enquanto o jogo carrega; aqui o menu já está pronto atrás e um toque pula.</summary>
        bool DrawStudio()
        {
#if UNITY_WEBGL
            return false;
#else
            const float film = 2.6f, stay = 2.9f, fade = .35f;
            if (studioDone) return false;
            if (studioFrom < 0) studioFrom = Time.unscaledTime;
            float now = Time.unscaledTime;
            if (studioStart == 0)
            {
                // Sem o vídeo pronto em dois segundos e meio, aparece o logo parado.
                if (studio.isPrepared) { studio.Play(); studioStart = now; }
                else if (now - studioFrom > 2.5f) studioStart = -1;
            }
            if (studioStart < 0 && studioStart > -2) { studioStart = -2; studioFrom = now - (stay - 1.6f); }
            bool still = studioStart == -2;
            float t = still ? now - studioFrom : studioStart > 0 ? now - studioStart : 0;
            var e = Event.current;
            if (t > stay + fade || now - studioFrom > .2f && (e.type == EventType.MouseDown || e.type == EventType.KeyDown))
            {
                studioDone = true;
                Destroy(studio);
                if (e.type == EventType.MouseDown || e.type == EventType.KeyDown) e.Use();
                return false;
            }
            if (t > stay && e.type == EventType.Repaint) DrawMenu();
            float show = 1 - Mathf.Clamp01((t - stay) / fade);
            Icon(new Rect(-left - 10, -top - 10, Screen.width / scale + 20, Screen.height / scale + 20), null, new Color(0, 0, 0, show));
            if (e.type == EventType.Repaint)
            {
                var picture = still ? Modelos.Ui("estudio") : studio.texture;
                float w = still ? 860 : Width, h = picture == null ? 0 : w * picture.height / picture.width;
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, show);
                if (picture != null && (still || t > 0)) GUI.DrawTexture(new Rect((Width - w) / 2, (height - h) / 2, w, h), picture);
                GUI.color = old;
                if (!still && t > film && studio.isPlaying) studio.Pause(); // para no logo
            }
            else if (e.type != EventType.Layout) e.Use();
            return true;
#endif
        }

        void DrawMenu()
        {
            Shade(.5f);
            string name = T("title");
            int cut = name.IndexOf(' ');
            Text(new Rect(0, 150, Width, 290), name.Substring(0, cut), new GUIStyle(title) { fontSize = 290 }, new Color(1, .93f, .85f));
            Text(new Rect(0, 395, Width, 220), name.Substring(cut + 1), new GUIStyle(title) { fontSize = 220 }, Orange);

            DrawCoins(new Rect(40, 40, 270, 84));
            DrawTrophy(new Rect(956, 40, 84, 84));
            if (progress.Streak > 1) Text(new Rect(330, 40, 610, 84), T("streak", progress.Streak), small, Soft);
            if (progress.DailyAvailable(Today)
                && GUI.Button(new Rect(220, 660, 640, 110), T("daily", progress.DailyPrize(Today)), button))
            {
                progress.ClaimDaily(Today);
                PlayerPrefs.Save();
                sfx.Play("moeda");
            }

            float y = 820;
            if (Button(new Rect(220, y, 640, 190), T("play"), new GUIStyle(action) { fontSize = 110 })) { PlayOn(); return; }
            Text(new Rect(220, y + 196, 640, 60), progress.EncoreOpen ? T("after_title") : T("level", progress.Unlocked) + " - " + T("th" + LevelGenerator.Theme(progress.Unlocked)), small, Soft);
            if (Button(new Rect(220, y + 280, 310, 130), T("levels")))
            {
                page = (progress.Unlocked - 1) / PerPage;
                screen = Screens.Levels;
                return;
            }
            if (Button(new Rect(550, y + 280, 310, 130), T(progress.RegionOpen(Regions.All[1]) ? "city" : "refuge"))) { OpenCity(); return; }
            if (refugeNews) Icon(Around(new Vector2(848, y + 292), 62), "novo");
            if (Button(new Rect(220, y + 430, 310, 130), T("missions"))) { screen = Screens.Missions; return; }
            if (Button(new Rect(550, y + 430, 310, 130), T(sfx.Muted ? "sound_off" : "sound_on")))
            {
                sfx.Muted = !sfx.Muted;
                PlayerPrefs.SetInt("muted", sfx.Muted ? 1 : 0);
            }

            // Para quem confunde cores: um símbolo para cada cor, nos carros e nas pessoas.
            if (Button(new Rect(220, y + 580, 640, 90), T(Veiculo.Symbols ? "symbols_on" : "symbols_off")))
            {
                Veiculo.Symbols = !Veiculo.Symbols;
                PlayerPrefs.SetInt("symbols", Veiculo.Symbols ? 1 : 0);
                world.Reset(game);
            }

            DrawDataButton(new Rect(290, y + 795, 500, 80));
            DrawOpinionButton(new Rect(220, y + 690, 640, 90));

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

            if (ads.PrivacyOptionsRequired && Button(new Rect(290, y + 795, 500, 80), T("privacy")))
                ads.ShowPrivacyOptions();
        }

        const int PerPage = 20; // dois cenários por página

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
                T("coins_info", Progress.UndoPrice, Progress.ExtraSlotPrice, Progress.CallPrice), small);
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
                var rect = new Rect(50 + i % 5 * 200, 265 + i / 5 * 212 + i / 10 * 92, 180, 195);
                if (i % 10 == 0)
                    Text(new Rect(50, rect.y - 72, Width - 100, 66), T("th" + LevelGenerator.Theme(n)), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }, Orange);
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
            float nav = Mathf.Min(1300, height - 340);
            if (Button(new Rect(50, nav, 130, 120), "<<", action)) page = Mathf.Max(0, page - 5);
            if (Button(new Rect(195, nav, 150, 120), "<", action)) page = Mathf.Max(0, page - 1);
            if (Button(new Rect(735, nav, 150, 120), ">", action)) page = Mathf.Min(pages - 1, page + 1);
            if (Button(new Rect(900, nav, 130, 120), ">>", action)) page = Mathf.Min(pages - 1, page + 5);
            Text(new Rect(350, nav, 380, 120), (page + 1) + " / " + pages, label);
            if (Button(new Rect(340, height - 180, 400, 120), T("back"))) screen = Screens.Menu;
        }

        /// <summary>Balão de fala com a ponta no lugar indicado, sempre dentro da tela.</summary>
        void Balloon(Vector2 at, string text)
        {
            var style = new GUIStyle(small);
            float w = Mathf.Min(620, style.CalcSize(new GUIContent(text)).x + 60), h = style.CalcHeight(new GUIContent(text), w - 40) + 28;
            var r = new Rect(Mathf.Clamp(at.x - w / 2, 14, Width - w - 14), Mathf.Max(325, at.y - h - 22), w, h);
            Slab(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(1, .6f, .2f, .95f));
            Slab(r, new Color(.05f, .06f, .08f, .97f));
            Icon(new Rect(at.x - 9, r.yMax + 2, 18, 18), "disco", new Color(1, .6f, .2f, .95f));
            Text(new Rect(r.x + 20, r.y, r.width - 40, r.height), text, style);
        }

        static readonly string[] MissionIcons = { "pessoa", "raio", "estrela", "visto", "caveira", "onibus", "i_chamar", "moeda" };

        void DrawMissions()
        {
            Shade(.8f);
            Text(new Rect(0, 50, Width, 120), T("missions"), title);
            Text(new Rect(80, 165, Width - 160, 100), T("missions_info"), small, Soft);

            var chest = new Rect(60, 300, Width - 120, 300);
            GUI.Box(chest, GUIContent.none, panel);
            Icon(new Rect(chest.x + 35, chest.y + 55, 180, 180), "bau");
            Text(new Rect(chest.x + 240, chest.y + 20, 680, 80), T("chest"), new GUIStyle(number) { alignment = TextAnchor.MiddleLeft }, Orange);
            Text(new Rect(chest.x + 240, chest.y + 92, 680, 90), T("chest_info", Progress.ChestEvery, Progress.ChestCoins), new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Soft);
            Steps(new Rect(chest.x + 240, chest.y + 205, 640, 44), progress.ChestSteps);

            for (int i = 0; i < Progress.MissionSlots; i++)
            {
                var mission = progress.MissionAt(i);
                int done = progress.MissionDone(i);
                var card = new Rect(60, 640 + i * 262, Width - 120, 240);
                GUI.Box(card, GUIContent.none, panel);
                Icon(Around(new Vector2(card.x + 115, card.center.y), 150), "disco", new Color(.10f, .12f, .15f));
                Icon(Around(new Vector2(card.x + 115, card.center.y), 96), MissionIcons[(int)mission.Kind], mission.Kind == MissionKind.RunOver ? Danger : Color.white);
                Text(new Rect(card.x + 215, card.y + 18, 510, 110), T("m" + (int)mission.Kind, mission.Goal), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft });
                Bar(new Rect(card.x + 220, card.y + 160, 500, 30), done / (float)mission.Goal, Orange);
                Text(new Rect(card.x + 220, card.y + 150, 500, 50), done + " / " + mission.Goal, small);
                Icon(new Rect(card.xMax - 215, card.center.y - 38, 76, 76), "moeda");
                Text(new Rect(card.xMax - 130, card.center.y - 38, 120, 80), "+" + mission.Coins, new GUIStyle(number) { alignment = TextAnchor.MiddleLeft }, new Color(1, .85f, .35f));
            }
            if (Button(new Rect(90, height - 175, 380, 130), T("back"))) { screen = Screens.Menu; return; }
            if (Button(new Rect(500, height - 175, 490, 130), T("play"), action)) PlayOn();
        }

        /// <summary>Um traço por fase que falta para o baú.</summary>
        void Steps(Rect r, int done)
        {
            float w = r.width / Progress.ChestEvery;
            for (int i = 0; i < Progress.ChestEvery; i++)
                Icon(new Rect(r.x + i * w + 4, r.y, w - 8, r.height), null, i < done ? new Color(1, .62f, .18f) : new Color(.19f, .22f, .26f));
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
            DrawAlert();
            DrawMarks();
            DrawPopups();

            // Faixa escura atrás do painel do alto.
            Icon(new Rect(-left, -top, Screen.width / scale, top + (level.HordeLimit > 0 ? 235 : 150)), null, new Color(.04f, .05f, .06f, .82f));
            if (Button(new Rect(30, 30, 170, 90), T(mode == Mode.Campaign ? "menu" : "back"))) { Leave(); return; }
            if (Button(new Rect(210, 30, 90, 90), "")) { Retry(); return; }
            Icon(new Rect(223, 43, 64, 64), "i_reiniciar");
            Text(new Rect(310, 22, 460, 75), GameName, new GUIStyle(title) { fontSize = 74 });
            string line = T("queue", game.QueueLength - game.Boarded);
            Text(new Rect(level.Hard ? 540 : 310, 92, level.Hard ? 230 : 460, 40), line, tiny, Soft);
            if (level.Hard) Text(new Rect(330, 92, 200, 40), T("hard"), tiny, Danger);
            if (mode == Mode.Campaign) DrawCoins(new Rect(790, 33, 260, 84));
            if (level.HordeLimit > 0) DrawDanger(new Rect(120, 172, Width - 240, 30));
            DrawStatus(level.HordeLimit > 0 ? 250 : 165);

            if (!finished)
            {
                Icon(new Rect(-left, height - 290, Screen.width / scale, 320 + top), null, new Color(.04f, .05f, .06f, .82f));
                Text(new Rect(30, height - 288, Width - 60, 90), T(message, messageArg), small,
                    message == "blocked" || message.StartsWith("waited") || message == "alarm_rang" || message == "path_blocked" ? new Color(1, .6f, .35f)
                    : message.StartsWith("hint_") || message == "guide_on" ? new Color(1, .86f, .35f)
                    : message == "path_free" || message == "combo_on" || message == "muffled" || message == "shielded" || message.StartsWith("used") ? new Color(.6f, 1, .65f) : Color.white);
                if (mode == Mode.Campaign) DrawButtons(height - 190);
                else Text(new Rect(60, height - 180, Width - 120, 130), T(mode == Mode.Special ? "m_safe" : "no_helps"), small, Soft);
            }
            if (tutorial != null) DrawTutorial();
            else if (finished && game.Status == GameStatus.Won) { if (mode == Mode.Campaign) DrawVictory(); else DrawOutsideVictory(); }
            else if (finished) DrawGameOver();

            // O que sobrou do toque é para o estacionamento.
            var e = Event.current;
            if (!GUI.enabled || tutorial != null || finished) { held = -1; return; }
            if (e.type == EventType.MouseDown && e.button == 0 && e.mousePosition.y > 150 && e.mousePosition.y < height - 290)
            {
                var p = new Vector2((e.mousePosition.x + left) * scale, Screen.height - (e.mousePosition.y + top) * scale);
                held = world.Pick(p);
                heldAt = Time.unscaledTime;
                heldFrom = e.mousePosition;
                e.Use();
            }
            else if (held >= 0 && e.rawType == EventType.MouseUp)
            {
                int car = held;
                bool looking = Looking;
                held = -1;
                // Segurar só mostra o caminho; arrastar para fora desiste do toque.
                if (looking) message = "tap_hint";
                else if (Vector2.Distance(e.mousePosition, heldFrom) < 110) Tap(level.Cars[car]);
                if (e.type == EventType.MouseUp) e.Use();
            }
        }

        /// <summary>O dedo está parado sobre um carro há tempo bastante para ser uma consulta, não um toque.</summary>
        bool Looking => held >= 0 && Time.unscaledTime > heldAt + .38f;

        /// <summary>Pontos do carro até a saída, ou até quem está no caminho.</summary>
        void DrawPath()
        {
            if (!Looking || game.HasLeft(held)) return;
            bool free = game.IsExitClear(held);
            message = free ? game.IsLocked(held) ? "locked" : "path_free" : "path_blocked";
            var color = free ? new Color(.45f, 1, .55f) : new Color(1, .42f, .28f);
            float run = Time.unscaledTime * 2.5f % 1;
            Icon(Around(Point(world.CarTop(held)), 150), "anel", Color.white);
            var path = world.Path(held);
            for (int i = 0; i < path.Count; i++)
            {
                var at = Point(path[i]);
                Icon(Around(at, 46), "disco", new Color(0, 0, 0, .75f));
                Icon(Around(at, 34 + 6 * Mathf.Abs(run - i / (float)path.Count)), "disco", color);
            }
            if (!free && game.Blocker(held) is int other && other >= 0) Icon(Around(Point(world.CarTop(other)), 130 + 12 * Mathf.Sin(Time.unscaledTime * 8)), "onda", color);
        }

        /// <summary>A borda da tela pulsa em vermelho quando faltam um ou dois barulhos para o ataque.</summary>
        void DrawAlert()
        {
            int alert = world.Attacking && !finished ? 2 : world.Alert;
            if (alert == 0 || Event.current.type != EventType.Repaint) return;
            float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * (alert == 2 ? 7 : 4.5f));
            var screen = new Rect(-left, -top, Screen.width / scale, Screen.height / scale);
            Icon(screen, "vinheta", new Color(.95f, .04f, .02f, alert == 2 ? .72f + .28f * beat : .40f + .22f * beat));
            if (alert == 2) Icon(screen, null, new Color(.8f, 0, 0, .05f + .07f * beat));
        }

        /// <summary>Avisos logo abaixo do painel: perigo, trovão, barricada, combo e a apresentação do cenário.</summary>
        void DrawStatus(float y)
        {
            float x = 30;
            if (world.Alert > 0 && !finished && !world.Attacking)
            {
                bool last = world.Alert == 2;
                float beat = Mathf.Abs(Mathf.Sin(Time.unscaledTime * (last ? 5 : 3)));
                var r = new Rect(60, y, Width - 120, 84);
                Slab(r, Color.Lerp(new Color(.45f, .03f, .02f, .95f), new Color(.85f, .08f, .05f, .97f), last ? beat : beat * .4f));
                Icon(new Rect(r.x + 14, r.y + 10, 64, 64), "caveira");
                Text(new Rect(r.x + 80, r.y, r.width - 90, r.height), T(last ? "warn_1" : "warn_2"), label);
                y += 96;
            }
            var level = game.Level;
            if (level.ThunderEvery > 0)
            {
                int wait = level.ThunderEvery - 1 - game.CarsLeft % level.ThunderEvery;
                bool now = game.Thunder;
                var color = now ? new Color(1, .9f, .25f) : Color.white;
                Pill(ref x, y, "raio", now ? T("thunder_now") : T("thunder_in", wait), color, now ? new Color(.42f, .32f, .02f, .95f) : new Color(.05f, .06f, .08f, .85f));
            }
            if (game.Shield > 0) Pill(ref x, y, "i_barricada", "x" + game.Shield, Color.white, new Color(.05f, .06f, .08f, .85f));
            // Os combos grandes comemoram aqui em cima, longe das próximas jogadas.
            if (!finished && game.Combo >= 2) Pill(ref x, y, "raio", "x" + game.Combo, new Color(1, .8f, .3f), new Color(.05f, .06f, .08f, .85f));
            if (pot > 0 && mode == Mode.Campaign)
            {
                float right = Width - 200;
                Pill(ref right, y, "moeda", "+" + pot, new Color(1, .85f, .3f), new Color(.05f, .06f, .08f, .85f));
            }
            if (finished || tutorial != null) return;

            // Nome do lugar, a cada cenário novo, e o que a fase tem de especial.
            float t = Time.unscaledTime - bannerAt;
            string special = level.Mega ? T("mega") : level.Mix == Mix.Buses ? T("only_buses") : level.Mix == Mix.Small ? T("only_small") : null;
            bool arrival = mode == Mode.Campaign && (levelNumber - 1) % LevelGenerator.LevelsPerTheme == 0;
            if (t > 2.8f || (!arrival && special == null)) return;
            float fade = Mathf.Clamp01(t * 4) * Mathf.Clamp01((2.8f - t) * 2);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, fade);
            float mid = height * .42f;
            Icon(new Rect(-left, mid - 110, Screen.width / scale, 220), null, new Color(.03f, .04f, .05f, .85f));
            Text(new Rect(0, mid - 95, Width, 120), arrival ? T("th" + LevelGenerator.Theme(levelNumber)) : GameName, new GUIStyle(title) { fontSize = 88 }, Orange);
            Text(new Rect(0, mid + 25, Width, 60), special ?? GameName, label);
            GUI.color = old;
        }

        /// <summary>Faixa de cantos redondos em qualquer proporção, montada com os cantos do disco "cheio".</summary>
        void Slab(Rect r, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, Mathf.Min(30, r.height / 2, r.width / 2));
        }

        void Pill(ref float x, float y, string icon, string text, Color color, Color back)
        {
            float w = 92 + text.Length * 21;
            Slab(new Rect(x, y, w, 66), back);
            Icon(new Rect(x + 8, y + 6, 54, 54), icon, color);
            Text(new Rect(x + 60, y, w - 66, 66), text, label, color);
            x += w + 14;
        }

        void DrawPopups()
        {
            float now = Time.unscaledTime;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                float t = (now - p.Start) / 1.35f;
                if (t > 1) { popups.RemoveAt(i); continue; }
                if (p.Combo >= 8) { DrawMilestone(p, t); continue; }
                int level = Mathf.Min(p.Combo, 6);
                float pop = t < .12f ? Mathf.Lerp(.4f, 1.18f, t / .12f) : Mathf.Lerp(1.18f, 1, (t - .12f) * 6);
                var color = Color.Lerp(new Color(1, .95f, .6f), new Color(1, .42f, .08f), (level - 2) / 4f);
                color.a = Mathf.Clamp01((1 - t) * 3);
                var style = new GUIStyle(title) { fontSize = (int)((84 + level * 13) * pop), wordWrap = false };
                float y = height * .45f - t * 90;
                if (level > 2) Icon(Around(new Vector2(Width / 2, y + 10), 560 * pop), "brilho", new Color(1, .5f, .1f, .55f * color.a));
                Text(new Rect(0, y - 100, Width, 200), p.Text, style, color);
                if (level > 3) Text(new Rect(0, y + 60, Width, 90), "x" + p.Combo, new GUIStyle(title) { fontSize = 84 }, new Color(1, 1, 1, color.a));
            }
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                float t = (now - flights[i].Start) / .65f;
                if (t < 0) continue;
                if (t >= 1) { flights.RemoveAt(i); sfx.Play("conta"); continue; }
                var to = new Vector2(Width - 165, game.Level.HordeLimit > 0 ? 285 : 200);
                var at = Vector2.Lerp(flights[i].From, to, t * t) + Vector2.right * Mathf.Sin(t * Mathf.PI) * 130;
                Icon(Around(at, 64), "moeda");
            }
        }

        /// <summary>Faixa curta sob o painel, para não cobrir o estacionamento.</summary>
        void DrawMilestone(Popup p, float t)
        {
            float show = Mathf.Clamp01(t * 8) * Mathf.Clamp01((1 - t) * 4), y = (game.Level.HordeLimit > 0 ? 250 : 165) + 78;
            var color = p.Combo >= 15 ? new Color(1, .35f, .9f) : p.Combo >= 10 ? new Color(.45f, .9f, 1) : new Color(1, .6f, .15f);
            var r = new Rect(170, y, Width - 340, 92);
            Slab(r, new Color(.05f, .05f, .07f, .9f * show));
            color.a = show;
            Text(r, p.Text + "  x" + p.Combo, new GUIStyle(title) { fontSize = 66 }, color);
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
        static void Dot(Rect r, Color color)
        {
            GL.Color(color * GUI.color);
            GL.TexCoord2(0, 1); GL.Vertex3(r.x, r.y, 0);
            GL.TexCoord2(1, 1); GL.Vertex3(r.xMax, r.y, 0);
            GL.TexCoord2(1, 0); GL.Vertex3(r.xMax, r.yMax, 0);
            GL.TexCoord2(0, 0); GL.Vertex3(r.x, r.yMax, 0);
        }

        void DrawMarks()
        {
            if (Event.current.type != EventType.Repaint) return;
            var cars = game.Level.Cars;
            float time = Time.unscaledTime;
            // Todos os pontinhos num desenho só: um de cada vez, pesavam mais que os carros.
            Modelos.Dots.SetPass(0);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0);
            GL.MultMatrix(GUI.matrix);
            GL.Begin(GL.QUADS);
            foreach (var car in cars)
            {
                if (!game.IsLocked(car.Id)) continue;
                var color = PairColor(car.KeyCarId);
                Vector2 a = Point(world.CarTop(car.KeyCarId)), b = Point(world.CarTop(car.Id));
                float length = Vector2.Distance(a, b);
                for (float d = 50 + time * 40 % 34; d < length - 55; d += 34)
                {
                    var dot = Vector2.Lerp(a, b, d / length);
                    Dot(Around(dot, 19), new Color(0, 0, 0, .7f));
                    Dot(Around(dot, 13), color);
                }
            }
            GL.End();
            GL.PopMatrix();
            foreach (var car in cars)
            {
                if (game.HasLeft(car.Id)) continue;
                var at = Point(world.CarTop(car.Id));
                if (car.Id == game.Level.Ambulance) Icon(Around(at + Vector2.up * 34, 78), "cruz");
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
                if (game.HasAlarm(car.Id))
                {
                    // Pisca cada vez mais rápido conforme o alarme chega perto.
                    int left = car.AlarmAt - game.CarsLeft;
                    float blink = .5f + .5f * Mathf.Sin(time * (left <= 1 ? 14 : left <= 3 ? 7 : 3));
                    var pill = new Rect(at.x - 62, at.y - 66, 124, 58);
                    Slab(pill, Color.Lerp(new Color(.45f, .20f, .02f, .95f), new Color(.95f, .45f, .05f, .97f), blink));
                    Icon(new Rect(pill.x + 8, pill.y + 4, 50, 50), "alarme");
                    Text(new Rect(pill.x + 56, pill.y, 60, 58), left.ToString(), label);
                }
                if (game.HasZombie(car.Id))
                {
                    var pill = new Rect(at.x - 52, at.y + 8, 104, 52);
                    Slab(pill, new Color(.55f, .06f, .04f, .95f));
                    Icon(new Rect(pill.x + 6, pill.y + 5, 42, 42), "caveira");
                    Text(new Rect(pill.x + 46, pill.y, 54, 52), (car.ZombieUntil - game.CarsLeft).ToString(), label);
                }
            }
            DrawPath();
            DrawMissionMark();
            if (world.GateMark.HasValue) Tag(world.GateMark.Value, "portao", T("zombie_left", game.Level.GateUntil - game.CarsLeft));
            if (world.ClosedMark.HasValue) Tag(world.ClosedMark.Value, "portao", T("closed_left", game.Level.SlotOpensAt - game.CarsLeft));
            if (guideCar >= 0 && !game.HasLeft(guideCar)) Icon(Around(Point(world.CarTop(guideCar)), 170 + 16 * Mathf.Sin(time * 5)), "anel", new Color(1, .86f, .35f));
            if (pending >= 0) Icon(Around(Point(world.CarTop(pending)), 110 + 14 * Mathf.Sin(time * 8)), "onda", Orange);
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

        void Tag(Vector3 place, string icon, string text)
        {
            var at = Point(place);
            float w = 78 + text.Length * 15;
            at.x = Mathf.Clamp(at.x, w / 2 + 6, Width - w / 2 - 6);
            var r = new Rect(at.x - w / 2, at.y - 30, w, 60);
            Slab(r, new Color(.05f, .06f, .08f, .92f));
            Icon(new Rect(r.x + 8, r.y + 5, 50, 50), icon);
            Text(new Rect(r.x + 58, r.y, r.width - 64, r.height), text, tiny);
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
            // A vaga já é dele nas regras, mas o carro anterior ainda não saiu: guarda o toque.
            if (WouldPark(car.Id) && !world.BayFree)
            {
                pending = car.Id;
                message = "wait_spot";
                sfx.Play("clique");
                return;
            }
            pending = -1;
            guideCar = -1;
            int noise = game.Horde, blocker = game.Blocker(car.Id), combo = game.Combo;
            bool wasThunder = game.Thunder;
            var result = game.Tap(car.Id);
            if (result == TapResult.Ignored) return;
            if (mode == Mode.Campaign && (result == TapResult.Moved || result == TapResult.Blocked)) progress.MarkPlayed();

            bool horde = game.Level.HordeLimit > 0;
            message = game.LastAlarms.Count > 0 ? horde ? "alarm_rang" : "alarm_rang_safe"
                : game.LastMuffled ? "muffled"
                : game.LastShielded ? "shielded"
                : result == TapResult.Blocked ? horde ? "blocked" : "blocked_safe"
                : result == TapResult.NoSlot ? "no_slot"
                : result == TapResult.Locked ? "locked"
                : result == TapResult.Zombie ? "zombie"
                : result == TapResult.Gate ? "gate"
                : horde && game.Horde > noise ? combo > 1 ? "waited_combo" : "waited"
                : result == TapResult.Moved && combo > 1 && game.Combo == 0 ? "combo_lost"
                : result == TapResult.Moved && Advisor.Hint(game) is string hint ? hint
                : game.Combo >= 3 ? "combo_on"
                : "tap_hint";
            if (message.StartsWith("waited") && game.Status == GameStatus.Playing && FirstTime("tut_wait")) tutorial = "tut_wait";
            messageArg = message == "combo_on" ? game.Combo : (result == TapResult.Gate ? game.Level.GateUntil : car.ZombieUntil) - game.CarsLeft;
            if (wasThunder && (result == TapResult.Moved || game.LastMuffled)) world.Lightning();
            if (game.LastShielded) world.Push();
            if (result != TapResult.Moved)
            {
                world.Honk(car.Id, result == TapResult.Blocked && horde && !game.LastMuffled, result == TapResult.Blocked ? blocker : -1);
                sfx.Play(result == TapResult.Blocked ? "buzina" : result == TapResult.Zombie ? "zumbi" : result == TapResult.Gate ? "portao" : "clique");
                return;
            }
            if (holdsKey)
            {
                foreach (var other in game.Level.Cars)
                    if (other.KeyCarId == car.Id && !game.HasLeft(other.Id))
                        keys.Add(new KeyFlight { From = from, To = other.Id, Color = PairColor(car.Id), Start = Time.unscaledTime });
                if (message == "tap_hint" || message == "combo_on") message = "unlocked";
            }
            float arrive = world.Animate(car.Id);
            sfx.Play("motor");
            foreach (var id in game.LastAlarms) world.Alarm(id);
            if (game.Combo >= 2) celebration = (arrive + .15f, game.Combo, car.Id);
        }

        bool WouldPark(int id) => game.Status == GameStatus.Playing && !game.HasLeft(id) && !game.IsLocked(id) && !game.HasZombie(id)
            && !game.IsGated(id) && game.Slots.Count < game.OpenSlots && game.IsExitClear(id);

        void DrawButtons(float y)
        {
            const float w = 165, step = 173;
            Help(new Rect(25, y, w, 172), "undo", "i_desfazer", Progress.UndoPrice, game.CanUndo, Undo);
            Help(new Rect(25 + step, y, w, 172), "extra", "i_vaga", Progress.ExtraSlotPrice, !game.ExtraSlotUsed, ExtraSlot);
            Help(new Rect(25 + step * 2, y, w, 172), "call", "onibus", Progress.CallPrice, !game.CallUsed && game.Slots.Count > 0, Call);
            for (int i = 0; i < 3; i++)
            {
                var item = (Item)i;
                var r = new Rect(25 + step * (3 + i), y, w, 172);
                if (levelNumber < Progress.ItemFrom[i] && progress.Items(item) == 0)
                {
                    GUI.Box(r, GUIContent.none, button);
                    Icon(Around(r.center, 60), "cadeado", new Color(1, 1, 1, .3f));
                    continue;
                }
                Help(r, "item" + i, i == 0 ? "i_sinalizador" : i == 1 ? "i_barricada" : "i_extintor", Progress.ItemPrices[i],
                    game.CanUse(item), () => UseItem(item), progress.Items(item));
            }
        }

        bool UseItem(Item item)
        {
            if (!game.Use(item)) return false;
            world.UseItem(item);
            return true;
        }

        bool Undo()
        {
            if (!game.Undo()) return false;
            ClearPlay();
            pot = game.ComboCoins;
            world.Reset(game);
            return true;
        }

        bool ExtraSlot()
        {
            if (!game.AddExtraSlot()) return false;
            pending = -1;
            world.Reset(game);
            return true;
        }

        bool Call()
        {
            if (!game.CallSurvivors()) return false;
            pending = -1;
            world.Animate(-1);
            return true;
        }

        /// <summary>Usa o que está guardado, ou paga com moedas; sem moedas suficientes, oferece um anúncio. owned -1: não se guarda.</summary>
        void Help(Rect rect, string key, string icon, int price, bool available, Func<bool> use, int owned = -1)
        {
            bool canPay = progress.Coins >= price, old = GUI.enabled;
            available &= finished || game.Status == GameStatus.Playing;
            GUI.enabled = old && available && tutorial == null;
            bool pressed = GUI.Button(rect, "", button);
            var fade = GUI.color;
            if (!available) GUI.color = new Color(1, 1, 1, .35f);
            Icon(new Rect(rect.center.x - 38, rect.y + 6, 76, 76), icon);
            Text(new Rect(rect.x - 4, rect.y + 80, rect.width + 8, 44), T(key), new GUIStyle(tiny) { fontSize = 31, wordWrap = false });
            if (owned > 0)
            {
                Slab(new Rect(rect.center.x - 38, rect.y + 125, 76, 40), new Color(.12f, .48f, .22f, .95f));
                Text(new Rect(rect.center.x - 38, rect.y + 123, 76, 42), "x" + owned, tiny);
            }
            else
            {
                float x = rect.center.x - 52;
                Icon(new Rect(x, rect.y + 126, 36, 36), canPay ? "moeda" : "play", canPay ? Color.white : Orange);
                Text(new Rect(x + 40, rect.y + 122, 90, 44), canPay ? price.ToString() : T("watch"), new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft, fontSize = 30, wordWrap = false });
            }
            GUI.color = fade;
            GUI.enabled = old;
            if (!pressed) return;

            sfx.Play("clique");
            void Done()
            {
                bool item = key.StartsWith("item");
                message = item ? "used" + key.Substring(4) : "tap_hint";
                messageArg = game.Shield;
                finished = false;
                lastStatus = GameStatus.Playing;
            }
            if (owned > 0)
            {
                if (use()) { progress.TakeItem((Item)(key[4] - '0')); Done(); PlayerPrefs.Save(); }
            }
            else if (canPay)
            {
                if (use()) { progress.Spend(price); sfx.Play("moeda"); Done(); PlayerPrefs.Save(); }
            }
            else if (!ads.Show(() => { if (use()) Done(); })) message = "no_ad";
        }

        float Appear(float delay) => Mathf.Clamp01((Time.unscaledTime - finishedAt - delay) / .25f);

        void DrawGameOver()
        {
            bool jam = game.Status == GameStatus.LostJam, campaign = mode == Mode.Campaign;
            bool mercy = campaign && Balance.OffersMercy(levelNumber, progress.Losses(levelNumber));
            bool tips = campaign && Balance.OffersGuide(levelNumber, progress.Losses(levelNumber)), offer = mercy || tips;
            // O carro só ajuda a entender uma lotação; no barulho, o que ensina é a causa.
            bool example = campaign && jam && loss.BetterCar >= 0;
            Shade(.55f * Appear(0));
            float helps = campaign ? 190 : 0, size = 690 + helps + (offer ? 190 : 0) + (example ? 90 : 0);
            var box = new Rect(60, height - size - 40, Width - 120, size);
            GUI.Box(box, GUIContent.none, panel);
            Icon(Around(new Vector2(Width / 2, box.y + 5), 170), "disco", new Color(.06f, .07f, .08f));
            Icon(Around(new Vector2(Width / 2, box.y), 130), "caveira", Danger);
            Text(new Rect(box.x, box.y + 78, box.width, 110), T(jam ? "lost_jam" : "lost_horde"), new GUIStyle(title) { fontSize = 96 }, Danger);
            Text(new Rect(box.x + 40, box.y + 186, box.width - 80, 60), T("escaped", loss.Escaped, loss.Missing), label);

            // O que causou e uma dica tirada desta partida.
            Text(new Rect(box.x + 50, box.y + 252, box.width - 100, 96), T("why" + (int)loss.Cause), small, Soft);
            float y = box.y + 356;
            var tip = new Rect(box.x + 40, y, box.width - 80, example ? 178 : 96);
            Slab(tip, new Color(.30f, .20f, .05f, .8f));
            string text = T("tip" + (int)loss.Cause);
            if (example)
            {
                var car = game.Level.Cars[loss.BetterCar];
                text += "\n" + T("better", loss.BetterMove, T("v" + car.Capacity), T("color" + car.Color));
            }
            Text(new Rect(tip.x + 20, tip.y, tip.width - 40, tip.height), text, small, new Color(1, .9f, .65f));
            y = tip.yMax + 18;

            if (campaign)
            {
                if (jam)
                {
                    Help(new Rect(box.x + 45, y, 280, 172), "undo", "i_desfazer", Progress.UndoPrice, game.CanUndo, Undo);
                    Help(new Rect(box.x + 340, y, 280, 172), "extra", "i_vaga", Progress.ExtraSlotPrice, !game.ExtraSlotUsed, ExtraSlot);
                    Help(new Rect(box.x + 635, y, 280, 172), "call", "onibus", Progress.CallPrice, !game.CallUsed && game.Slots.Count > 0, Call);
                }
                else Help(new Rect(Width / 2 - 170, y, 340, 172), "undo", "i_desfazer", Progress.UndoPrice, game.CanUndo, Undo);
                if (!finished) return;
            }
            if (offer)
            {
                Text(new Rect(box.x + 40, box.yMax - 372, box.width - 80, 184), mercy ? T("mercy") : T("guide", Balance.GuideTips), small, new Color(.6f, 1, .65f));
                // Recusar a dica não apaga as derrotas: na próxima, a vaga ainda pode ser oferecida.
                if (Button(new Rect(box.x + 45, box.yMax - 180, 330, 140), T("mercy_no"))) { if (mercy) progress.ClearLosses(); Retry(); return; }
                if (Button(new Rect(box.x + 395, box.yMax - 180, 520, 140), mercy ? T("mercy_yes", game.Level.Slots + Balance.MercySlots) : T("guide_yes"), new GUIStyle(action) { fontSize = 54 }))
                {
                    // Vale só para esta tentativa, sem gastar nada; por ser uma ajuda, não conta para o ranking.
                    if (mercy) progress.ClearLosses();
                    Retry();
                    if (mercy) ExtraSlot(); else guideLeft = Balance.GuideTips;
                }
                return;
            }
            if (Button(new Rect(box.x + 45, box.yMax - 180, 300, 140), T(campaign ? "menu" : "back"))) { Leave(); return; }
            if (Button(new Rect(box.x + 365, box.yMax - 180, 550, 140), T("retry"), action)) Retry();
        }

        void DrawVictory()
        {
            Shade(.45f * Appear(0));
            // Novidades da vitória, uma por linha; o tamanho do quadro acompanha.
            var news = new List<(string icon, string text, Color color)>();
            Color good = new Color(1, .72f, .3f);
            if (reward.Item >= 0) news.Add((ItemIcons[reward.Item], T(reward.Supply ? "supply" : "got_item", T("item" + reward.Item)), good));
            if (reward.Missions != null)
                foreach (var m in reward.Missions) news.Add(("alvo", T("mission_done", T("m" + (int)m.Kind, m.Goal), m.Coins), good));
            if (reward.RefugeReady) news.Add(("caixa", T("city_ready"), good));
            if (reward.Chest) news.Add(("bau", reward.ChestItem >= 0 ? T("chest_open_item", reward.ChestCoins, T("item" + reward.ChestItem)) : T("chest_open", reward.ChestCoins), good));
            bool building = reward.Building >= 0, more = levelNumber < LevelGenerator.LevelCount, opened = !building && openedMark != null;
            if (reward.ComboRecord) news.Insert(0, ("raio", T("combo_record", game.BestCombo), good));
            if (!reward.FirstWin)
            {
                // Repetição: o que rendeu agora e o que só anda com fases novas.
                news.Add(("moeda", T("replay_note"), Soft));
                news.Add(("i_barricada", T("replay_new"), Soft));
            }
            if (!reward.Chest && more && reward.FirstWin)
            {
                int left = Progress.ChestEvery - progress.ChestSteps;
                news.Add(("bau", left == 1 ? T("chest_left1") : T("chest_left", left), Soft));
            }
            if (encorePaid > 0) news.Insert(0, ("trofeu", T("enc_won", encorePaid), good));
            foreach (var n in cityLines) news.Add((n.icon, n.text, n.loud ? good : Soft));
            if (!building && reward.FirstWin && progress.BuiltCount < Progress.Buildings.Length)
                news.Add(("i_barricada", T("build_left", Progress.Buildings[progress.BuiltCount] - progress.Rescued, T("b" + progress.BuiltCount)), Soft));

            int stars = game.Stars;
            const float line = 66;
            float rest = (reward.Total > 0 ? 1010 : 898) + (building || opened ? 250 : 0) + (reward.StreakBonus > 0 ? 45 : 0) + (stars < 3 ? 134 : 14) + (Online ? 108 : 0);
            // Numa tela baixa, os lembretes cedem o lugar para as novidades.
            while (news.Count > 1 && rest + news.Count * line > height - 20)
            {
                int drop = news.FindLastIndex(n => n.color == Soft);
                news.RemoveAt(drop < 0 ? news.Count - 1 : drop);
            }
            float size = rest + news.Count * line;
            var box = new Rect(60, Mathf.Max(14, (height - size) / 2), Width - 120, size);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x, box.y + 25, box.width, 120), T(narrow ? "won_close" : "won"), new GUIStyle(title) { fontSize = 104 }, narrow ? Orange : Color.white);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < stars;
                float pop = on ? Appear(.3f + i * .3f) : 1;
                var at = new Vector2(Width / 2 + (i - 1) * 200, box.y + 250 - (i == 1 ? 18 : 0));
                Icon(Around(at, 180), "estrela_vazia");
                if (!on || pop <= 0) continue;
                Icon(Around(at, 420 * pop), "brilho", new Color(1, .75f, .2f, .8f * (1 - pop)));
                Icon(Around(at, 180 * (1.6f - .6f * pop)), "estrela", new Color(1, 1, 1, pop));
            }

            float y = box.y + 370;
            Row(box, ref y, .5f, "pessoa", T("r_people"), game.QueueLength + "/" + game.QueueLength, Color.white);
            Row(box, ref y, .65f, "onibus", T("r_cars"), game.Level.Cars.Length.ToString(), Color.white);
            Row(box, ref y, .8f, "alarme", T("r_noise", game.Level.Par), game.Horde.ToString(), stars == 3 ? new Color(.55f, 1, .6f) : new Color(1, .5f, .3f));
            Row(box, ref y, .95f, "raio", T("r_combo_best", progress.BestCombo), "x" + game.BestCombo, game.BestCombo >= 3 ? new Color(1, .8f, .3f) : Color.white);

            // Por que faltou estrela.
            if (stars < 3)
            {
                string tip = game.HonkNoise > 0 ? "tip_honk" : game.AlarmNoiseMade > 0 ? "tip_alarm" : "tip_wait";
                Slab(new Rect(box.x + 40, y + 6, box.width - 80, 118), new Color(.30f, .20f, .05f, .8f));
                Text(new Rect(box.x + 60, y + 6, box.width - 120, 118), T(tip), small, new Color(1, .9f, .65f));
                y += 134;
            }
            else y += 14;

            if (reward.Total > 0)
            {
                Icon(new Rect(Width / 2 - 125, y, 100, 100), "moeda");
                Text(new Rect(Width / 2 - 10, y, 300, 104), "+" + counted, new GUIStyle(title) { alignment = TextAnchor.MiddleLeft, fontSize = 104 }, new Color(1, .85f, .35f));
            }
            if (reward.Total > 0) y += 112;
            if (reward.StreakBonus > 0) { Text(new Rect(box.x, y - 6, box.width, 45), T("streak_bonus", reward.StreakBonus), tiny, Soft); y += 45; }
            for (int i = 0; i < news.Count; i++, y += line)
            {
                float show = Appear(1.3f + i * .2f);
                Icon(new Rect(box.x + 45, y + 4, 56, 56), news[i].icon, new Color(1, 1, 1, show));
                var color = news[i].color;
                color.a = show;
                Text(new Rect(box.x + 118, y, box.width - 150, 62), news[i].text, new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, color);
            }
            if (building)
            {
                GUI.DrawTexture(new Rect(box.x + 50, y + 10, 220, 220), Modelos.Texture("Refugio/r" + reward.Building), ScaleMode.ScaleToFit);
                Text(new Rect(box.x + 285, y + 2, box.width - 310, 50), T("fresh", T("b" + reward.Building)), label, Orange);
                Text(new Rect(box.x + 285, y + 50, box.width - 310, 84), Purpose(reward.Building), tiny);
                if (Button(new Rect(box.x + 300, y + 136, 480, 95), T("see_refuge"))) { OpenRefuge(); return; }
            }

            if (opened)
            {
                MapPicture(new Rect(box.x + 50, y + 10, 220, 220), Regions.Of(openedMark), true);
                Text(new Rect(box.x + 285, y + 2, box.width - 310, 50), T("win_mark", T("mk" + openedMark.No)), label, Orange);
                Text(new Rect(box.x + 285, y + 50, box.width - 310, 84), Gives(openedMark), tiny);
                if (Button(new Rect(box.x + 300, y + 136, 480, 95), T(openedMark.No == 2 || openedMark.No == 46 ? "see_square" : "see_city"))) { OpenDistrict(Regions.Of(openedMark)); return; }
            }

            if (Online && Button(new Rect(box.x + 270, box.yMax - 268, 420, 86), T("challenge"))) { ChallengeFromVictory(); return; }
            if (Button(new Rect(box.x + 45, box.yMax - 165, 330, 130), T("replay"))) { Retry(); return; }
            if (Button(new Rect(box.x + 395, box.yMax - 165, 520, 130), T(more ? "next" : "after_next"), action))
            {
                if (more) { metrics.Count("next"); Dados.Event("proxima:" + DataLevel); Load(levelNumber + 1); }
                else { OpenMenu(); screen = Screens.After; }
            }
        }

        static readonly string[] ItemIcons = { "i_sinalizador", "i_barricada", "i_extintor" };

        void Row(Rect box, ref float y, float delay, string icon, string name, string value, Color color)
        {
            float show = Appear(delay);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, show);
            float x = box.x + 60 - (1 - show) * 60;
            Icon(new Rect(x, y + 5, 50, 50), icon, Soft);
            Text(new Rect(x + 70, y, 640, 60), name, new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, Soft);
            Text(new Rect(box.xMax - 290, y, 230, 60), value, new GUIStyle(number) { alignment = TextAnchor.MiddleRight }, color);
            GUI.color = old;
            y += 68;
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
                : tutorial == "tut_item0" ? new[] { "i_sinalizador" }
                : tutorial == "tut_item1" ? new[] { "i_barricada" }
                : tutorial == "tut_item2" ? new[] { "i_extintor" }
                : tutorial == "tut_combo" ? new[] { "estrela", "estrela", "estrela" }
                : tutorial == "tut_alarm" ? new[] { "alarme" }
                : tutorial == "tut_gate" || tutorial == "tut_closed" ? new[] { "portao" }
                : tutorial == "tut_thunder" ? new[] { "raio" }
                : tutorial == "tut_special" ? new[] { "cruz" }
                : tutorial.StartsWith("call") ? new[] { "coracao", "estrela", "losango" }
                : new[] { "seta" };
            for (int i = 0; i < icons.Length; i++)
            {
                var r = Around(new Vector2(Width / 2 + (i - (icons.Length - 1) / 2f) * 125, box.y + 90), 110);
                var color = icons[i] == "caveira" ? Danger : tutorial == "tut_lock" && i != 1 ? PairColors[0] : Color.white;
                Icon(r, icons[i], color);
            }
            bool call = tutorial.StartsWith("call");
            if (call) Text(new Rect(box.x + 20, box.y + 145, box.width - 40, 80), T(tutorial.Substring(0, tutorial.IndexOf('_'))), new GUIStyle(title) { fontSize = 64 }, Orange);
            Text(new Rect(box.x + 50, box.y + (call ? 225 : 160), box.width - 100, call ? 230 : 290), T(tutorial, GameState.BarricadeShield), label);
            if (Button(new Rect(Width / 2 - 210, box.yMax - 140, 420, 110), T("ok"), action))
            {
                tutorial = tutorials.Count > 0 ? tutorials.Dequeue() : null;
                bannerAt = Time.unscaledTime;
            }
        }
    }
}
