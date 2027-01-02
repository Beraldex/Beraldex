using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum TapResult { Ignored, Moved, Blocked, NoSlot, Locked, Zombie, Gate }
    public enum GameStatus { Playing, Won, LostJam, LostHorde }

    /// <summary>Itens contra os zumbis: afasta a horda, segura os próximos barulhos, derruba quem está nos carros.</summary>
    public enum Item { Flare, Barricade, Spray }

    public struct Parked
    {
        public int CarId;
        public int Filled;
    }

    public sealed class GameState
    {
        public const int BaseSlots = 4;
        public const int AlarmNoise = 2, FlarePush = 3, BarricadeShield = 2;

        public readonly Level Level;
        readonly List<int> queue;
        readonly bool[] left;                 // carros que já saíram do estacionamento
        readonly List<Parked> slots = new List<Parked>();
        readonly List<Snapshot> history = new List<Snapshot>();
        readonly List<int> moves = new List<int>();

        /// <summary>Toques que mudaram a partida (saídas e buzinas), na ordem. Com eles o servidor refaz tudo.</summary>
        public IReadOnlyList<int> Moves => moves;

        public int Boarded { get; private set; }  // posição atual na fila
        public int Horde { get; private set; }
        /// <summary>Quantos barulhos a barricada ainda segura.</summary>
        public int Shield { get; private set; }
        /// <summary>Vagas desenhadas, contando a interditada.</summary>
        public int SlotCount { get; private set; }
        public bool SlotClosed => CarsLeft < Level.SlotOpensAt;
        public int OpenSlots => SlotCount - (SlotClosed ? 1 : 0);
        /// <summary>O trovão abafa o barulho da próxima jogada.</summary>
        public bool Thunder => Level.ThunderEvery > 0 && (CarsLeft + 1) % Level.ThunderEvery == 0;
        /// <summary>Quantos barulhos ainda cabem antes do ataque.</summary>
        public int NoiseLeft => Level.HordeLimit == 0 ? int.MaxValue : Math.Max(0, Level.HordeLimit - Horde) + Shield;
        /// <summary>Carros seguidos que saíram e pegaram alguém na hora. Conta por jogada, não por tempo.</summary>
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        /// <summary>Moedas dos combos desta partida, pagas na vitória.</summary>
        public int ComboCoins { get; private set; }
        /// <summary>De onde veio o barulho que atraiu a horda, para explicar as estrelas.</summary>
        public int HonkNoise { get; private set; }
        public int WaitNoise { get; private set; }
        public int AlarmNoiseMade { get; private set; }
        public int MaxComboCoins => 30;
        /// <summary>Ajudas e itens usados nesta partida.</summary>
        public int Helps { get; private set; }
        /// <summary>Vaga extra, chamado ou item: a partida não pode mais ser refeita só com os toques.</summary>
        public bool Altered { get; private set; }
        bool zombiesGone;

        /// <summary>Moedas que o combo rende a cada carro: nada até 2, depois 1, 2, 3 e 4.</summary>
        public static int CoinsFor(int combo) => Math.Max(0, Math.Min(4, combo - 2));
        public IReadOnlyList<Parked> Slots => slots;
        public bool CanUndo => history.Count > 0;
        public bool ExtraSlotUsed => SlotCount > Level.Slots;
        public bool CallUsed { get; private set; }

        /// <summary>Acontecimentos da última jogada, para as animações: carro de cada embarque, em ordem.</summary>
        public readonly List<int> LastBoardings = new List<int>();
        /// <summary>Carros que lotaram e partiram na última jogada.</summary>
        public readonly List<int> LastDepartures = new List<int>();
        /// <summary>Alarmes que dispararam na última jogada.</summary>
        public readonly List<int> LastAlarms = new List<int>();
        /// <summary>O trovão abafou o barulho da última jogada.</summary>
        public bool LastMuffled { get; private set; }
        /// <summary>A barricada segurou barulho na última jogada.</summary>
        public bool LastShielded { get; private set; }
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

        public bool HasZombie(int carId) => !zombiesGone && CarsLeft < Level.Cars[carId].ZombieUntil;

        /// <summary>A saída do carro dá para o portão que ainda está fechado.</summary>
        public bool IsGated(int carId) => CarsLeft < Level.GateUntil && Level.Cars[carId].Facing == Level.GateSide;

        /// <summary>O alarme ainda vai disparar se o carro não sair a tempo.</summary>
        public bool HasAlarm(int carId) => !left[carId] && CarsLeft < Level.Cars[carId].AlarmAt;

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
                return slots.Count >= OpenSlots ? GameStatus.LostJam : GameStatus.Playing;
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

        /// <summary>O primeiro carro no caminho da saída, ou -1.</summary>
        public int Blocker(int carId)
        {
            foreach (var step in Level.Cars[carId].ExitPath(Level.Width, Level.Height))
                foreach (var car in Level.Cars)
                    if (!left[car.Id])
                        foreach (var c in car.Cells())
                            if (c.X == step.X && c.Y == step.Y) return car.Id;
            return -1;
        }

        public TapResult Tap(int carId)
        {
            ClearEvents();
            if (Status != GameStatus.Playing || left[carId]) return TapResult.Ignored;

            if (IsLocked(carId)) return TapResult.Locked;
            if (HasZombie(carId)) return TapResult.Zombie;
            if (IsGated(carId)) return TapResult.Gate;

            bool thunder = Thunder;
            if (!IsExitClear(carId))
            {
                Save();
                moves.Add(carId);
                Combo = 0;
                if (thunder) LastMuffled = true;
                else HonkNoise += AddNoise(1); // a buzina atrai zumbis
                return TapResult.Blocked;
            }
            if (slots.Count >= OpenSlots) return TapResult.NoSlot;

            Save();
            moves.Add(carId);
            left[carId] = true;
            CarsLeft++;
            slots.Add(new Parked { CarId = carId });
            bool waited = Board(carId);
            Combo = waited ? 0 : Combo + 1;
            BestCombo = Math.Max(BestCombo, Combo);
            ComboCoins = Math.Min(MaxComboCoins, ComboCoins + CoinsFor(Combo));
            // Motor ligado esperando passageiro também atrai zumbis.
            if (waited && Status != GameStatus.Won)
            {
                if (thunder) LastMuffled = true;
                else WaitNoise += AddNoise(1);
            }
            foreach (var car in Level.Cars)
                if (car.AlarmAt == CarsLeft && !left[car.Id])
                {
                    LastAlarms.Add(car.Id);
                    AlarmNoiseMade += AddNoise(AlarmNoise);
                }
            return TapResult.Moved;
        }

        /// <summary>Retorna quanto barulho chegou à horda.</summary>
        int AddNoise(int amount)
        {
            int before = Horde;
            for (int i = 0; i < amount; i++)
                if (Shield > 0) { Shield--; LastShielded = true; }
                else Horde++;
            return Horde - before;
        }

        public bool CanUse(Item item)
        {
            if (Status != GameStatus.Playing) return false;
            if (item == Item.Flare) return Level.HordeLimit > 0 && Horde > 0;
            if (item == Item.Barricade) return Level.HordeLimit > 0 && Shield == 0;
            foreach (var car in Level.Cars) if (!left[car.Id] && HasZombie(car.Id)) return true;
            return false;
        }

        /// <summary>Usa um item. O efeito continua valendo mesmo se jogadas anteriores forem desfeitas.</summary>
        public bool Use(Item item)
        {
            if (!CanUse(item)) return false;
            Helps++;
            Altered = true;
            ClearEvents();
            if (item == Item.Spray) { zombiesGone = true; return true; }
            if (item == Item.Flare)
            {
                Horde = Math.Max(0, Horde - FlarePush);
                foreach (var s in history) s.Horde = Math.Max(0, s.Horde - FlarePush);
            }
            else
            {
                Shield += BarricadeShield;
                foreach (var s in history) s.Shield += BarricadeShield;
            }
            return true;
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
            Helps++;
            Altered = true;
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
            Helps++;
            var s = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            ClearEvents();
            s.Left.CopyTo(left, 0);
            CarsLeft = s.CarsLeft;
            moves.RemoveRange(s.Moves, moves.Count - s.Moves);
            queue.Clear();
            queue.AddRange(s.Queue);
            slots.Clear();
            slots.AddRange(s.Slots);
            Boarded = s.Boarded;
            Horde = s.Horde;
            Shield = s.Shield;
            Combo = s.Combo;
            BestCombo = s.BestCombo;
            ComboCoins = s.ComboCoins;
            HonkNoise = s.HonkNoise;
            WaitNoise = s.WaitNoise;
            AlarmNoiseMade = s.AlarmNoiseMade;
            return true;
        }

        /// <summary>Uma cópia para experimentar jogadas; não guarda o que veio antes para desfazer.</summary>
        public GameState Clone()
        {
            var g = new GameState(Level)
            {
                Boarded = Boarded, Horde = Horde, Shield = Shield, SlotCount = SlotCount, Combo = Combo, BestCombo = BestCombo,
                ComboCoins = ComboCoins, HonkNoise = HonkNoise, WaitNoise = WaitNoise, AlarmNoiseMade = AlarmNoiseMade,
                Helps = Helps, Altered = Altered, CallUsed = CallUsed, CarsLeft = CarsLeft, zombiesGone = zombiesGone
            };
            left.CopyTo(g.left, 0);
            g.queue.Clear();
            g.queue.AddRange(queue);
            g.slots.AddRange(slots);
            g.moves.AddRange(moves);
            return g;
        }

        public bool AddExtraSlot()
        {
            if (ExtraSlotUsed || Status == GameStatus.Won) return false;
            SlotCount++;
            Helps++;
            Altered = true;
            return true;
        }

        /// <summary>A dica guiada apontou uma jogada: as regras não mudam, mas a partida deixa de ser sem ajuda.</summary>
        public void CountHelp() => Helps++;

        void ClearEvents()
        {
            LastBoardings.Clear();
            LastDepartures.Clear();
            LastAlarms.Clear();
            LastMuffled = LastShielded = false;
        }

        void Save() => history.Add(new Snapshot
        {
            Left = (bool[])left.Clone(),
            Queue = queue.ToArray(),
            Moves = moves.Count,
            CarsLeft = CarsLeft,
            Slots = slots.ToArray(),
            Boarded = Boarded,
            Horde = Horde,
            Shield = Shield,
            Combo = Combo,
            BestCombo = BestCombo,
            ComboCoins = ComboCoins,
            HonkNoise = HonkNoise,
            WaitNoise = WaitNoise,
            AlarmNoiseMade = AlarmNoiseMade
        });

        sealed class Snapshot
        {
            public bool[] Left;
            public Parked[] Slots;
            public int[] Queue;
            public int Moves, Boarded, Horde, CarsLeft, Shield, Combo, BestCombo, ComboCoins, HonkNoise, WaitNoise, AlarmNoiseMade;
        }
    }
}
