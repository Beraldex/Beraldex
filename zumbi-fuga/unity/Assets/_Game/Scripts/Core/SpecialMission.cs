using System;

namespace FugaLotada.Core
{
    /// <summary>
    /// Os tabuleiros das missões do refúgio, fora da campanha. São sempre iguais, e a solução guardada passa
    /// pelas regras reais antes de a missão ser aceita.
    /// </summary>
    public static class SpecialMission
    {
        /// <summary>shift: experimenta outras sementes (só as ferramentas usam).</summary>
        public static Level Build(Special mission, int shift = 0)
        {
            if (Progress.IsDistrict(mission)) return District(mission, shift * 200);
            switch (mission)
            {
                case Special.Ambulance: return Ambulance();
                // Max: curta e sem horda. O carro marcado é o último a sair; o cachorro está atrás dele.
                case Special.Max: return Make(mission, 3, new Tune(1, 0, 6000), 3, level => { level.HordeLimit = 0; level.Marked = level.Solution[level.Solution.Length - 1]; });
                // Escolta: a horda aguenta poucos barulhos, e o Marcos está no meio da fila.
                case Special.Escort: return Make(mission, 19, new Tune(2, 0, 6100), 43, level => { level.HordeLimit = level.Par + 3; level.Guest = level.Queue.Length * 3 / 5; });
                // Rádio: evacuação noturna. Só as primeiras cores aparecem.
                case Special.Radio: return Make(mission, 16, new Tune(3, 0, 6200), 86, level => { level.HiddenQueue = true; level.VisibleQueue = 4; level.HordeLimit = level.Par + 4; level.Guest = level.Queue.Length / 2; });
                // Pedidos do rádio: hospital apertado, estrada com muitos carros e evacuação noturna no centro.
                case Special.CallHospital: return Make(mission, 14, new Tune(2, 0, 6400), 13, level => { level.HiddenQueue = false; level.HordeLimit = level.Par + 3; });
                case Special.CallRoad: return Make(mission, 18, new Tune(2, 0, 6500), 86, level => { level.HiddenQueue = false; level.HordeLimit = level.Par + 6; });
                case Special.CallNight: return Make(mission, 11, new Tune(2, 0, 6600), 33, level => { level.HiddenQueue = true; level.VisibleQueue = 3; level.HordeLimit = level.Par + 4; });
                // Treinos dos moradores: curtos, um tabuleiro para cada um.
                case Special.TrainNando: case Special.TrainHelena: case Special.TrainJoao: case Special.TrainMarcos: case Special.TrainSofia: case Special.TrainMax:
                    int who = mission - Special.TrainNando;
                    return Make(mission, 6 + who % 4, new Tune(1 + who % 2, 0, 6700 + who * 100), 35, level => { level.HiddenQueue = false; level.HordeLimit = mission == Special.TrainMax ? 0 : level.Par + 3; });
                // Treino: poucos carros e quase nenhuma folga para barulho.
                default: return Make(mission, 9, new Tune(2, 0, 6300), 35, level => { level.HiddenQueue = false; level.HordeLimit = level.Par + 2; });
            }
        }

        static Level Make(Special mission, int model, Tune tune, int place, Action<Level> change)
        {
            var level = LevelGenerator.Generate(model, tune);
            level.Number = place; // só escolhe o cenário
            level.Hard = level.Mega = false;
            change(level);
            if (!Works(level)) throw new InvalidOperationException("Missão sem solução: " + mission);
            return level;
        }

        /// <summary>O que um tabuleiro das regiões mantém do modelo; o resto sai, e o barulho da solução é contado de novo.</summary>
        [Flags] enum Keep { None = 0, Key = 1, Zombie = 2, Mystery = 4, Alarm = 8, Gate = 16, Closed = 32, Thunder = 64, Dark = 128 }

        static Level Shaped(Special mission, int model, int ease, int seed, int place, int spare, Keep keep, Action<Level> change = null)
        {
            var level = LevelGenerator.Generate(model, new Tune(ease, 0, seed));
            foreach (var car in level.Cars)
            {
                if ((keep & Keep.Key) == 0) car.KeyCarId = -1;
                if ((keep & Keep.Zombie) == 0) car.ZombieUntil = 0;
                if ((keep & Keep.Mystery) == 0) car.Mystery = false;
                if ((keep & Keep.Alarm) == 0) car.AlarmAt = 0;
            }
            if ((keep & Keep.Gate) == 0) level.GateUntil = 0;
            if ((keep & Keep.Closed) == 0) level.SlotOpensAt = 0;
            if ((keep & Keep.Thunder) == 0) level.ThunderEvery = 0;
            level.HiddenQueue = (keep & Keep.Dark) != 0;
            level.Number = place; // só escolhe o cenário
            level.Hard = level.Mega = false;
            change?.Invoke(level);
            level.HordeLimit = 0;
            var replay = new GameState(level);
            foreach (int id in level.Solution) replay.Tap(id);
            level.Par = replay.Horde;
            level.HordeLimit = spare < 0 ? 0 : level.Par + spare;
            if (!Works(level)) throw new InvalidOperationException("Missão sem solução: " + mission);
            return level;
        }

        public static int[] Spread(Level level, int count)
        {
            var group = new int[count];
            for (int i = 0; i < count; i++) group[i] = level.Queue.Length * (i + 1) / (count + 1);
            return group;
        }

