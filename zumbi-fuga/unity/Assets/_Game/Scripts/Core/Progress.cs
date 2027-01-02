using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>Onde o progresso é guardado (PlayerPrefs no jogo, memória nos testes).</summary>
    public interface IStore
    {
        int Get(string key, int fallback);
        void Set(string key, int value);
        string GetText(string key);
        void SetText(string key, string value);
    }

    public struct Reward
    {
        public int Coins, StreakBonus, ComboCoins, Survivors;
        /// <summary>Índice da construção liberada no refúgio, ou -1.</summary>
        public int Building;
        /// <summary>Item ganho em fase difícil ou no reforço do refúgio, ou -1.</summary>
        public int Item;
        /// <summary>Com o refúgio pronto, as pessoas salvas mandam reforços.</summary>
        public bool Supply;
        /// <summary>Missões terminadas nesta vitória e o que renderam.</summary>
        public List<Mission> Missions;
        public int MissionCoins;
        /// <summary>O baú de suprimentos abriu nesta vitória; ChestItem é o item que veio, ou -1.</summary>
        public bool Chest;
        public int ChestCoins, ChestItem;
        /// <summary>Primeira vitória na fase: só ela conta para o refúgio, as missões e o baú.</summary>
        public bool FirstWin;
        /// <summary>O maior combo do jogador até hoje foi batido nesta partida.</summary>
        public bool ComboRecord;
        /// <summary>Uma entrega do refúgio ficou pronta com esta vitória.</summary>
        public bool RefugeReady;

        public int Total => Coins + StreakBonus + ComboCoins + MissionCoins + ChestCoins;
    }

    /// <summary>Moedas, estrelas, sequência, prêmio diário e refúgio.</summary>
    public sealed partial class Progress
    {
        public const int UndoPrice = 30, ExtraSlotPrice = 80, CallPrice = 100;
        public const int BuildingBonus = 50;

        /// <summary>Sobreviventes resgatados necessários para cada construção.</summary>
        public static readonly int[] Buildings =
            { 25, 120, 350, 700, 1200, 1800, 2600, 3500, 4600, 5900, 7400, 8900 };

        /// <summary>Depois do refúgio completo, um reforço a cada tantas pessoas salvas.</summary>
        public const int SupplyEvery = 1000, SupplyCoins = 100;

        /// <summary>Preço em moedas e fase em que cada item aparece (de presente na primeira vez).</summary>
        public static readonly int[] ItemPrices = { 60, 40, 70 }, ItemFrom = { 5, 8, 13 };
        public const int ItemGift = 2;

        static readonly int[] DailyPrizes = { 20, 30, 40, 50, 60, 80, 100 };

        readonly IStore store;
        public Progress(IStore store) { this.store = store; }

        public int Coins => store.Get("coins", 0);
        public int Streak => store.Get("streak", 0);
        public int Rescued => store.Get("rescued", 0);
        public int Stars(int level) => store.Get("stars" + level, 0);

        public int Unlocked
        {
            get
            {
                int n = Math.Max(1, store.Get("unlocked", 1));
                // Quem já tinha terminado quando havia menos fases continua da seguinte.
                return n < LevelGenerator.LevelCount && Stars(n) > 0 ? n + 1 : n;
            }
        }

        public int Items(Item item) => store.Get("item" + (int)item, 0);
        public void AddItem(Item item, int amount) => store.Set("item" + (int)item, Items(item) + amount);

        /// <summary>Presente na fase em que o item aparece. Retorna true só na primeira vez.</summary>
        public bool GiftItem(Item item, int level)
        {
            if (level < ItemFrom[(int)item] || store.Get("gift" + (int)item, 0) == 1) return false;
            store.Set("gift" + (int)item, 1);
            AddItem(item, ItemGift);
            return true;
        }

        /// <summary>Gasta um item guardado.</summary>
        public bool TakeItem(Item item)
        {
            if (Items(item) == 0) return false;
            AddItem(item, -1);
            return true;
        }

        public int BuiltCount
        {
            get
            {
                int n = 0;
                while (n < Buildings.Length && Rescued >= Buildings[n]) n++;
                return n;
            }
        }

        int Supplies => Math.Max(0, Rescued - Buildings[Buildings.Length - 1]) / SupplyEvery;

        /// <summary>Ao abrir uma fase: abandonar uma partida já começada zera a sequência.</summary>
        public void StartLevel()
        {
            if (store.Get("pending", 0) == 1) store.Set("streak", 0);
            store.Set("pending", 0);
        }

        public void MarkPlayed() => store.Set("pending", 1);

        public Reward Win(int level, int stars, int survivors, int comboCoins = 0, Match match = default)
        {
            PrepareRefuge();
            PrepareRegions();
            var reward = new Reward { Building = -1, Item = -1, ChestItem = -1 };
            int before = Stars(level);
            bool hard = LevelGenerator.IsHard(level);

            store.Set("pending", 0);
            store.Set("streak", Streak + 1);

            reward.FirstWin = before == 0;
            reward.ComboRecord = ScoreCombo(match.BestCombo);
            ClearLosses();

            if (before == 0)
            {
                reward.Coins = (10 + 5 * stars) * (hard ? 2 : 1);
                reward.StreakBonus = 2 * Math.Min(Streak - 1, 5);
                reward.Survivors = survivors;

                int built = BuiltCount, supplies = Supplies;
                store.Set("rescued", Rescued + survivors);
                if (BuiltCount > built)
                {
                    reward.Building = BuiltCount - 1;
                    reward.Coins += BuildingBonus * (BuiltCount - built);
                }
                else if (Supplies > supplies)
                {
                    reward.Supply = true;
                    reward.Coins += SupplyCoins;
                }
                if ((hard || reward.Supply) && level >= ItemFrom[0])
                {
                    reward.Item = level / 10 % ItemPrices.Length;
                    if (level < ItemFrom[reward.Item]) reward.Item = 0;
                    AddItem((Item)reward.Item, 1);
                }
                ScoreMissions(ref reward, match, stars, survivors, comboCoins);
                ScoreChest(ref reward, level);
                reward.RefugeReady = StepRefuge(built);
            }
            else if (stars > before)
            {
                reward.Coins = 5 * (stars - before); // só o que melhorou
                AddEffort(1);
            }

            // Repetir a fase só paga o que o combo melhorou.
            int paid = store.Get("combo" + level, 0);
            reward.ComboCoins = Math.Max(0, comboCoins - paid);
            store.Set("combo" + level, Math.Max(paid, comboCoins));

            store.Set("stars" + level, Math.Max(before, stars));
            store.Set("unlocked", Math.Max(Unlocked, Math.Min(level + 1, LevelGenerator.LevelCount)));
            store.Set("coins", Coins + reward.Total);
            StepProjects();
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
