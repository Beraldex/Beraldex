using System;

namespace FugaLotada.Core
{
    public enum EncoreGoal { Stars, Combo, Silence }

    /// <summary>Depois da fase 1.000: um tabuleiro da campanha por dia, com uma meta que a solução conhecida cumpre.</summary>
    public sealed partial class Progress
    {
        public const int EncoreCoins = 40;

        public readonly struct Encore
        {
            public readonly int Level, Target;
            public readonly EncoreGoal Goal;
            public Encore(int level, EncoreGoal goal, int target) { Level = level; Goal = goal; Target = target; }
            public bool Met(GameState g) => g.Status == GameStatus.Won && (Goal == EncoreGoal.Stars ? g.Stars == 3 : Goal == EncoreGoal.Combo ? g.BestCombo >= Target : g.HonkNoise == 0);
        }

        /// <summary>O mesmo desafio para todo mundo no mesmo dia, sem rede.</summary>
        public static Encore EncoreOf(int day)
        {
            int level = 30 + Math.Abs(day * 389 % (LevelGenerator.LevelCount - 30));
            var goal = (EncoreGoal)Math.Abs(day % 3);
            var g = new GameState(LevelGenerator.Generate(level));
            foreach (int id in g.Level.Solution) g.Tap(id);
            if (goal == EncoreGoal.Combo && g.BestCombo < 3 || goal == EncoreGoal.Silence && g.HonkNoise > 0) goal = EncoreGoal.Stars;
            return new Encore(level, goal, goal == EncoreGoal.Combo ? Math.Min(6, g.BestCombo) : 3);
        }

        public bool EncoreOpen => Won >= LevelGenerator.LevelCount;
        public bool EncoreDone(int day) => store.Get("xDay", 0) >= day;

        /// <summary>Paga uma vez por dia, e nunca por um dia que já passou.</summary>
        public int WinEncore(int day, GameState game)
        {
            if (!EncoreOpen || EncoreDone(day) || game.Level.Number != EncoreOf(day).Level || !EncoreOf(day).Met(game)) return 0;
            store.Set("xDay", day);
            store.Set("coins", Coins + EncoreCoins);
            return EncoreCoins;
        }

        /// <summary>A primeira fase vencida que ainda não tem três estrelas; 0 quando todas têm.</summary>
        public int NextToPerfect
        {
            get
            {
                for (int n = 1; n <= Won; n++) if (Stars(n) < 3) return n;
                return 0;
            }
        }
    }
}
