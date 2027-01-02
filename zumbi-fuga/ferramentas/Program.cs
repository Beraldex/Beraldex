using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FugaLotada.Core;

// Uso: dotnet run -c Release --project ferramentas            (só mede)
//      dotnet run -c Release --project ferramentas -- ajustar (recalibra e grava a tabela)
//      dotnet run -c Release --project ferramentas -- medir saida.csv   (fases 1 a 40, três perfis, 100 partidas cada)
//      dotnet run -c Release --project ferramentas -- economia ferramentas/referencia-40.csv   (o que as fases 1 a 40 rendem)
//      dotnet run -c Release --project ferramentas -- refugio           (com e sem visitas ao refúgio; missões especiais)
//      dotnet run -c Release --project ferramentas -- testar            (compara mudanças nas fases 10, 20, 30, 34 e 40)
if (args.Contains("ajustar")) Calibrate();
else if (args.Contains("criticas")) Dificuldade.SaveCritical(args.First(a => a.EndsWith(".csv")));
else if (args.Contains("decisoes")) Dificuldade.Decisions(int.Parse(args.Last()));
else if (args.Contains("alternativas")) Dificuldade.Alternatives(int.Parse(args.Last()));
else if (args.Contains("candidatas")) Dificuldade.Candidates(args.Where(a => a.Contains(':')));
else if (args.Contains("revisar")) Dificuldade.Review();
else if (args.Contains("dicas")) Dificuldade.Guides();
else if (args.Contains("trocar")) Dificuldade.Swap(args.Where(a => a.Contains(':')));
else if (args.Contains("carros")) Regioes.SaveCars();
else if (args.Contains("missoes")) { if (args.Length > 2) Regioes.Missions(args[^2], int.Parse(args[^1])); else Regioes.Missions(); }
else if (args.Contains("acontecimentos")) Regioes.Events();
else if (args.Contains("varredura")) Dificuldade.Sweep(args.First(a => a.EndsWith(".csv")));
else if (args.Contains("medir")) MeasureAll(args.Last());
else if (args.Contains("campanha")) Economia.Long(args.Last());
else if (args.Contains("refugio")) Economia.Compare();
else if (args.Contains("economia")) Economia.Save(args.Last());
else if (args.Contains("testar")) Experiments();
else if (args.Contains("estudar")) Study();
else if (args.Contains("avisos")) Hints();
else if (args.Contains("empates")) Ties();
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
    // Atenção: recalibrar tudo troca tabuleiros já publicados e perde a lista Old. Para mexer em poucas fases, use "trocar".
    File.WriteAllText("unity/Assets/_Game/Scripts/Core/TuningTable.cs",
        "namespace FugaLotada.Core\n{\n    public static partial class Tuning\n    {\n" +
        "        // facilidade, folga extra, semente (5 fases por linha)\n        static readonly int[] Table =\n        {\n" +
        string.Join("\n", rows) + "\n        };\n        static readonly int[] Old = { };\n    }\n}\n");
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

static void MeasureAll(string path)
{
    var lines = new System.Collections.Generic.List<string> { "perfil;fase;partidas;vitorias;lotacao;horda;combo_medio;estrelas1;estrelas2;estrelas3" };
    foreach (var profile in Profile.All)
    {
        var total = new Tally();
        var all = Enumerable.Range(1, 40).AsParallel().AsOrdered().Select(n => Bot.Measure(LevelGenerator.Generate(n), profile, 100)).ToArray();
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i];
            total.Add(t);
            lines.Add($"{profile.Name};{i + 1};{t.Games};{t.Wins};{t.Jam};{t.Horde};{(t.Combo / (double)t.Games).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)};{t.Stars[1]};{t.Stars[2]};{t.Stars[3]}");
        }
        Console.WriteLine($"{profile.Name,-14} vitórias {total.Wins}/{total.Games}  lotação {total.Jam}  horda {total.Horde}  combo médio {total.Combo / (double)total.Games:0.00}  estrelas 1/2/3: {total.Stars[1]}/{total.Stars[2]}/{total.Stars[3]}");
        Console.WriteLine("   % por fase: " + string.Join(" ", all.Select(t => t.Wins)));
    }
    File.WriteAllLines(path, lines);
}

static void Experiments()
{
    void Row(string name, Level level)
    {
        var r = Profile.All.Select(p => Bot.Measure(level, p, 500, 3)).ToArray();
        Console.WriteLine($"{name,-34}" + string.Join("  ", r.Select((t, i) => $"{Profile.All[i].Name}: {t.WinRate * 100,5:0.0}% (lot {t.Jam}, horda {t.Horde}, 3* {t.Stars[3]})")));
    }
    Level With(int n, Action<Level> change) { var level = LevelGenerator.Generate(n); change(level); return level; }
    foreach (int n in new[] { 10, 20, 30, 34, 40 })
    {
        var level = LevelGenerator.Generate(n);
        Row($"fase {n} (horda {level.HordeLimit}, meta {level.Par})", level);
        Row($"   horda +1", With(n, l => l.HordeLimit++));
        Row($"   vaga +1", With(n, l => l.Slots++));
    }
}

