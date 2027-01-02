using System;
using System.Collections.Generic;
using System.Linq;

namespace FugaLotada.Core
{
    /// <summary>Acontecimentos que se combinam nas fases.</summary>
    public enum Challenge { Lock, Zombie, Mystery, Alarm, Gate, ClosedSlot, Thunder }

    /// <summary>
    /// Gera fases sempre vencíveis: os carros são colocados na ordem inversa da saída e a fila é
    /// montada simulando uma partida vencedora, depois conferida com as regras reais.
    /// </summary>
    public static class LevelGenerator
    {
        public const int LevelCount = 1000;
        public const int HiddenFrom = 6, LockFrom = 9, ZombieFrom = 12, MegaFrom = 15, MysteryFrom = 25,
            AlarmFrom = 32, BusesFrom = 37, NarrowFrom = 40, GateFrom = 48, ClosedFrom = 57, BigFrom = 60,
            ThunderFrom = 66, SmallFrom = 72, NightFrom = 80;

        /// <summary>O cenário muda a cada 10 fases e o ciclo recomeça depois do último.</summary>
        public const int ThemeCount = 15, LevelsPerTheme = 10;
        public static int Theme(int number) => (number - 1) / LevelsPerTheme % ThemeCount;

        // Na ordem de Challenge.
        static readonly int[] ChallengeFrom =
            { LockFrom, ZombieFrom, MysteryFrom, AlarmFrom, GateFrom, ClosedFrom, ThunderFrom };

        public static bool IsHard(int number) => number % 10 == 0;

        /// <summary>Estacionamento gigante, uma vez a cada 10 fases.</summary>
        public static bool IsMega(int number) => number >= MegaFrom && number % 10 == 5;

        /// <summary>Fases com apenas 3 vagas.</summary>
        public static bool IsNarrow(int number) =>
            number >= NarrowFrom && (number - NarrowFrom) % 7 == 0 && !IsMega(number) && number != ClosedFrom;

        public static Mix MixOf(int number) =>
            number >= BusesFrom && number % 9 == 1 ? Mix.Buses : number >= SmallFrom && number % 9 == 0 ? Mix.Small : Mix.Normal;

        /// <summary>Os acontecimentos da fase: todos os conhecidos no começo, depois combinações sorteadas.</summary>
        public static HashSet<Challenge> ChallengesOf(int number, bool before = false)
        {
            var known = new List<Challenge>();
            for (int i = 0; i < ChallengeFrom.Length; i++)
            {
                if (ChallengeFrom[i] == number && number > MysteryFrom) // a estreia vem com pouca coisa junto
                    return new HashSet<Challenge> { (Challenge)i, Challenge.Lock };
                if (number >= ChallengeFrom[i]) known.Add((Challenge)i);
            }
            if (number <= MysteryFrom + 1) return new HashSet<Challenge>(known);
            // A última fase junta três regras que se leem no tabuleiro: chave, portão e trovão. Nada escondido.
            if (number == LevelCount && !before) return new HashSet<Challenge> { Challenge.Lock, Challenge.Gate, Challenge.Thunder };

            var rng = new Random(number * 31 + 7);
            int count = 2 + (number > 90 ? 1 : 0) + (number > 400 && number % 2 == 0 ? 1 : 0) + (IsHard(number) ? 1 : 0);
            if (IsHard(number - 1)) count = 2;
            if (IsNarrow(number)) known.Remove(Challenge.ClosedSlot);
            var chosen = new HashSet<Challenge>();
            while (chosen.Count < count && known.Count > 0)
            {
                int i = rng.Next(known.Count);
                chosen.Add(known[i]);
                known.RemoveAt(i);
            }
            return chosen;
        }

        static (int width, int height) SizeOf(int number)
        {
            if (IsMega(number)) return number < 45 ? (8, 10) : number < 105 ? (9, 10) : (9, 11 + number / 10 % 2);
            if (number <= 5) return (5, 6);
            if (number <= 12) return (6, 7);
            if (number < BigFrom) return (7, 8);
            if (number <= 100) return (7, 9);
            switch (number % 4)
            {
                case 0: return (7, 9);
                case 1: return (6, 9);
                case 2: return (8, 8);
                default: return (8, 9);
            }
        }

        public static Level Generate(int number) => Generate(number, Tuning.For(number));

