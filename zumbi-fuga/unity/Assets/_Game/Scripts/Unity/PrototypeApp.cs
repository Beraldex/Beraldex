using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Tela provisória desenhada por código (IMGUI): basta apertar Play em qualquer cena.
    /// Será trocada por sprites e interface de verdade.
    /// </summary>
    public sealed class PrototypeApp : MonoBehaviour
    {
        const float Width = 1080f;

        static readonly Color[] Colors =
        {
            new Color(0.90f, 0.25f, 0.22f), new Color(0.20f, 0.55f, 0.95f), new Color(0.25f, 0.75f, 0.35f),
            new Color(0.95f, 0.75f, 0.15f), new Color(0.65f, 0.35f, 0.85f), new Color(0.95f, 0.50f, 0.15f)
        };
        static readonly string[] Symbols = { "●", "■", "★", "◆", "✚", "♣" }; // para daltônicos
        static readonly string[] Arrows = { "↑", "→", "↓", "←" };

        GameState game;
        Language language;
        int levelNumber;
        string message = "tap_hint";
        GUIStyle label, button, car;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => DontDestroyOnLoad(new GameObject("FugaLotada", typeof(PrototypeApp)));

        void Awake()
        {
            Application.targetFrameRate = 60;
            var device = Application.systemLanguage == SystemLanguage.Portuguese ? Language.PtBr
                : Application.systemLanguage == SystemLanguage.Spanish ? Language.Es
                : Language.En;
            language = (Language)PlayerPrefs.GetInt("language", (int)device);
            Load(PlayerPrefs.GetInt("level", 1));
        }

        void Load(int number)
        {
            levelNumber = Mathf.Clamp(number, 1, LevelGenerator.LevelCount);
            game = new GameState(LevelGenerator.Generate(levelNumber));
            message = "tap_hint";
            PlayerPrefs.SetInt("level", levelNumber);
            PlayerPrefs.Save();
        }

        string T(string key, params object[] args) => Texts.Get(language, key, args);

        void OnGUI()
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
                label.normal.textColor = Color.white;
                button = new GUIStyle(GUI.skin.button) { fontSize = 36 };
                car = new GUIStyle(button) { fontSize = 40, fontStyle = FontStyle.Bold };
            }

            // Tela virtual em retrato, centralizada, que cabe também em telas mais largas.
            float scale = Mathf.Min(Screen.width / Width, Screen.height / 1920f);
            float height = Screen.height / scale;
            float offset = (Screen.width / scale - Width) / 2f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)) * Matrix4x4.Translate(new Vector3(offset, 0, 0));
            var level = game.Level;

            GUI.Label(new Rect(30, 60, 300, 70), T("level", levelNumber), label);
            GUI.Label(new Rect(330, 60, 360, 70),
                level.HordeLimit == 0 ? T("no_horde") : T("horde", game.Horde, level.HordeLimit), label);
            DrawLanguageButtons();

            GUI.Label(new Rect(0, 150, Width, 60), T("queue", level.Queue.Length - game.Boarded), label);
            for (int i = 0; i < 14 && game.Boarded + i < level.Queue.Length; i++)
                Box(new Rect(36 + i * 72, 220, 66, 66), level.Queue[game.Boarded + i], Symbols[level.Queue[game.Boarded + i]]);

            float slotWidth = (Width - 60) / game.SlotCount;
            for (int i = 0; i < game.SlotCount; i++)
            {
                var rect = new Rect(30 + i * slotWidth + 6, 320, slotWidth - 12, 150);
                if (i >= game.Slots.Count) { GUI.Box(rect, ""); continue; }
                var parked = game.Slots[i];
                var c = level.Cars[parked.CarId];
                Box(rect, c.Color, $"{Symbols[c.Color]}\n{parked.Filled}/{c.Capacity}");
            }

            GUI.Label(new Rect(0, 490, Width, 70), T(StatusKey()), label);
            DrawBoard(new Rect(30, 580, Width - 60, height - 580 - 220));
            DrawButtons(height - 180);
        }

        string StatusKey()
        {
            switch (game.Status)
            {
                case GameStatus.Won: return "won";
                case GameStatus.LostJam: return "lost_jam";
                case GameStatus.LostHorde: return "lost_horde";
                default: return message;
            }
        }

        void DrawBoard(Rect area)
        {
            var level = game.Level;
            float cell = Mathf.Min(area.width / level.Width, area.height / level.Height);
            float x0 = area.x + (area.width - cell * level.Width) / 2f;
            GUI.Box(new Rect(x0, area.y, cell * level.Width, cell * level.Height), "");

            foreach (var c in level.Cars)
            {
                if (game.HasLeft(c.Id)) continue;
                float minX = float.MaxValue, minY = float.MaxValue, maxX = 0, maxY = 0;
                foreach (var p in c.Cells())
                {
                    minX = Mathf.Min(minX, p.X); minY = Mathf.Min(minY, p.Y);
                    maxX = Mathf.Max(maxX, p.X); maxY = Mathf.Max(maxY, p.Y);
                }
                var rect = new Rect(x0 + minX * cell + 4, area.y + minY * cell + 4,
                    (maxX - minX + 1) * cell - 8, (maxY - minY + 1) * cell - 8);
                if (Box(rect, c.Color, $"{Arrows[(int)c.Facing]} {Symbols[c.Color]} {c.Capacity}"))
                {
                    var result = game.Tap(c.Id);
                    message = result == TapResult.Blocked ? "blocked"
                        : result == TapResult.NoSlot ? "no_slot" : "tap_hint";
                }
            }
        }

        void DrawButtons(float y)
        {
            if (game.Status == GameStatus.Won)
            {
                if (levelNumber < LevelGenerator.LevelCount && GUI.Button(new Rect(290, y, 500, 120), T("next"), button))
                    Load(levelNumber + 1);
                else if (levelNumber == LevelGenerator.LevelCount && GUI.Button(new Rect(290, y, 500, 120), T("restart"), button))
                    Load(1);
                return;
            }

            // Protótipo: as ajudas são livres. Depois, serão liberadas por anúncio opcional.
            GUI.enabled = game.CanUndo;
            if (GUI.Button(new Rect(30, y, 330, 120), T("undo"), button)) { game.Undo(); message = "tap_hint"; }
            GUI.enabled = !game.ExtraSlotUsed;
            if (GUI.Button(new Rect(375, y, 330, 120), T("extra"), button)) game.AddExtraSlot();
            GUI.enabled = true;
            if (GUI.Button(new Rect(720, y, 330, 120), T("restart"), button)) Load(levelNumber);
        }

        void DrawLanguageButtons()
        {
            string[] names = { "EN", "PT", "ES" };
            for (int i = 0; i < names.Length; i++)
            {
                GUI.enabled = i != (int)language;
                if (GUI.Button(new Rect(720 + i * 112, 55, 104, 80), names[i], button))
                {
                    language = (Language)i;
                    PlayerPrefs.SetInt("language", i);
                }
            }
            GUI.enabled = true;
        }

        bool Box(Rect rect, int color, string text)
        {
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = Colors[color];
            bool clicked = GUI.Button(rect, text, car);
            GUI.backgroundColor = previous;
            return clicked;
        }
    }
}
