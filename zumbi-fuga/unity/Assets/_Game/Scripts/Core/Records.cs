using System;
using System.Collections.Generic;
using System.Linq;

namespace FugaLotada.Core
{
    /// <summary>Recordes, derrotas seguidas, partidas guardadas para conferência e a história do refúgio.</summary>
    public sealed partial class Progress
    {
        // ---------------------------------------------------------------- combo

        public int BestCombo => store.Get("bestCombo", 0);

        bool ScoreCombo(int combo)
        {
            int before = BestCombo;
            if (combo <= before) return false;
            store.Set("bestCombo", combo);
            // O primeiro registro não é um recorde batido.
            return before > 0 && combo >= 3;
        }

        // ---------------------------------------------------------------- derrotas seguidas

        public int Losses(int level) => store.Get("lossLevel", 0) == level ? store.Get("losses", 0) : 0;

        public void AddLoss(int level)
        {
            int n = Losses(level) + 1;
            store.Set("lossLevel", level);
            store.Set("losses", n);
        }

        /// <summary>A oferta vale uma vez: aceita, recusada ou vencida a fase, a conta recomeça.</summary>
        public void ClearLosses() => store.Set("losses", 0);

        // ---------------------------------------------------------------- partidas para o ranking

        /// <summary>Guarda os toques da melhor partida sem ajudas de cada fase, para o servidor poder conferir.</summary>
        public bool KeepRun(GameState game)
        {
            if (game.Status != GameStatus.Won || game.Helps > 0) return false;
            int level = game.Level.Number;
            if (RunStars(level) >= game.Stars) return false;
            store.SetText("run" + level, Boards.Rules + ":" + game.Stars + ":" + Boards.Print(game.Level) + ":" + Boards.Encode(game.Moves));
            return true;
        }

        string[] RunParts(int level)
        {
            var parts = store.GetText("run" + level).Split(':');
            return parts.Length == 4 && parts[0] == Boards.Rules.ToString() ? parts : null;
        }

        /// <summary>Estrelas da partida guardada, ou 0. As estrelas antigas, sem partida guardada, continuam em Stars().</summary>
        public int RunStars(int level) => RunParts(level) is string[] p && int.TryParse(p[1], out int n) ? n : 0;
        /// <summary>Impressão digital do tabuleiro e toques da partida guardada.</summary>
        public (string print, string moves) Run(int level) => RunParts(level) is string[] p ? (p[2], p[3]) : (null, null);

        /// <summary>Estrelas no aparelho que o placar ainda não pode conferir: conquistadas com ajuda ou antes do ranking.</summary>
        public (int local, int kept) StarTotals()
        {
            int local = 0, kept = 0;
            for (int n = 1; n <= Unlocked; n++) { local += Stars(n); kept += RunStars(n); }
            return (local, kept);
        }

        // ---------------------------------------------------------------- história

        /// <summary>O mecânico chega quando esta construção fica pronta (o poço).</summary>
        public const int StoryBuilding = 3;
        public const int StoryCoins = 80;

        /// <summary>0 ainda não vista; 1 cena vista, missão aberta; 2 ambulância salva; 3 cena final vista.</summary>
        public int Story => store.Get("story", 0);
        public bool StoryReady => BuiltCount > StoryBuilding;
        /// <summary>Há uma cena que o jogador ainda não viu.</summary>
        public bool StoryScene => StoryReady && (Story == 0 || Story == 2);
        public void SeeStory() { if (StoryScene) store.Set("story", Story + 1); }

        /// <summary>A missão da ambulância foi vencida. Paga só na primeira vez.</summary>
        public int WinStory()
        {
            if (Story != 1) return 0;
            store.Set("story", 2);
            store.Set("coins", Coins + StoryCoins);
            return StoryCoins;
        }
    }

    /// <summary>O progresso em um texto só, para guardar e recuperar em outro aparelho.</summary>
    public static class SaveData
    {
        static readonly string[] Numbers =
        {
            "coins", "streak", "rescued", "unlocked", "dailyDay", "dailyRun", "bestCombo", "story",
            "item0", "item1", "item2", "gift0", "gift1", "gift2", "chest", "chests", "missionNext",
            "mission0", "mission1", "mission2", "missionDone0", "missionDone1", "missionDone2", "refugeSeen",
            // refúgio em funcionamento (desde a versão 2; num progresso antigo, tudo começa do zero)
            "cityV", "cityPeople", "cityShield", "cityShieldSteps", "cityStock", "cityStockSteps", "cityPick", "cityFood", "cityMeals",
            "cityWon", "cityTurn", "cityMet", "cityTold", "cityLights", "cityParty",
            "cityHome0", "cityHome1", "cityHome2", "cityHome3", "cityHome4", "cityHome5",
            "cityRead0", "cityRead1", "cityRead2", "cityRead3", "cityRead4", "cityRead5", "cityRead6", "cityRead7", "cityRead8",
            "cityRead9", "cityRead10", "cityRead11",
            // expedições, melhorias e pedidos de socorro (desde a versão 3)
            "tripId", "tripVer", "tripTo", "tripGain", "tripItem", "tripFood", "tripCost", "tripWho", "tripStart", "tripEnd", "tripSeen", "tripScore",
            "tripTo0", "tripTo1", "tripTo2", "tripTo3", "tripTo4", "tripOf0", "tripOf1", "tripOf2", "tripOf3", "tripOf4", "tripOf5",
            "trip2Day", "trip2Used", "trip3Day", "trip3Used", "trip4Day", "trip4Used", "mealDay", "mealUsed",
            "cityUp0", "cityUp1", "cityUp2", "cityPost", "cityCopter", "callTurn", "callDone",
            // decoração e lembranças de prêmios do servidor (desde a versão 4)
            "decor0", "decor1", "decor2", "decor3", "decor4", "decor5", "decor6", "decor7", "decorSaved",
            "decorOld0", "decorOld1", "decorOld2", "decorOld3", "decorOld4", "decorOld5", "decorOld6", "decorOld7", "cityTeam", "cityCup",
            // regiões da cidade (desde a versão 5): quase tudo é calculado das fases vencidas, aqui só o que é escolha ou lembrança
            "xV", "xWelcome", "xSeen", "xLook", "xTold0", "xTold1", "xPick", "xWon", "xShow", "xP0", "xP1", "xP2", "xP3", "xP4", "xP5", "xP6", "xP7", "xP8", "xP9",
            "xWork3", "xWork6", "xWork7", "xExtra3", "xExtra6", "xExtra7", "tripTo5", "trip5Day", "trip5Used", "xDay"
        };
        /// <summary>Versão do conteúdo. O começo do texto não muda, porque o servidor e as versões antigas o conferem.</summary>
        public const int Version = 5;
        const string Head = "honk1";

