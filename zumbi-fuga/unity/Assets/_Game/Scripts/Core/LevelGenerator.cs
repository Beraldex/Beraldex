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
        public const int LevelCount = 40;
        public const int HiddenFrom = 6, LockFrom = 9, ZombieFrom = 12;
        const int HordeMargin = 3;

        public static Level Generate(int number)
        {
            int width = number <= 5 ? 5 : number <= 12 ? 6 : 7;
            int height = number <= 5 ? 6 : number <= 12 ? 7 : 8;
            int cars = Math.Min(5 + number, 22);
            int colors = Math.Min(3 + (number - 1) / 5, 6);
            double parkEarly = Math.Min(0.2 + number * 0.02, 0.55); // mais alto = mais planejamento

            for (int attempt = 0; attempt < 100; attempt++)
            {
                var rng = new Random(number * 1000 + attempt);
                var placed = PlaceCars(rng, width, height, cars, colors);
                var level = new Level
                {
                    Number = number,
                    Width = width,
                    Height = height,
                    Cars = placed.ToArray(),
                    Solution = Enumerable.Range(0, placed.Count).Reverse().ToArray()
                };
                level.Queue = BuildQueue(rng, level, parkEarly);
                level.HiddenQueue = number == HiddenFrom || (number > HiddenFrom && number % 3 == 0);
                AddObstacles(rng, level);

                var replay = new GameState(level);
                foreach (var id in level.Solution) replay.Tap(id);
                if (replay.Status != GameStatus.Won) continue;

                level.HordeLimit = number <= 3 ? 0 : replay.Horde + HordeMargin;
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
                for (int n = 0; n < 1 + (level.Number - LockFrom) / 10; n++)
                {
                    int p = 1 + rng.Next(order.Length - 1);
                    if (used.Add(order[p])) level.Cars[order[p]].KeyCarId = order[rng.Next(p)];
                }

            if (level.Number >= ZombieFrom)
                for (int n = 0; n < 1 + (level.Number - ZombieFrom) / 10; n++)
                {
                    int p = 2 + rng.Next(order.Length - 2);
                    if (used.Add(order[p])) level.Cars[order[p]].ZombieUntil = 1 + rng.Next(p);
                }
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
                bool canPark = next < level.Solution.Length && parked.Count < GameState.BaseSlots;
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
