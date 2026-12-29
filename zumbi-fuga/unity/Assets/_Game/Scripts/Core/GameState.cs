using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum TapResult { Ignored, Moved, Blocked, NoSlot, Locked, Zombie }
    public enum GameStatus { Playing, Won, LostJam, LostHorde }

    public struct Parked
    {
        public int CarId;
        public int Filled;
    }

    public sealed class GameState
    {
        public const int BaseSlots = 4;

        public readonly Level Level;
        readonly List<int> queue;
        readonly bool[] left;                 // carros que já saíram do estacionamento
        readonly List<Parked> slots = new List<Parked>();
        readonly Stack<Snapshot> history = new Stack<Snapshot>();

        public int Boarded { get; private set; }  // posição atual na fila
        public int Horde { get; private set; }
        public int SlotCount { get; private set; }
        public IReadOnlyList<Parked> Slots => slots;
        public bool CanUndo => history.Count > 0;
        public bool ExtraSlotUsed => SlotCount > Level.Slots;
        public bool CallUsed { get; private set; }

        /// <summary>Acontecimentos da última jogada, para as animações: carro de cada embarque, em ordem.</summary>
        public readonly List<int> LastBoardings = new List<int>();
        /// <summary>Carros que lotaram e partiram na última jogada.</summary>
        public readonly List<int> LastDepartures = new List<int>();
        public int QueueLength => queue.Count;
        public int ColorAt(int index) => queue[index];
        public int CarsLeft { get; private set; }

        /// <summary>De 1 a 3, conforme o barulho feito além do necessário.</summary>
        public int Stars => Horde <= Level.Par ? 3 : Horde <= Level.Par + 2 ? 2 : 1;

        public bool IsLocked(int carId)
        {
            int key = Level.Cars[carId].KeyCarId;
            return key >= 0 && !left[key];
        }

        public bool HasZombie(int carId) => CarsLeft < Level.Cars[carId].ZombieUntil;

        public GameState(Level level)
        {
            Level = level;
            left = new bool[level.Cars.Length];
            SlotCount = level.Slots;
            queue = new List<int>(level.Queue);
        }

        public GameStatus Status
        {
            get
            {
                if (Boarded == queue.Count) return GameStatus.Won;
                if (Level.HordeLimit > 0 && Horde >= Level.HordeLimit) return GameStatus.LostHorde;
                // Quem podia embarcar já embarcou, então vagas cheias significam travamento.
                return slots.Count >= SlotCount ? GameStatus.LostJam : GameStatus.Playing;
            }
        }

        public bool HasLeft(int carId) => left[carId];

        public bool IsExitClear(int carId)
        {
            var occupied = new bool[Level.Width, Level.Height];
            foreach (var car in Level.Cars)
                if (!left[car.Id])
                    foreach (var c in car.Cells()) occupied[c.X, c.Y] = true;

            foreach (var c in Level.Cars[carId].ExitPath(Level.Width, Level.Height))
                if (occupied[c.X, c.Y]) return false;
            return true;
        }

        public TapResult Tap(int carId)
        {
            ClearEvents();
            if (Status != GameStatus.Playing || left[carId]) return TapResult.Ignored;

            if (IsLocked(carId)) return TapResult.Locked;
            if (HasZombie(carId)) return TapResult.Zombie;

            if (!IsExitClear(carId))
            {
                Save();
                Horde++; // a buzina atrai zumbis
                return TapResult.Blocked;
            }
            if (slots.Count >= SlotCount) return TapResult.NoSlot;

            Save();
            left[carId] = true;
            CarsLeft++;
            slots.Add(new Parked { CarId = carId });
            bool waited = Board(carId);
            // Motor ligado esperando passageiro também atrai zumbis.
            if (waited && Status != GameStatus.Won) Horde++;
            return TapResult.Moved;
        }

        /// <summary>Embarca a fila. Retorna true se ninguém entrou no carro recém-chegado.</summary>
        bool Board(int arrived)
        {
            bool arrivedGotSomeone = false;
            while (Boarded < queue.Count)
            {
                int color = queue[Boarded];
                int i = slots.FindIndex(p => Level.Cars[p.CarId].Color == color);
                if (i < 0) break;

                var p2 = slots[i];
                p2.Filled++;
                Boarded++;
                LastBoardings.Add(p2.CarId);
                if (p2.CarId == arrived) arrivedGotSomeone = true;

                if (p2.Filled == Level.Cars[p2.CarId].Capacity)
                {
                    slots.RemoveAt(i);
                    LastDepartures.Add(p2.CarId);
                }
                else slots[i] = p2;
            }
            return !arrivedGotSomeone;
        }

        /// <summary>
        /// Chama da fila, de qualquer posição, quem falta para lotar os carros nas vagas.
        /// </summary>
        public bool CallSurvivors()
        {
            var status = Status;
            if (CallUsed || slots.Count == 0 || status == GameStatus.Won || status == GameStatus.LostHorde)
                return false;

            ClearEvents();
            Save();
            CallUsed = true;
            foreach (var parked in slots)
            {
                var car = Level.Cars[parked.CarId];
                for (int seat = parked.Filled; seat < car.Capacity; seat++)
                {
                    int i = queue.IndexOf(car.Color, Boarded);
                    if (i < 0) break;
                    queue.RemoveAt(i);
                    queue.Insert(Boarded, car.Color);
                    Boarded++;
                    LastBoardings.Add(car.Id);
                }
                LastDepartures.Add(car.Id);
            }
            // A fila sempre tem gente suficiente, então todos os carros lotam e partem.
            slots.Clear();
            Board(-1);
            return true;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            var s = history.Pop();
            ClearEvents();
            s.Left.CopyTo(left, 0);
            CarsLeft = s.CarsLeft;
            queue.Clear();
            queue.AddRange(s.Queue);
            slots.Clear();
            slots.AddRange(s.Slots);
            Boarded = s.Boarded;
            Horde = s.Horde;
            return true;
        }

        public bool AddExtraSlot()
        {
            if (ExtraSlotUsed || Status == GameStatus.Won) return false;
            SlotCount++;
            return true;
        }

        void ClearEvents()
        {
            LastBoardings.Clear();
            LastDepartures.Clear();
        }

        void Save() => history.Push(new Snapshot
        {
            Left = (bool[])left.Clone(),
            Queue = queue.ToArray(),
            CarsLeft = CarsLeft,
            Slots = slots.ToArray(),
            Boarded = Boarded,
            Horde = Horde
        });

        struct Snapshot
        {
            public bool[] Left;
            public Parked[] Slots;
            public int[] Queue;
            public int Boarded, Horde, CarsLeft;
        }
    }
}
