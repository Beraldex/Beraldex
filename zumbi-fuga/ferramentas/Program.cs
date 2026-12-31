using System;
using System.IO;
using System.Linq;
using FugaLotada.Core;

// Uso: dotnet run -c Release --project ferramentas            (só mede)
//      dotnet run -c Release --project ferramentas -- ajustar (recalibra e grava a tabela)
if (args.Contains("ajustar")) Calibrate();
else Report();

static double Target(int n)
{
    if (n <= 3) return 1.0;
    if (LevelGenerator.IsHard(n - 1)) return 0.95;                 // respiro
    // Depois da fase 100, a dificuldade sobe dentro de cada dezena e volta a aliviar na seguinte.
    double t = n > 100 ? 0.80 - n % 10 * 0.02 - Math.Min(0.08, n / 1000.0 * 0.08) - (LevelGenerator.IsHard(n) ? 0.12 : 0)
        : n <= 10 ? 0.95
        : n <= 20 ? 0.90 - (n - 10) * 0.01
        : n <= 40 ? 0.80 - (n - 20) * 0.005
        : n <= 70 ? 0.70 - (n - 40) * 0.0033
        : 0.60 - (n - 70) * 0.0033;
    return LevelGenerator.IsHard(n) ? t - 0.25 : t;
}

static void Calibrate()
{
    var chosen = Enumerable.Range(1, LevelGenerator.LevelCount).AsParallel().AsOrdered().Select(n =>
    {
        var best = new Tune(0, 0, 0);
        double bestError = double.MaxValue;
        foreach (int ease in new[] { 0, 1, 2, 3, 4 })
        foreach (int margin in new[] { 0, 1, -1, 2 })
        for (int seed = 0; seed < 12; seed++)
        {
            if (bestError <= 0.06) return best;
            var tune = new Tune(ease, margin, seed);
            var level = LevelGenerator.Generate(n, tune);
            double error = Math.Abs(Bot.WinRate(level, 20) - Target(n));
            if (error > 0.15) { if (error < bestError) { best = tune; bestError = error; } continue; }
            // Confirma com outra amostra, para não escolher só por sorte.
            error = Math.Abs((Bot.WinRate(level, 20) + Bot.WinRate(level, 40, 1) * 2) / 3 - Target(n));
            if (error < bestError) { best = tune; bestError = error; }
        }
        return best;
    }).ToArray();

    var rows = chosen.Chunk(5).Select(row => "            " + string.Join("  ", row.Select(t => $"{t.Ease},{t.ExtraMargin},{t.Seed},")));
    File.WriteAllText("unity/Assets/_Game/Scripts/Core/TuningTable.cs",
        "namespace FugaLotada.Core\n{\n    public static partial class Tuning\n    {\n" +
        "        // facilidade, folga extra, semente (5 fases por linha)\n        static readonly int[] Table =\n        {\n" +
        string.Join("\n", rows) + "\n        };\n    }\n}\n");
    Console.WriteLine("Tabela gravada. Rode de novo sem argumentos para medir.");
}

static void Report()
{
    // Amostra diferente da usada na calibração.
    var rates = Enumerable.Range(1, LevelGenerator.LevelCount).AsParallel().AsOrdered()
        .Select(n => Bot.WinRate(LevelGenerator.Generate(n), 60, 7)).ToArray();
    for (int i = 0; i < rates.Length; i += 10)
        Console.WriteLine($"{i + 1,4}-{i + 10,4}: " + string.Join(" ", rates.Skip(i).Take(10).Select(r => $"{r * 100,3:0}")));
    var off = rates.Select((r, i) => Math.Abs(r - Target(i + 1))).ToArray();
    Console.WriteLine($"erro médio {off.Average() * 100:0.0} pontos; fases a mais de 20 pontos do alvo: {off.Count(e => e > 0.2)}");
}
