using System;
using System.Text;

namespace FugaLotada.Core
{
    /// <summary>Um tabuleiro que o servidor e o jogo montam igual: número da fase e semente. Seed -1 é a fase da campanha.</summary>
    public readonly struct Board
    {
        public readonly int Number, Seed;
        public Board(int number, int seed = -1) { Number = number; Seed = seed; }
        public bool Campaign => Seed < 0;
        public Level Build() => Campaign ? LevelGenerator.Generate(Number) : LevelGenerator.Generate(Number, new Tune(0, 0, Seed));

        /// <summary>O tabuleiro com esta impressão digital: o de agora ou o anterior da mesma fase. Null se não é nenhum dos dois.</summary>
        public Level Build(string print)
        {
            var level = Build();
            if (Boards.Print(level) == print) return level;
            if (!Campaign || !Tuning.TryOld(Number, out var old)) return null;
            level = LevelGenerator.Generate(Number, old, true);
            return Boards.Print(level) == print ? level : null;
        }
    }

    /// <summary>Os pontos de uma partida sem ajudas e de onde eles vieram.</summary>
    public struct Score
    {
        public int Stars, Combo, Quiet;
        public int StarPoints => Stars * Boards.PerStar;
        public int ComboPoints => Math.Min(Combo, Boards.MaxCombo) * Boards.PerCombo;
        public int QuietPoints => Math.Min(Quiet * Boards.PerQuiet, Boards.MaxQuiet);
        public int Total => StarPoints + ComboPoints + QuietPoints;
    }

    /// <summary>Regras da competição, iguais no jogo e no servidor.</summary>
    public static class Boards
    {
        /// <summary>Muda sempre que as regras ou o gerador mudarem; partidas de outra versão são recusadas.</summary>
        public const int Rules = 1;
        public const int PerStar = 1000, PerCombo = 10, MaxCombo = 30, PerQuiet = 5, MaxQuiet = 20;

        /// <summary>Fases-modelo dos cinco tabuleiros da semana, da mais fácil à mais difícil.</summary>
        public static readonly int[] WeeklyLevels = { 5, 13, 22, 36, 53 };

        /// <summary>Semana contada a partir de segunda-feira, 5 de janeiro de 1970, 00h UTC.</summary>
        public static int WeekOf(DateTime utc) => (int)Math.Floor((utc - FirstMonday).TotalDays / 7);
        public static DateTime WeekStart(int week) => FirstMonday.AddDays(week * 7);
        static readonly DateTime FirstMonday = new DateTime(1970, 1, 5, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Tabuleiro da semana. As sementes ficam longe das usadas na campanha (menos de 1000).</summary>
        public static Board Weekly(int week, int index) => new Board(WeeklyLevels[index], 100000 + week * 1000 + index * 200);

        public static Score ScoreOf(GameState game) => game.Status != GameStatus.Won ? default
            : new Score { Stars = game.Stars, Combo = game.BestCombo, Quiet = Math.Max(0, game.Level.Par - game.Horde) };

        /// <summary>O teto de pontos do tabuleiro: nenhuma partida passa dele, e nem todo tabuleiro permite chegar lá.</summary>
        public static int Ceiling(Level level) => new Score { Stars = 3, Combo = level.Cars.Length, Quiet = level.Par }.Total;

        /// <summary>Impressão digital do tabuleiro, para recusar partidas de um tabuleiro diferente.</summary>
        public static string Print(Level level)
        {
            uint h = 2166136261;
            void Add(int v)
            {
                for (int i = 0; i < 4; i++) { h = (h ^ (uint)(v >> (8 * i) & 255)) * 16777619; }
            }
            Add(level.Width); Add(level.Height); Add(level.HordeLimit); Add(level.Slots); Add(level.SlotOpensAt);
            Add((int)level.GateSide); Add(level.GateUntil); Add(level.ThunderEvery); Add(level.Par);
            foreach (var c in level.Cars)
            {
                Add(c.Id); Add(c.Color); Add(c.Capacity); Add(c.Length); Add(c.Head.X); Add(c.Head.Y);
                Add((int)c.Facing); Add(c.KeyCarId); Add(c.ZombieUntil); Add(c.AlarmAt); Add(c.Mystery ? 1 : 0);
            }
            foreach (int color in level.Queue) Add(color);
            return h.ToString("x8");
        }

        const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_";
        /// <summary>Nenhuma partida válida precisa de mais toques que isto.</summary>
        public const int MaxMoves = 400;

        public static string Encode(System.Collections.Generic.IReadOnlyList<int> moves)
        {
            var s = new StringBuilder(moves.Count);
            foreach (int id in moves) s.Append(Alphabet[id]);
            return s.ToString();
        }

        /// <summary>Refaz a partida toque a toque. Null se a sequência não é uma partida possível até o fim.</summary>
        public static GameState Replay(Level level, string moves)
        {
            if (string.IsNullOrEmpty(moves) || moves.Length > MaxMoves) return null;
            var game = new GameState(level);
            foreach (char c in moves)
            {
                int id = Alphabet.IndexOf(c);
                if (id < 0 || id >= level.Cars.Length || game.Status != GameStatus.Playing) return null;
                var result = game.Tap(id);
                if (result != TapResult.Moved && result != TapResult.Blocked) return null;
            }
            return game.Status == GameStatus.Won ? game : null;
        }
    }
}
