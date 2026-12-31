using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>Objetivos curtos. A ordem é a dos textos m0, m1...</summary>
    public enum MissionKind { Rescue, Combo, Stars, NoHelp, RunOver, BigCars, NoHonk, ComboCoins }

    /// <summary>O que aconteceu na partida e interessa às missões.</summary>
    public struct Match
    {
        public int Helps, BestCombo, Honks, RunOver, BigCars;
    }

    public readonly struct Mission
    {
        public readonly MissionKind Kind;
        public readonly int Goal, Coins;

        /// <summary>A missão de número n (a partir de 0). A cada volta pela lista, elas crescem.</summary>
        public Mission(int n)
        {
            int kinds = Enum.GetValues(typeof(MissionKind)).Length, turn = n / kinds;
            Kind = (MissionKind)(n % kinds);
            Coins = Math.Min(80, 40 + 10 * turn);
            switch (Kind)
            {
                case MissionKind.Rescue: Goal = Math.Min(400, 80 + 40 * turn); break;
                case MissionKind.Combo: Goal = Math.Min(7, 4 + turn); break;
                case MissionKind.Stars: Goal = Math.Min(8, 3 + turn); break;
                case MissionKind.NoHelp: Goal = Math.Min(8, 3 + turn); break;
                case MissionKind.RunOver: Goal = Math.Min(40, 10 + 5 * turn); break;
                case MissionKind.BigCars: Goal = Math.Min(24, 6 + 3 * turn); break;
                case MissionKind.NoHonk: Goal = Math.Min(10, 4 + turn); break;
                default: Goal = Math.Min(60, 15 + 5 * turn); break;
            }
        }
    }

    public sealed partial class Progress
    {
        /// <summary>Quantas missões ficam abertas, e a cada quantas fases novas o baú abre.</summary>
        public const int MissionSlots = 3, ChestEvery = 5, ChestCoins = 40;

        int MissionNumber(int slot) => store.Get("mission" + slot, slot);
        public Mission MissionAt(int slot) => new Mission(MissionNumber(slot));
        public int MissionDone(int slot) => Math.Min(store.Get("missionDone" + slot, 0), MissionAt(slot).Goal);

        /// <summary>Fases novas vencidas desde o último baú.</summary>
        public int ChestSteps => store.Get("chest", 0);

        /// <summary>Atropelamentos contam mesmo quando a fase é perdida; o prêmio sai na próxima vitória.</summary>
        public void AddRunOver(int level, int count)
        {
            if (Stars(level) > 0) return;
            for (int i = 0; i < MissionSlots; i++)
                if (MissionAt(i).Kind == MissionKind.RunOver) Advance(i, count);
        }

        void Advance(int slot, int amount) => store.Set("missionDone" + slot, store.Get("missionDone" + slot, 0) + amount);

        /// <summary>Soma a vitória às missões e paga as que terminaram.</summary>
        void ScoreMissions(ref Reward reward, Match match, int stars, int survivors, int comboCoins)
        {
            reward.Missions = new List<Mission>();
            for (int i = 0; i < MissionSlots; i++)
            {
                var mission = MissionAt(i);
                switch (mission.Kind)
                {
                    case MissionKind.Rescue: Advance(i, survivors); break;
                    case MissionKind.Combo: if (match.BestCombo > MissionDone(i)) store.Set("missionDone" + i, match.BestCombo); break;
                    case MissionKind.Stars: if (stars == 3) Advance(i, 1); break;
                    case MissionKind.NoHelp: if (match.Helps == 0) Advance(i, 1); break;
                    case MissionKind.RunOver: Advance(i, match.RunOver); break;
                    case MissionKind.BigCars: Advance(i, match.BigCars); break;
                    case MissionKind.NoHonk: if (match.Honks == 0) Advance(i, 1); break;
                    default: Advance(i, comboCoins); break;
                }
                if (MissionDone(i) < mission.Goal) continue;
                reward.Missions.Add(mission);
                reward.MissionCoins += mission.Coins;
                store.Set("mission" + i, NextMission(i));
                store.Set("missionDone" + i, 0);
            }
        }

        /// <summary>A próxima da lista que não repete o tipo de outra ainda aberta.</summary>
        int NextMission(int slot)
        {
            int n = store.Get("missionNext", MissionSlots);
            bool Taken(int number)
            {
                for (int i = 0; i < MissionSlots; i++)
                    if (i != slot && MissionAt(i).Kind == new Mission(number).Kind) return true;
                return false;
            }
            while (Taken(n)) n++;
            store.Set("missionNext", n + 1);
            return n;
        }

        void ScoreChest(ref Reward reward, int level)
        {
            reward.ChestItem = -1;
            int steps = ChestSteps + 1;
            if (steps >= ChestEvery)
            {
                steps = 0;
                reward.Chest = true;
                reward.ChestCoins = ChestCoins;
                int opened = store.Get("chests", 0);
                store.Set("chests", opened + 1);
                // Um item que o jogador já conheça.
                int item = opened % ItemPrices.Length;
                if (level < ItemFrom[item]) item = 0;
                if (level >= ItemFrom[item]) { reward.ChestItem = item; AddItem((Item)item, 1); }
            }
            store.Set("chest", steps);
        }
    }
}
