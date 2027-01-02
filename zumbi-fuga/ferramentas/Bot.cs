using System;
using System.Collections.Generic;
using System.Linq;
using FugaLotada.Core;

/// <summary>Como o jogador simulado pensa.</summary>
sealed class Profile
{
    public string Name;
    /// <summary>Quantas jogadas olha à frente e quanto erra ao comparar.</summary>
    public int Depth;
    public double Noise;
    /// <summary>Chance de tocar num carro bloqueado sem perceber.</summary>
    public double Honk;
    /// <summary>Segue o aviso: com tantas vagas livres ou menos, evita ocupar mais uma, e prefere soltar a chave.</summary>
    public int Heeds;
    public bool Keys;

    public static readonly Profile Two = new Profile { Name = "duas jogadas", Depth = 2, Noise = 6 };
    public static readonly Profile One = new Profile { Name = "uma jogada", Depth = 1, Noise = 6 };
    public static readonly Profile Casual = new Profile { Name = "casual", Depth = 1, Noise = 20, Honk = .04 };
    public static readonly Profile[] All = { Two, One, Casual };
}

sealed class Tally
{
    public int Games, Wins, Jam, Horde, Combo;
    public readonly int[] Stars = new int[4];
    public double WinRate => (double)Wins / Games;

    public void Add(Tally o)
    {
        Games += o.Games; Wins += o.Wins; Jam += o.Jam; Horde += o.Horde; Combo += o.Combo;
        for (int i = 0; i < 4; i++) Stars[i] += o.Stars[i];
    }
}

/// <summary>
/// Jogadores simulados, sem ajudas. São uma régua para comparar fases, não pessoas de verdade.
/// </summary>
static class Bot
{
    public static double WinRate(Level level, int games, int sample = 0) => Measure(level, Profile.Two, games, sample).WinRate;

    /// <summary>As partidas dependem só da fase, da amostra e do número da partida, então se repetem iguais.</summary>
    public static Tally Measure(Level level, Profile profile, int games, int sample = 0)
    {
        var tally = new Tally { Games = games };
        for (int i = 0; i < games; i++)
        {
            var game = Play(level, profile, new Random(7919 * i + level.Number + sample * 100003));
            tally.Combo += game.BestCombo;
            if (game.Status == GameStatus.Won) { tally.Wins++; tally.Stars[game.Stars]++; }
            else if (game.Status == GameStatus.LostHorde) tally.Horde++;
            else tally.Jam++; // vagas cheias, ou nenhum carro pode sair
        }
        return tally;
    }

    public static GameState Play(Level level, Profile profile, Random rng)
    {
        var game = new GameState(level);
        while (game.Status == GameStatus.Playing)
        {
            if (profile.Honk > 0 && rng.NextDouble() < profile.Honk)
            {
                var blocked = level.Cars.Where(c => !game.HasLeft(c.Id) && !game.IsLocked(c.Id) && !game.HasZombie(c.Id) && !game.IsGated(c.Id) && !game.IsExitClear(c.Id)).ToList();
                if (blocked.Count > 0) { game.Tap(blocked[rng.Next(blocked.Count)].Id); continue; }
            }
            int best = Choose(game, profile, rng);
            if (best < 0) break;
            game.Tap(best);
        }
        return game;
    }

    /// <summary>O carro escolhido, ou -1 se nenhum pode sair. O estado volta a ser como era.</summary>
    public static int Choose(GameState game, Profile profile, Random rng)
    {
        int best = -1;
        double bestScore = double.MinValue;
        int free = game.OpenSlots - game.Slots.Count;
        foreach (var car in game.Level.Cars)
        {
            if (!CanMove(game, car.Id)) continue;
            game.Tap(car.Id);
            double advice = 0;
            if (free <= profile.Heeds)
            {
                if (game.OpenSlots - game.Slots.Count < free) advice -= 40;
                if (profile.Keys && game.Level.Cars.Any(c => c.KeyCarId == car.Id && !game.HasLeft(c.Id))) advice += 45;
            }
            double score = advice + Search(game, profile.Depth - 1) + profile.Noise * (rng.NextDouble() - rng.NextDouble());
            game.Undo();
            if (score > bestScore) { bestScore = score; best = car.Id; }
        }
        return best;
    }

    static bool CanMove(GameState game, int id) =>
        !game.HasLeft(id) && !game.IsLocked(id) && !game.HasZombie(id) && !game.IsGated(id) && game.IsExitClear(id);

    static double Search(GameState game, int depth)
    {
        if (depth == 0 || game.Status != GameStatus.Playing) return Value(game, false);
        double best = double.MinValue;
        foreach (var car in game.Level.Cars)
        {
            if (!CanMove(game, car.Id)) continue;
            game.Tap(car.Id);
            best = Math.Max(best, Search(game, depth - 1));
            game.Undo();
        }
        return best == double.MinValue ? Value(game, false) : best;
    }

    public static double Value(GameState game, bool open)
    {
        if (game.Status == GameStatus.Won) return 10000;
        // "open": o que vem depois não se sabe, então vagas cheias ainda não são uma derrota certa.
        if (game.Status == GameStatus.LostHorde || (!open && game.Status != GameStatus.Playing)) return -10000;
        int empty = 0;
        foreach (var p in game.Slots) empty += game.Level.Cars[p.CarId].Capacity - p.Filled;
        // Alarme prestes a disparar preocupa.
        foreach (var car in game.Level.Cars)
            if (game.HasAlarm(car.Id) && car.AlarmAt - game.CarsLeft <= 2) empty += 6;
        return game.Boarded * 0.5 - game.Horde * 10 - game.Slots.Count * 8 - empty * 0.5;
    }
}
