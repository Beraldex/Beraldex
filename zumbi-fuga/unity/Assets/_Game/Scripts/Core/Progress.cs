using System;

namespace FugaLotada.Core
{
    /// <summary>Onde o progresso é guardado (PlayerPrefs no jogo, memória nos testes).</summary>
    public interface IStore
    {
        int Get(string key, int fallback);
        void Set(string key, int value);
    }

    public struct Reward
    {
        public int Coins, StreakBonus, Survivors;
        /// <summary>Índice da construção liberada no refúgio, ou -1.</summary>
        public int Building;
    }

    /// <summary>Moedas, estrelas, sequência, prêmio diário e refúgio.</summary>
    public sealed class Progress
    {
        public const int UndoPrice = 30, ExtraSlotPrice = 80, CallPrice = 100;
        public const int BuildingBonus = 50;

        /// <summary>Sobreviventes resgatados necessários para cada construção.</summary>
        public static readonly int[] Buildings =
            { 25, 120, 350, 700, 1200, 1800, 2600, 3500, 4600, 5900, 7400, 9000 };

        static readonly int[] DailyPrizes = { 20, 30, 40, 50, 60, 80, 100 };

        readonly IStore store;
        public Progress(IStore store) { this.store = store; }

        public int Coins => store.Get("coins", 0);
        public int Streak => store.Get("streak", 0);
        public int Rescued => store.Get("rescued", 0);
        public int Unlocked => Math.Max(1, store.Get("unlocked", 1));
        public int Stars(int level) => store.Get("stars" + level, 0);

        public int BuiltCount
        {
            get
            {
                int n = 0;
                while (n < Buildings.Length && Rescued >= Buildings[n]) n++;
                return n;
            }
        }

        /// <summary>Ao abrir uma fase: abandonar uma partida já começada zera a sequência.</summary>
        public void StartLevel()
        {
            if (store.Get("pending", 0) == 1) store.Set("streak", 0);
            store.Set("pending", 0);
        }

        public void MarkPlayed() => store.Set("pending", 1);

        public Reward Win(int level, int stars, int survivors)
        {
            var reward = new Reward { Building = -1 };
            int before = Stars(level);
            bool hard = LevelGenerator.IsHard(level);

            store.Set("pending", 0);
            store.Set("streak", Streak + 1);

            if (before == 0)
            {
                reward.Coins = (10 + 5 * stars) * (hard ? 2 : 1);
                reward.StreakBonus = 2 * Math.Min(Streak - 1, 5);
                reward.Survivors = survivors;

                int built = BuiltCount;
                store.Set("rescued", Rescued + survivors);
                if (BuiltCount > built)
                {
                    reward.Building = BuiltCount - 1;
                    reward.Coins += BuildingBonus * (BuiltCount - built);
                }
            }
            else if (stars > before) reward.Coins = 5 * (stars - before); // só o que melhorou

            store.Set("stars" + level, Math.Max(before, stars));
            store.Set("unlocked", Math.Max(Unlocked, Math.Min(level + 1, LevelGenerator.LevelCount)));
            store.Set("coins", Coins + reward.Coins + reward.StreakBonus);
            return reward;
        }

        public bool Spend(int price)
        {
            if (Coins < price) return false;
            store.Set("coins", Coins - price);
            return true;
        }

        // "today" é o número do dia no calendário do aparelho.
        public bool DailyAvailable(int today) => today > store.Get("dailyDay", 0);

        public int DailyPrize(int today)
        {
            int run = today == store.Get("dailyDay", 0) + 1 ? store.Get("dailyRun", 0) : 0;
            return DailyPrizes[Math.Min(run, DailyPrizes.Length - 1)];
        }

        public int ClaimDaily(int today)
        {
            if (!DailyAvailable(today)) return 0;
            int prize = DailyPrize(today);
            int run = today == store.Get("dailyDay", 0) + 1 ? store.Get("dailyRun", 0) : 0;
            store.Set("dailyRun", run + 1);
            store.Set("dailyDay", today);
            store.Set("coins", Coins + prize);
            return prize;
        }
    }
}
