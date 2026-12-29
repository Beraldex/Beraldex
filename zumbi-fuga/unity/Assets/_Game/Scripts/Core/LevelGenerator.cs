using System;
using System.Collections.Generic;
using System.Linq;

namespace FugaLotada.Core
{
    /// <summary>
    /// Gera fases sempre vencíveis: os carros são colocados na ordem inversa da saída e a fila é
    /// montada simulando uma partida vencedora, depois conferida com as regras reais.
    /// </summary>
    public static class LevelGenerator
    {
        public const int LevelCount = 100;
        public const int HiddenFrom = 6, LockFrom = 9, ZombieFrom = 12,
            MysteryFrom = 25, NarrowFrom = 40, BigFrom = 60, NightFrom = 80;

        public static bool IsHard(int number) => number % 10 == 0;

        /// <summary>Fases com apenas 3 vagas.</summary>
        public static bool IsNarrow(int number) => number >= NarrowFrom && (number - NarrowFrom) % 7 == 0;

        public static Level Generate(int number) => Generate(number, Tuning.For(number));

        /// <summary>Gera com um ajuste específico (usado pela ferramenta de calibração).</summary>
        public static Level Generate(int number, Tune tune)
        {
            bool hard = IsHard(number);
            bool relief = number > 1 && IsHard(number - 1); // respiro depois da difícil
            bool narrow = IsNarrow(number);

            int width = number <= 5 ? 5 : number <= 12 ? 6 : 7;
            int height = number <= 5 ? 6 : number <= 12 ? 7 : number < BigFrom ? 8 : 9;
            int cars = number <= 17 ? 5 + number : number < BigFrom ? 20 + number % 3 : 23 + number % 4;
            int colors = Math.Min(3 + (number - 1) / 5, 6);
            // Quanto maior, mais carros precisam esperar nas vagas: exige mais planejamento.
            double parkEarly = Math.Min(0.2 + number * 0.015, 0.55) + (number % 10) * 0.005;
            if (hard) { cars += 2; parkEarly += 0.12; }
            if (relief) { cars -= 3; parkEarly -= 0.15; }
            if (narrow) { cars -= 4; colors = Math.Min(colors, 4); }
            int margin = (hard ? 2 : number < NarrowFrom ? 4 : 3) + tune.ExtraMargin;
            cars -= tune.Ease;
            parkEarly = Math.Max(0, parkEarly - 0.08 * tune.Ease);

            for (int attempt = tune.Seed; attempt < tune.Seed + 100; attempt++)
            {
                var rng = new Random(number * 1000 + attempt);
                var placed = PlaceCars(rng, width, height, cars, colors);
                var level = new Level
                {
                    Number = number,
                    Width = width,
                    Height = height,
                    Cars = placed.ToArray(),
                    Solution = Enumerable.Range(0, placed.Count).Reverse().ToArray(),
                    Slots = narrow ? 3 : GameState.BaseSlots,
                    Hard = hard
                };
                level.Queue = BuildQueue(rng, level, parkEarly);
                level.HiddenQueue = number == HiddenFrom || (number > HiddenFrom && number % 3 == 0)
                    || number >= NightFrom;
                level.VisibleQueue = number >= NightFrom ? 3 : 5;
                AddObstacles(rng, level);

                var replay = new GameState(level);
                foreach (var id in level.Solution) replay.Tap(id);
                if (replay.Status != GameStatus.Won) continue;

                level.Par = replay.Horde;
                level.HordeLimit = number <= 3 ? 0 : level.Par + margin;
                return level;
            }
            throw new InvalidOperationException("Não foi possível gerar a fase " + number);
        }

        /// <summary>Obstáculos que respeitam a ordem da solução, então a fase continua vencível.</summary>
        static void AddObstacles(Random rng, Level level)
        {
            var order = level.Solution;
            var used = new HashSet<int>();

            if (level.Number >= LockFrom)
                for (int n = 0; n < Math.Min(4, 1 + (level.Number - LockFrom) / 20); n++)
                {
                    int p = 1 + rng.Next(order.Length - 1);
                    if (used.Add(order[p])) level.Cars[order[p]].KeyCarId = order[rng.Next(p)];
                }

            if (level.Number >= ZombieFrom)
                for (int n = 0; n < Math.Min(4, 1 + (level.Number - ZombieFrom) / 20); n++)
                {
                    int p = 2 + rng.Next(order.Length - 2);
                    if (used.Add(order[p])) level.Cars[order[p]].ZombieUntil = 1 + rng.Next(p);
                }

            if (level.Number >= MysteryFrom)
                for (int n = 0; n < Math.Min(6, 2 + (level.Number - MysteryFrom) / 15); n++)
                    level.Cars[rng.Next(level.Cars.Length)].Mystery = true;
        }

        static List<Car> PlaceCars(Random rng, int width, int height, int count, int colors)
        {
            var placed = new List<Car>();
            var occupied = new bool[width, height];

            while (placed.Count < count)
            {
                Car best = null;
                int bestScore = -1, found = 0;
                for (int tries = 0; tries < 600 && found < 6; tries++)
                {
                    var car = new Car
                    {
                        Id = placed.Count,
                        Length = rng.Next(5) == 0 ? 3 : 2,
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
                best.Capacity = best.Length == 3 ? 10 : rng.Next(2) == 0 ? 4 : 6;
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
                bool canPark = next < level.Solution.Length && parked.Count < level.Slots;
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