        /// <summary>Gera com um ajuste específico (usado pela ferramenta de calibração).</summary>
        /// <param name="before">A fase 1.000 como era até a versão 5.2, para reconhecer desafios antigos.</param>
        public static Level Generate(int number, Tune tune, bool before = false)
        {
            bool hard = IsHard(number), mega = IsMega(number), narrow = IsNarrow(number);
            bool relief = number > 1 && IsHard(number - 1); // respiro depois da difícil
            var mix = MixOf(number);
            var events = ChallengesOf(number, before);
            var (width, height) = SizeOf(number);

            int cars = number <= 17 ? 5 + number : number < BigFrom ? 20 + number % 3 : 23 + number % 4;
            if (number > 100) cars = width * height * 2 / 5 + number % 3 - 1;
            if (mega) cars = width * height * 2 / 5 + (number < 45 ? -3 : 0);
            if (mix == Mix.Buses) cars = cars * 4 / 5;
            int colors = Math.Min(3 + (number - 1) / 5, 6);
            // Quanto maior, mais carros precisam esperar nas vagas: exige mais planejamento.
            double parkEarly = Math.Min(0.2 + number * 0.015, 0.55) + (number % 10) * 0.005;
            if (hard) { cars += 2; parkEarly += 0.12; }
            if (relief) { cars -= 3; parkEarly -= 0.15; }
            if (narrow) { cars -= 4; colors = Math.Min(colors, 4); }
            int margin = (hard ? 2 : number < NarrowFrom ? 4 : 3) + (mega ? 1 : 0) + tune.ExtraMargin;
            cars -= tune.Ease * (mega ? 2 : 1);
            parkEarly = Math.Max(0, parkEarly - 0.08 * tune.Ease);

            for (int attempt = tune.Seed; attempt < tune.Seed + 200; attempt++)
            {
                var rng = new Random(number * 1000 + attempt);
                var placed = PlaceCars(rng, width, height, cars, colors, mix);
                var level = new Level
                {
                    Number = number,
                    Width = width,
                    Height = height,
                    Cars = placed.ToArray(),
                    Solution = Enumerable.Range(0, placed.Count).Reverse().ToArray(),
                    Slots = narrow ? 3 : mega ? (number < 45 ? 5 : 6) : GameState.BaseSlots,
                    Hard = hard,
                    Mega = mega,
                    Mix = mix
                };
                if (events.Contains(Challenge.ClosedSlot)) level.SlotOpensAt = 4 + rng.Next(placed.Count / 3);
                level.Queue = BuildQueue(rng, level, parkEarly);
                bool night = number >= NightFrom && (number == NightFrom || number % 7 == 3);
                level.HiddenQueue = night || number == HiddenFrom || (number > HiddenFrom && number % 3 == 0);
                level.VisibleQueue = night ? 3 : 5;
                if (!AddEvents(rng, level, events)) continue;

                var replay = new GameState(level);
                foreach (var id in level.Solution) replay.Tap(id);
                if (replay.Status != GameStatus.Won) continue;

                level.Par = replay.Horde;
                level.HordeLimit = number <= 3 ? 0 : level.Par + margin + Balance.HordeExtra(number);
                return level;
            }
            throw new InvalidOperationException("Não foi possível gerar a fase " + number);
        }