        public static string Export(IStore store)
        {
            var parts = new List<string> { Head, "v=" + Version };
            foreach (var key in Numbers)
                parts.Add(key + "=" + store.Get(key, Default(key)));
            for (int n = 1; n <= LevelGenerator.LevelCount; n++)
            {
                int stars = store.Get("stars" + n, 0), combo = store.Get("combo" + n, 0);
                if (stars > 0) parts.Add("s" + n + "=" + stars);
                if (combo > 0) parts.Add("c" + n + "=" + combo);
                string run = store.GetText("run" + n);
                if (run.Length > 0) parts.Add("r" + n + "=" + run);
            }
            return string.Join(";", parts);
        }

        static Dictionary<string, string> Parse(string text)
        {
            var parts = (text ?? "").Split(';');
            if (parts[0] != Head) return null;
            var map = new Dictionary<string, string>();
            foreach (var part in parts.Skip(1))
            {
                int i = part.IndexOf('=');
                if (i <= 0) return null;
                map[part.Substring(0, i)] = part.Substring(i + 1);
            }
            return map;
        }

        /// <summary>Troca o progresso do aparelho pelo do texto. False, sem mudar nada, se o texto não for um progresso válido.</summary>
        public static bool Import(IStore store, string text)
        {
            var map = Parse(text);
            if (map == null) return false;
            var numbers = new Dictionary<string, int>();
            foreach (var pair in map)
                if (pair.Key[0] != 'r' || pair.Key == "rescued" || pair.Key == "refugeSeen")
                {
                    if (!int.TryParse(pair.Value, out int v)) return false;
                    numbers[pair.Key] = v;
                }
            // Um progresso de uma versão mais nova pode ter coisas que esta apagaria.
            if (numbers.TryGetValue("v", out int version) && version > Version) return false;
            foreach (var key in Numbers) store.Set(key, numbers.TryGetValue(key, out int v) ? v : Default(key));
            for (int n = 1; n <= LevelGenerator.LevelCount; n++)
            {
                int stars = numbers.TryGetValue("s" + n, out int s) ? s : 0, combo = numbers.TryGetValue("c" + n, out int c) ? c : 0;
                if (stars != store.Get("stars" + n, 0)) store.Set("stars" + n, stars);
                if (combo != store.Get("combo" + n, 0)) store.Set("combo" + n, combo);
                string run = map.TryGetValue("r" + n, out var r) ? r : "";
                if (run != store.GetText("run" + n)) store.SetText("run" + n, run);
            }
            store.Set("pending", 0);
            return true;
        }

        static int Default(string key) => key == "unlocked" ? 1 : key == "missionNext" ? Progress.MissionSlots
            : key.StartsWith("mission") && !key.StartsWith("missionDone") ? key[key.Length - 1] - '0' : 0;

        /// <summary>O que mostrar ao jogador quando dois progressos diferentes precisam ser comparados.</summary>
        public static (int level, int stars, int coins, int rescued) Summary(string text)
        {
            var map = Parse(text) ?? new Dictionary<string, string>();
            int Read(string key, int fallback) => map.TryGetValue(key, out var v) && int.TryParse(v, out int n) ? n : fallback;
            int stars = map.Where(p => p.Key[0] == 's' && p.Key.Length > 1 && char.IsDigit(p.Key[1])).Sum(p => int.TryParse(p.Value, out int n) ? n : 0);
            return (Read("unlocked", 1), stars, Read("coins", 0), Read("rescued", 0));
        }
    }

    /// <summary>
    /// Contagens de uso, só neste aparelho e só se o jogador ligar. Nada é enviado: não há código de envio.
    /// </summary>
    public sealed class Metrics
    {
        readonly IStore store;
        public Metrics(IStore store) { this.store = store; }

        public bool On { get => store.Get("metrics", 0) == 1; set => store.Set("metrics", value ? 1 : 0); }

        public static readonly string[] Names =
            { "retry", "quit", "next", "week", "challengeOpen", "challengeDone", "shareOpen", "inviteAccepted" };

        public void Count(string name)
        {
            if (On) store.Set("n_" + name, store.Get("n_" + name, 0) + 1);
        }

        /// <summary>Abandono, no total e por fase.</summary>
        public void Quit(int level)
        {
            if (!On) return;
            Count("quit");
            store.Set("n_quit" + level, store.Get("n_quit" + level, 0) + 1);
        }

        public int Of(string name) => store.Get("n_" + name, 0);

        public void Clear()
        {
            foreach (var n in Names) store.Set("n_" + n, 0);
            for (int i = 1; i <= LevelGenerator.LevelCount; i++) if (store.Get("n_quit" + i, 0) > 0) store.Set("n_quit" + i, 0);
        }
    }
}
