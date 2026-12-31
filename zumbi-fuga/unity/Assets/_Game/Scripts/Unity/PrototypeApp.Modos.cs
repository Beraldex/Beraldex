using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Partidas fora da campanha e a história do refúgio. Nada aqui dá moedas, itens ou fases, a não ser o prêmio único da missão.</summary>
    public sealed partial class PrototypeApp
    {
        enum Mode { Campaign, Weekly, Challenge, Practice, Special }
        Mode mode;
        Board board;       // o tabuleiro fora da campanha
        int boardIndex, boardWeek;

        string GameName => mode == Mode.Campaign ? T("level", levelNumber) : mode == Mode.Weekly ? T("board", boardIndex + 1)
            : T(mode == Mode.Challenge ? "duel" : mode == Mode.Practice ? "practice" : "special_short");

        void Play(Board board, Mode kind)
        {
            this.board = board;
            CloseRefuge();
            Begin(board.Build(), kind);
        }

        void StartSpecial() { CloseRefuge(); Begin(SpecialMission.Ambulance(), Mode.Special); }

        void Retry()
        {
            metrics.Count("retry");
            Dados.Event($"denovo:{DataLevel}:{DataPoint}");
            if (mode == Mode.Campaign) Load(levelNumber);
            else if (mode == Mode.Special) StartSpecial();
            else Play(board, mode);
        }

        /// <summary>Sai da partida para o lugar de onde ela veio.</summary>
        void Leave()
        {
            if (mode == Mode.Campaign && !(finished && game.Status == GameStatus.Won) && game.Moves.Count > 0) metrics.Quit(levelNumber);
            if (game.Status != GameStatus.Won) Dados.Event($"saiu:{DataLevel}:{DataPoint}:{game.Moves.Count}toques");
            var from = mode;
            mode = Mode.Campaign;
            OpenMenu();
            if (from == Mode.Weekly) OpenWeek();
            else if (from == Mode.Challenge) OpenDuel(duelCode);
            else if (from == Mode.Special) OpenRefuge();
        }

        /// <summary>Explica o que o tabuleiro tem e o jogador ainda não viu na campanha.</summary>
        IEnumerable<string> TutorialsOutside(Level level)
        {
            if (mode == Mode.Special) { if (FirstTime("tut_special")) yield return "tut_special"; yield break; }
            bool Has(System.Predicate<Car> test) => System.Array.Exists(level.Cars, test);
            var needs = new (bool here, int from, string key)[]
            {
                (level.HordeLimit > 0, 4, "tut_horde"), (level.HiddenQueue, LevelGenerator.HiddenFrom, "tut_hidden"),
                (Has(c => c.KeyCarId >= 0), LevelGenerator.LockFrom, "tut_lock"), (Has(c => c.ZombieUntil > 0), LevelGenerator.ZombieFrom, "tut_zombie"),
                (Has(c => c.Mystery), LevelGenerator.MysteryFrom, "tut_mystery")
            };
            foreach (var n in needs)
                if (n.here && progress.Unlocked <= n.from && FirstTime(n.key)) yield return n.key;
            foreach (var key in Novelties(level)) yield return key;
        }

        void WonOutside()
        {
            result = Json0;
            resultError = null;
            if (mode == Mode.Special) { counted = 0; reward.Coins = progress.WinStory(); }
            else if (mode == Mode.Weekly) { metrics.Count("week"); sentId = online.SubmitWeekly(boardWeek, boardIndex, game); }
            else if (mode == Mode.Challenge) { metrics.Count("challengeDone"); sentId = online.SubmitChallenge(duelCode, game); }
        }

        /// <summary>A vitória fora da campanha mostra de onde vieram os pontos.</summary>
        void DrawOutsideVictory()
        {
            Shade(.45f * Appear(0));
            bool special = mode == Mode.Special;
            float size = special ? 960 : 1090;
            var box = new Rect(60, (height - size) / 2, Width - 120, size);
            GUI.Box(box, GUIContent.none, panel);
            Text(new Rect(box.x, box.y + 25, box.width, 120), T(narrow ? "won_close" : "won"), new GUIStyle(title) { fontSize = 104 }, narrow ? Orange : Color.white);
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector2(Width / 2 + (i - 1) * 200, box.y + 250 - (i == 1 ? 18 : 0));
                float pop = i < game.Stars ? Appear(.3f + i * .3f) : 0;
                Icon(Around(at, 180), "estrela_vazia");
                if (pop > 0) Icon(Around(at, 180 * (1.6f - .6f * pop)), "estrela", new Color(1, 1, 1, pop));
            }
            float y = box.y + 380;
            if (special)
            {
                Icon(Around(new Vector2(Width / 2, y + 60), 130), "cruz");
                Text(new Rect(box.x + 50, y + 140, box.width - 100, 120), T("special_won"), label, Orange);
                if (reward.Total > 0)
                {
                    Icon(new Rect(Width / 2 - 125, y + 262, 80, 80), "moeda");
                    Text(new Rect(Width / 2 - 30, y + 258, 300, 90), "+" + counted, new GUIStyle(title) { alignment = TextAnchor.MiddleLeft }, new Color(1, .85f, .35f));
                }
                if (Button(new Rect(box.x + 45, box.yMax - 165, 330, 130), T("replay"))) { Retry(); return; }
                if (Button(new Rect(box.x + 395, box.yMax - 165, 520, 130), T("see_refuge"), action)) Leave();
                return;
            }

            var score = Boards.ScoreOf(game);
            Row(box, ref y, .5f, "estrela", T("pt_stars"), score.StarPoints.ToString(), Color.white);
            Row(box, ref y, .65f, "raio", T("pt_combo", score.Combo), "+" + score.ComboPoints, Color.white);
            Row(box, ref y, .8f, "alarme", T("pt_quiet"), "+" + score.QuietPoints, Color.white);
            Text(new Rect(box.x, y + 14, box.width, 60), T("pt_total"), small, Soft);
            Text(new Rect(box.x, y + 62, box.width, 130), score.Total.ToString(), new GUIStyle(title) { fontSize = 130 }, new Color(1, .85f, .35f));
            y += 205;

            // O número acima é do aparelho; só vale depois que o servidor refaz a partida.
            string status = mode == Mode.Practice ? T("duel_rule") : resultError != null ? T(resultError == "offline" ? mode == Mode.Weekly ? "queued" : "queued_duel" : ErrorKey(resultError))
                : result.IsNull ? T(Unsent && Time.unscaledTime > finishedAt + 6 ? mode == Mode.Weekly ? "queued" : "queued_duel" : "checking")
                : mode == Mode.Weekly ? result["improved"].Bool ? T("checked", result["total"].Int) : T("checked_best", result["best"].Int)
                : DuelStatus(result);
            Text(new Rect(box.x + 45, y, box.width - 90, 130), status, small, resultError != null ? new Color(1, .7f, .4f) : new Color(.7f, 1, .75f));

            if (Button(new Rect(box.x + 45, box.yMax - 165, 330, 130), T("replay"))) { Retry(); return; }
            var go = new Rect(box.x + 395, box.yMax - 165, 520, 130);
            var style = new GUIStyle(action) { fontSize = 54 };
            if (mode == Mode.Practice) { if (Button(go, T("publish"), style)) CreateDuel(); }
            else if (mode == Mode.Challenge && !result.IsNull && IsDraw(result)) { if (Button(go, T("rematch"), style)) { Leave(); Rematch(); } }
            else if (Button(go, T(mode == Mode.Weekly ? "week_t" : "duel"), style)) Leave();
        }

        // ---------------------------------------------------------------- história

        string story;    // "st1_" ou "st2_" enquanto a cena está na tela
        int storyLine;

        void StartStory()
        {
            story = progress.StoryScene ? progress.Story == 0 ? "st1_" : "st2_" : null;
            storyLine = 0;
        }

        /// <summary>Três falas sobre o refúgio. Pular ou terminar guarda que a cena foi vista.</summary>
        void DrawStory(float bottom)
        {
            var box = new Rect(40, bottom - 330, Width - 80, 300);
            Slab(new Rect(box.x - 4, box.y - 4, box.width + 8, box.height + 8), new Color(1, .6f, .2f, .95f));
            Slab(box, new Color(.05f, .06f, .08f, .97f));
            Icon(Around(new Vector2(box.x + 90, box.center.y), 120), "disco", new Color(.16f, .19f, .23f));
            Icon(Around(new Vector2(box.x + 90, box.center.y), 84), storyLine == 0 || story == "st2_" ? "cruz" : "pessoa");
            Text(new Rect(box.x + 170, box.y + 20, box.width - 200, box.height - 40), T(story + storyLine), label);
            if (Button(new Rect(90, bottom, 380, 130), T("skip"))) { EndStory(); return; }
            if (Button(new Rect(500, bottom, 490, 130), T("go_on"), action) && ++storyLine > 2) EndStory();
        }

        void EndStory()
        {
            story = null;
            progress.SeeStory();
            PlayerPrefs.Save();
            refuge.Show(progress.BuiltCount, progress.BuiltCount, RefugeArea, progress.Story);
        }
    }
}