        static int[] Cars(Level level, Predicate<Car> test) => Array.ConvertAll(Array.FindAll(level.Cars, test), c => c.Id);

        /// <summary>Os tabuleiros das regiões. Os números mudam a aparência e a folga, nunca as regras.</summary>
        static Level District(Special mission, int s)
        {
            switch (mission)
            {
                case Special.Families: return Shaped(mission, 23, 1, 7400 + s, 21, 5, Keep.Key, l => l.Group = Spread(l, 4));
                case Special.Convoy: return Shaped(mission, 46, 1, 7500 + s, 66, 5, Keep.Key, l => l.Flagged = Cars(l, c => c.Length == 3));
                case Special.RouteHill: return Shaped(mission, 44, 2, 8000 + s, 86, 4, Keep.Key | Keep.Alarm, l => l.Group = Spread(l, 1));
                case Special.RouteRiver: return Shaped(mission, 57, 1, 7900 + s, 116, -1, Keep.Closed | Keep.Key, l => l.Group = Spread(l, 1));
                case Special.Corridor: return Shaped(mission, 48, 1, 8400 + s, 41, 4, Keep.Gate | Keep.Key, l => l.Flagged = Cars(l, c => c.Facing == l.GateSide));
                case Special.DrillKeys: return Shaped(mission, 32, 3, 8100 + s, 46, 6, Keep.Key);
                case Special.DrillSpots: return Shaped(mission, 40, 3, 7600 + s, 45, 6, Keep.None);
                case Special.DrillAlarm: return Shaped(mission, 32, 3, 7700 + s, 44, 6, Keep.Alarm);
                case Special.LastPass: return Shaped(mission, 60, 2, 7800 + s, 91, 5, Keep.Gate | Keep.Key | Keep.Zombie | Keep.Closed, l => l.Group = Spread(l, 3));
                // Pesquisas: barulho, espaço e visão, três tabuleiros pequenos para cada uma.
                case Special.Noise1: return Shaped(mission, 8, 1, 7900 + s, 11, 2, Keep.None);
                case Special.Noise2: return Shaped(mission, 11, 1, 8000 + s, 12, 2, Keep.None);
                case Special.Noise3: return Shaped(mission, 33, 4, 8100 + s, 13, 3, Keep.Alarm);
                case Special.Space1: return Shaped(mission, 40, 4, 8200 + s, 14, -1, Keep.None);
                case Special.Space2: return Shaped(mission, 57, 4, 8300 + s, 15, -1, Keep.Closed);
                case Special.Space3: return Shaped(mission, 9, 0, 8400 + s, 16, -1, Keep.Key);
                case Special.Sight1: return Shaped(mission, 9, 1, 8500 + s, 17, -1, Keep.Dark);
                case Special.Sight2: return Shaped(mission, 29, 3, 8600 + s, 18, -1, Keep.Mystery);
                case Special.Sight3: return Shaped(mission, 26, 4, 8700 + s, 19, 6, Keep.Dark | Keep.Mystery);
                case Special.Thunder: return Shaped(mission, 66, 3, 8800 + s, 121, 3, Keep.Thunder);
                case Special.Silence: return Shaped(mission, 56, 3, 10100 + s, 12, 4, Keep.Key);
                case Special.Sim1: return Shaped(mission, 72, 4, 9000 + s, 1, 6, Keep.Closed);
                case Special.Sim2: return Shaped(mission, 64, 4, 9100 + s, 2, 6, Keep.Zombie | Keep.Key);
                case Special.Sim3: return Shaped(mission, 54, 2, 9200 + s, 3, 6, Keep.Gate);
                // À noite, com poucas cores à vista; os símbolos ficam ligados durante a missão.
                case Special.Night: return Shaped(mission, 80, 2, 9300 + s, 31, 6, Keep.Dark | Keep.Key, l => l.VisibleQueue = 4);
                case Special.Joint: return Shaped(mission, 70, 2, 10000 + s, 98, 5, Keep.Key | Keep.Alarm | Keep.Gate, l => l.Group = Spread(l, 2));
                case Special.Rail: return Shaped(mission, 55, 1, 9500 + s, 93, 6, Keep.Key | Keep.Closed, l => l.Group = Spread(l, 5));
                default: throw new InvalidOperationException("Missão sem tabuleiro: " + mission);
            }
        }

        static bool Works(Level level)
        {
            var game = new GameState(level);
            foreach (int id in level.Solution) game.Tap(id);
            return game.Status == GameStatus.Won && game.Stars == 3;
        }

        /// <summary>A ambulância é uma van com alarme: precisa sair antes de a sirene atrair a horda.</summary>
        public static Level Ambulance()
        {
            for (int seed = 5000; seed < 5200; seed += 200)
            {
                var level = LevelGenerator.Generate(14, new Tune(1, 1, seed));
                var order = level.Solution;
                for (int p = order.Length / 2; p < order.Length - 2; p++)
                {
                    var car = level.Cars[order[p]];
                    if (car.Capacity != 6 || car.KeyCarId >= 0 || car.ZombieUntil > 0) continue;
                    car.AlarmAt = p + 3;
                    level.Ambulance = car.Id;
                    level.HiddenQueue = false;
                    if (Works(level)) return level;
                    car.AlarmAt = 0;
                }
            }
            throw new InvalidOperationException("Missão da ambulância sem solução");
        }
    }
}