        /// <summary>Tudo respeita a ordem da solução, então a fase continua vencível. False se não couber.</summary>
        static bool AddEvents(Random rng, Level level, HashSet<Challenge> events)
        {
            var order = level.Solution;
            var used = new HashSet<int>();
            int number = level.Number;

            if (events.Contains(Challenge.Lock))
                for (int n = 0; n < Math.Min(4, 1 + (number - LockFrom) / 20); n++)
                {
                    int p = 1 + rng.Next(order.Length - 1);
                    if (used.Add(order[p])) level.Cars[order[p]].KeyCarId = order[rng.Next(p)];
                }

            if (events.Contains(Challenge.Zombie))
                for (int n = 0; n < Math.Min(4, 1 + (number - ZombieFrom) / 20); n++)
                {
                    int p = 2 + rng.Next(order.Length - 2);
                    if (used.Add(order[p])) level.Cars[order[p]].ZombieUntil = 1 + rng.Next(p);
                }

            if (events.Contains(Challenge.Alarm))
                for (int n = 0, placed = 0; placed < Math.Min(3, 1 + (number - AlarmFrom) / 60) && n < 20; n++)
                {
                    int p = 3 + rng.Next(Math.Max(1, order.Length - 7));
                    if (!used.Add(order[p])) continue;
                    // Sai a tempo na solução, com uma folga pequena.
                    level.Cars[order[p]].AlarmAt = p + 1 + rng.Next(3);
                    placed++;
                }

            if (events.Contains(Challenge.Mystery))
                for (int n = 0; n < Math.Min(6, 2 + (number - MysteryFrom) / 15); n++)
                    level.Cars[rng.Next(level.Cars.Length)].Mystery = true;

            if (events.Contains(Challenge.Thunder)) level.ThunderEvery = 4 + number % 2;

            if (events.Contains(Challenge.Gate))
            {
                int best = 0;
                for (int side = 0; side < 4; side++)
                {
                    int first = Array.FindIndex(order, id => level.Cars[id].Facing == (Direction)side);
                    int count = level.Cars.Count(c => c.Facing == (Direction)side);
                    if (count < 2 || first <= best) continue;
                    best = first;
                    level.GateSide = (Direction)side;
                }
                if (best < 3) return false;
                level.GateUntil = best;
            }
            return true;
        }

        static List<Car> PlaceCars(Random rng, int width, int height, int count, int colors, Mix mix)
        {
            var placed = new List<Car>();
            var occupied = new bool[width, height];

            while (placed.Count < count)
            {
                Car best = null;
                int bestScore = -1, found = 0;
                for (int tries = 0; tries < 600 && found < 6; tries++)
                {
                    bool bus = mix == Mix.Buses ? rng.Next(5) < 3 : mix == Mix.Normal && rng.Next(5) == 0;
                    var car = new Car
                    {
                        Id = placed.Count,
                        Length = bus ? 3 : 2,
                        Head = new Cell(rng.Next(width), rng.Next(height)),
                        Facing = (Direction)rng.Next(4)
                    };
                    if (!car.Cells().All(c => c.X >= 0 && c.X < width && c.Y >= 0 && c.Y < height && !occupied[c.X, c.Y]))
                        continue;
                    // A saída precisa estar livre dos carros que sairão depois deste.
                    if (car.ExitPath(width, height).Any(c => occupied[c.X, c.Y]))
                        continue;

                    found++;
                    var cells = car.Cells().ToList();
                    // Prefere posições que fecham a saída de outros carros.
                    int score = placed.Count(o => o.ExitPath(width, height)
                        .Any(e => cells.Any(c => c.X == e.X && c.Y == e.Y)));
                    if (score > bestScore) { best = car; bestScore = score; }
                }
                if (best == null) break; // estacionamento cheio

                best.Color = rng.Next(colors);
                best.Capacity = best.Length == 3 ? 10 : mix == Mix.Small ? 4 : mix == Mix.Buses ? 6 : rng.Next(2) == 0 ? 4 : 6;
                foreach (var c in best.Cells()) occupied[c.X, c.Y] = true;
                placed.Add(best);
            }
            return placed;
        }

        static int[] BuildQueue(Random rng, Level level, double parkEarly)
        {
            var queue = new List<int>();
            var parked = new List<(Car car, int seats)>();
            int next = 0;

            while (next < level.Solution.Length || parked.Count > 0)
            {
                int open = level.Slots - (next < level.SlotOpensAt ? 1 : 0);
                bool canPark = next < level.Solution.Length && parked.Count < open;
                if (canPark && (parked.Count == 0 || rng.NextDouble() < parkEarly))
                {
                    var car = level.Cars[level.Solution[next++]];
                    parked.Add((car, car.Capacity));
                    continue;
                }
                // Como nas regras, enche primeiro o carro mais antigo daquela cor.
                int color = parked[rng.Next(parked.Count)].car.Color;
                int i = parked.FindIndex(p => p.car.Color == color);
                int group = Math.Min(parked[i].seats, 1 + rng.Next(4));
                for (int n = 0; n < group; n++) queue.Add(color);

                if (parked[i].seats == group) parked.RemoveAt(i);
                else parked[i] = (parked[i].car, parked[i].seats - group);
            }
            return queue.ToArray();
        }
    }
}
