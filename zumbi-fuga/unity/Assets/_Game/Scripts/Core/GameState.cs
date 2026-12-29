using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum TapResult { Ignored, Moved, Blocked, NoSlot }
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
        readonly bool[] left;                 // carros que já saíram do estacionamento
        readonly List<Parked> slots = new List<Parked>();
        readonly Stack<Snapshot> history = new Stack<Snapshot>();

        public int Boarded { get; private set; }  // posição atual na fila
        public int Horde { get; private set; }
        public int SlotCount { get; private set; } = BaseSlots;
        public IReadOnlyList<Parked> Slots => slots;
        public bool CanUndo => history.Count > 0;
        public bool ExtraSlotUsed => SlotCount > BaseSlots;

        public GameState(Level level)
        {
            Level = level;
            left = new bool[level.Cars.Length];
        }

        public GameStatus Status
        {
            get
            {
                if (Boarded == Level.Queue.Length) return GameStatus.Won;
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
            if (Status != GameStatus.Playing || left[carId]) return TapResult.Ignored;

            if (!IsExitClear(carId))
            {
                Save();
                Horde++; // a buzina atrai zumbis
                return TapResult.Blocked;
            }
            if (slots.Count >= SlotCount) return TapResult.NoSlot;

            Save();
            left[carId] = true;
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
            while (Boarded < Level.Queue.Length)
            {
                int color = Level.Queue[Boarded];
                int i = slots.FindIndex(p => Level.Cars[p.CarId].Color == color);
                if (i < 0) break;

                var p2 = slots[i];
                p2.Filled++;
                Boarded++;
                if (p2.CarId == arrived) arrivedGotSomeone = true;

                if (p2.Filled == Level.Cars[p2.CarId].Capacity) slots.RemoveAt(i);
                else slots[i] = p2;
            }
            return !arrivedGotSomeone;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            var s = history.Pop();
            s.Left.CopyTo(left, 0);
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

        void Save() => history.Push(new Snapshot
        {
            Left = (bool[])left.Clone(),
            Slots = slots.ToArray(),
            Boarded = Boarded,
            Horde = Horde
        });

        struct Snapshot
        {
            public bool[] Left;
            public Parked[] Slots;
            public int Boarded, Horde;
        }
    }
}