// Onde as partidas perdidas deixam de ter saída, e que carro causou isso.
static void Study()
{
    foreach (int n in new[] { 10, 20, 30, 34, 40 })
    foreach (var profile in new[] { Profile.Two, Profile.One })
    {
        var level = LevelGenerator.Generate(n);
        int lost = 0, stuck = 0, lastSpot = 0, warned = 0, found = 0;
        var fatal = new System.Collections.Generic.Dictionary<string, int>();
        var causes = new System.Collections.Generic.Dictionary<LossCause, int>();
        for (int i = 0; i < 200; i++)
        {
            var g = Bot.Play(level, profile, new Random(7919 * i + n + 3 * 100003));
            if (g.Status == GameStatus.Won) continue;
            lost++;
            if (g.Status == GameStatus.Playing) stuck++;
            var report = Advisor.Explain(g, 60000);
            causes[report.Cause] = causes.GetValueOrDefault(report.Cause) + 1;
            // Situação antes da última jogada
            var before = new GameState(level);
            for (int k = 0; k < g.Moves.Count - 1; k++) before.Tap(g.Moves[k]);
            if (before.OpenSlots - before.Slots.Count == 1) lastSpot++;
            if (Advisor.Hint(before) != null) warned++;
            if (report.BetterCar < 0) continue;
            found++;
            int bad = g.Moves[report.BetterMove - 1];
            string key = $"jogada {report.BetterMove}: soltou {bad} em vez de {report.BetterCar}";
            fatal[key] = fatal.GetValueOrDefault(key) + 1;
        }
        Console.WriteLine($"fase {n} {profile.Name}: {lost}/200 perdidas, sem carro livre {stuck}, na última vaga {lastSpot}, aviso com saída {warned}, saída achada até 6 jogadas antes {found}; " + string.Join(", ", causes.Select(c => c.Key + " " + c.Value)));
        foreach (var f in fatal.OrderByDescending(f => f.Value).Take(4)) Console.WriteLine($"      {f.Value,3}x {f.Key}");
    }
}

// O aviso ajuda? Compara quem ignora com quem segue.
static void Hints()
{
    foreach (int n in new[] { 14, 20, 26, 30, 34, 40 })
    {
        var level = LevelGenerator.Generate(n);
        foreach (var p in new[] { Profile.Two, Profile.One, Profile.Casual })
        {
            Profile Heed(int spots, bool keys) => new Profile { Name = "", Depth = p.Depth, Noise = p.Noise, Honk = p.Honk, Heeds = spots, Keys = keys };
            string R(Profile q) => $"{Bot.Measure(level, q, 400, 5).WinRate * 100,5:0.0}%";
            Console.WriteLine($"fase {n} {p.Name,-13} ignora {R(p)}  última vaga {R(Heed(1, false))}  duas vagas {R(Heed(2, false))}  última+chave {R(Heed(1, true))}  duas+chave {R(Heed(2, true))}");
        }
    }
}

// Quantos jogadores empatariam na semana? 300 simulados, de três níveis, com algumas tentativas por tabuleiro.
static void Ties()
{
    var levels = new Level[5];
    int week = Boards.WeekOf(DateTime.UtcNow);
    foreach (int tries in new[] { 1, 3, 8 })
    {
        var totals = new List<int>();
        for (int player = 0; player < 300; player++)
        {
            var random = new Random(player * 31 + tries);
            var profile = new[] { Profile.Two, Profile.One, Profile.Casual }[player % 3];
            int sum = 0;
            for (int b = 0; b < 5; b++)
            {
                var level = levels[b] ??= Boards.Weekly(week, b).Build();
                int best = 0;
                for (int t = 0; t < tries; t++) best = Math.Max(best, Boards.ScoreOf(Bot.Play(level, profile, random)).Total);
                sum += best;
            }
            totals.Add(sum);
        }
        var groups = totals.GroupBy(t => t).OrderByDescending(g => g.Count()).ToList();
        int max = totals.Max();
        Console.WriteLine($"{tries} tentativas: {groups.Count} pontuações diferentes em 300, maior empate {groups[0].Count()} ({groups[0].Key} pontos), no topo {totals.Count(t => t == max)} com {max}, zerados {totals.Count(t => t == 0)}");
    }
}
