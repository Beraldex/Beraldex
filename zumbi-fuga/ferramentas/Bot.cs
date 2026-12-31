using System;
using FugaLotada.Core;

/// <summary>
/// Jogador simulado: nunca toca em carro bloqueado, olha duas jogadas à frente e às vezes
/// escolhe mal. Não usa ajudas. É uma régua para comparar fases, não uma pessoa de verdade.
/// </summary>
static class Bot
{
    const int Depth = 2;
    const double Noise = 6;

    public static double WinRate(Level level, int games, int sample = 0)
    {
        int wins = 0;
        for (int i = 0; i < games; i++)
            if (Play(level, new Random(7919 * i + level.Number + sample * 100003))) wins++;
        return (double)wins / games;
    }

    static bool Play(Level level, Random rng)
    {
        var game = new GameState(level);
        while (game.Status == GameStatus.Playing)
        {
            int best = -1;
            double bestScore = double.MinValue;
            foreach (var car in level.Cars)
            {
                if (!CanMove(game, car.Id)) continue;
                game.Tap(car.Id);
                double score = Search(game, Depth - 1) + Noise * (rng.NextDouble() - rng.NextDouble());
                game.Undo();
                if (score > bestScore) { bestScore = score; best = car.Id; }
            }
            if (best < 0) return false;
            game.Tap(best);
        }
        return game.Status == GameStatus.Won;
    }

    static bool CanMove(GameState game, int id) =>
        !game.HasLeft(id) && !game.IsLocked(id) && !game.HasZombie(id) && !game.IsGated(id) && game.IsExitClear(id);

    static double Search(GameState game, int depth)
    {
        if (depth == 0 || game.Status != GameStatus.Playing) return Score(game);
        double best = double.MinValue;
        foreach (var car in game.Level.Cars)
        {
            if (!CanMove(game, car.Id)) continue;
            game.Tap(car.Id);
            best = Math.Max(best, Search(game, depth - 1));
            game.Undo();
        }
        return best == double.MinValue ? Score(game) : best;
    }

    static double Score(GameState game)
    {
        if (game.Status == GameStatus.Won) return 10000;
        if (game.Status != GameStatus.Playing) return -10000;
        int empty = 0;
        foreach (var p in game.Slots) empty += game.Level.Cars[p.CarId].Capacity - p.Filled;
        // Alarme prestes a disparar preocupa.
        foreach (var car in game.Level.Cars)
            if (game.HasAlarm(car.Id) && car.AlarmAt - game.CarsLeft <= 2) empty += 6;
        return game.Boarded * 0.5 - game.Horde * 10 - game.Slots.Count * 8 - empty * 0.5;
    }
}
