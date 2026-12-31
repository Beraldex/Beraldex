using System;

namespace FugaLotada.Core
{
    /// <summary>
    /// Os tabuleiros das missões do refúgio, fora da campanha. São sempre iguais, e a solução guardada passa
    /// pelas regras reais antes de a missão ser aceita.
    /// </summary>
    public static class SpecialMission
    {
        public static Level Build(Special mission)
        {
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
