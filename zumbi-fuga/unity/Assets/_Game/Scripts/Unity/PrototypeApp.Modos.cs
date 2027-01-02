using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Partidas fora da campanha e a história do refúgio. Nada aqui dá moedas, itens ou fases, a não ser o prêmio único da missão.</summary>
    public sealed partial class PrototypeApp
    {
        enum Mode { Campaign, Weekly, Challenge, Practice, Special, Rescue }
        Mode mode;
        Board board;       // o tabuleiro fora da campanha
        int boardIndex, boardWeek;

        string GameName => mode == Mode.Campaign ? T("level", levelNumber) : mode == Mode.Weekly ? T("board", boardIndex + 1)
            : mode == Mode.Challenge ? T("duel") : mode == Mode.Practice ? T("practice") : mode == Mode.Rescue ? T("rescue") : MissionText("ms", special);

        void Play(Board board, Mode kind, Level level = null)
        {
            this.board = board;
            CloseRefuge();
            Begin(level ?? board.Build(), kind);
        }

        void StartSpecial(Special s)
        {
            special = s;
            CloseRefuge();
            Begin(SpecialMission.Build(s), Mode.Special);
        }

        void Retry()
        {
            metrics.Count("retry");
            Dados.Event($"denovo:{DataLevel}:{DataPoint}");
            if (mode == Mode.Campaign) Load(levelNumber);
            else if (mode == Mode.Special) StartSpecial(special);
            else Play(board, mode, game.Level);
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
            else if (from == Mode.Special && Progress.IsDistrict(special)) { var m = Regions.Of(special); OpenDistrict(Regions.Of(m), false); OpenWard(Ward.Mark, m); }
            else if (from == Mode.Special) OpenRefuge();
            else if (from == Mode.Rescue) OpenRescue(rescueCode);
        }

        /// <summary>Explica o que o tabuleiro tem e o jogador ainda não viu na campanha.</summary>
        IEnumerable<string> TutorialsOutside(Level level)
        {
            if (mode == Mode.Special && special == Special.Ambulance && FirstTime("tut_special")) yield return "tut_special";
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
            if (mode == Mode.Special) { counted = 0; haul = progress.WinMission(special); reward.Coins = haul.Coins; }
            else if (mode == Mode.Weekly) { metrics.Count("week"); sentId = online.SubmitWeekly(boardWeek, boardIndex, game); }
            else if (mode == Mode.Challenge) { metrics.Count("challengeDone"); sentId = online.SubmitChallenge(duelCode, game); }
            else if (mode == Mode.Rescue) sentId = online.SubmitRescue(rescueCode, rescueSide, game);
        }

        /// <summary>A vitória fora da campanha mostra de onde vieram os pontos.</summary>
        void DrawOutsideVictory()
        {
            Shade(.45f * Appear(0));
            bool mission = mode == Mode.Special;
            float size = mission ? 985 : 1090;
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
            if (mission)
            {
                if (Progress.IsDistrict(special)) Face(Around(new Vector2(Width / 2, y + 50), 190), Regions.Of(special).Voice);
                else Picture(Around(new Vector2(Width / 2, y + 50), 190), Hero(special), Progress.MissionPlace[(int)special]);
                Text(new Rect(box.x + 50, y + 145, box.width - 100, 115), MissionText("mw", special), label, Orange);
                if (haul.Items != null || haul.Food > 0) Text(new Rect(box.x + 40, y + 335, box.width - 80, 50), T("city_got", Contents(new Haul { Items = haul.Items, Food = haul.Food })), small, Good);
                if (reward.Total > 0)
                {
                    Icon(new Rect(Width / 2 - 125, y + 262, 80, 80), "moeda");
                    Text(new Rect(Width / 2 - 30, y + 258, 300, 90), "+" + counted, new GUIStyle(title) { alignment = TextAnchor.MiddleLeft }, new Color(1, .85f, .35f));
                }
                if (Button(new Rect(box.x + 45, box.yMax - 165, 330, 130), T("replay"))) { Retry(); return; }
                if (Button(new Rect(box.x + 395, box.yMax - 165, 520, 130), T(Progress.IsDistrict(special) ? "see_city" : "see_refuge"), action)) Leave();
                return;
            }

            if (mode == Mode.Rescue)
            {
                Text(new Rect(box.x + 40, y, box.width - 80, 90), T("rescue_part", game.Level.Queue.Length), new GUIStyle(title) { fontSize = 62 }, Orange);
                if (!result.IsNull) DrawRescueGoal(y + 120, result);
                bool all = result["status"].Text == "done";
                Text(new Rect(box.x + 45, y + 240, box.width - 90, 190), resultError != null ? T(resultError == "offline" ? "queued_part" : ErrorKey(resultError))
                    : result.IsNull ? T(Unsent && Time.unscaledTime > finishedAt + 6 ? "queued_part" : "checking") : all ? T("rescue_done") + "\n" + T("rescue_new")
                    : result["with"].IsNull ? T("rescue_alone") : T("rescue_wait", result["with"]["nick"].Text), label, all ? Good : Color.white);
                if (Button(new Rect(box.center.x - 260, box.yMax - 165, 520, 130), T("go_on"), action)) Leave();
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
            if (mode == Mode.Practice) { if (Button(go, T("publish"), style)) PickFriend(); }
            else if (mode == Mode.Challenge && !result.IsNull && IsDraw(result)) { if (Button(go, T("rematch"), style)) { Leave(); Rematch(); } }
            else if (Button(go, T(mode == Mode.Weekly ? "week_t" : "duel"), style)) Leave();
        }
    }
}
