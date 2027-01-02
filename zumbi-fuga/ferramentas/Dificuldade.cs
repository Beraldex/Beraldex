using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using FugaLotada.Core;

/// <summary>
/// Três jeitos de jogar, com as mesmas sementes em todas as comparações. "atento" planeja duas jogadas, mas só
/// com o que uma pessoa vê: as cores visíveis da fila, os carros parados e os que podem sair (um carro coberto mostra a cor quando a saída abre).
/// "uma" e "duas" experimentam a jogada no estado real, então enxergam consequências que a pessoa não conhece.
/// Nenhum deles é uma pessoa: servem para comparar fases, não para prever quem continua jogando.
/// </summary>
static class Dificuldade
{
    public static readonly string[] Ways = { "fila", "atento", "uma", "duas" };
    public static readonly int[] Critical = { 40, 60, 70, 80, 90, 100 };

    /// <summary>"guiado" joga como "atento" e segue até três dicas.</summary>
    public static GameState Play(Level level, string way, int i)
    {
        var rng = new Random(7919 * i + level.Number + 1700051);
        if (way == "uma") return Bot.Play(level, Profile.One, rng);
        if (way == "duas") return Bot.Play(level, Profile.Two, rng);
        var g = new GameState(level);
        int tips = way == "guiado" ? Balance.GuideTips : 0;
        while (g.Status == GameStatus.Playing)
        {
            int point = tips > 0 ? Guide.Point(g) : -1;
            if (point >= 0) { tips--; g.Tap(point); continue; }
            if (way == "atento" || way == "guiado")
            {
                int id = Plan(Imagine(g), rng);
                if (id < 0) break;
                g.Tap(id);
                continue;
            }
            int best = -1;
            double high = double.MinValue;
            foreach (var car in level.Cars)
            {
                if (!Advisor.CanMove(g, car.Id)) continue;
                double score = Front(g, car) + rng.NextDouble();
                if (score > high) { high = score; best = car.Id; }
            }
            if (best < 0) break;
            g.Tap(best);
        }
        return g;
    }

    static int Seen(GameState g) => Math.Min(g.QueueLength - g.Boarded, g.Level.HiddenQueue ? g.Level.VisibleQueue : 12);

    /// <summary>Só olha quem está na frente da fila, como no teste externo de 31/12/2026.</summary>
    static double Front(GameState g, Car car)
    {
        int k = 0, seen = Math.Min(Seen(g), 5);
        while (k < seen && g.ColorAt(g.Boarded + k) == car.Color) k++;
        return (k > 0 ? 10 : 0) + (k >= car.Capacity ? 3 : 0) + (g.HasAlarm(car.Id) ? 2 : 0);
    }

    /// <summary>
    /// O mesmo estado, com a fila só até onde se vê: depois disso, ninguém conhecido. Planejar aqui não revela nada escondido.
    /// </summary>
    static GameState Imagine(GameState g)
    {
        var l = g.Level;
        var queue = (int[])l.Queue.Clone();
        for (int i = g.Boarded + Seen(g); i < queue.Length; i++) queue[i] = -1;
        var copy = new GameState(new Level
        {
            Number = l.Number, Width = l.Width, Height = l.Height, Cars = l.Cars, Queue = queue, HordeLimit = l.HordeLimit, Slots = l.Slots, SlotOpensAt = l.SlotOpensAt,
            GateSide = l.GateSide, GateUntil = l.GateUntil, ThunderEvery = l.ThunderEvery, Par = l.Par, Solution = l.Solution
        });
        foreach (int id in g.Moves) copy.Tap(id);
        return copy;
    }

    static int Plan(GameState g, Random rng)
    {
        int best = -1;
        double high = double.MinValue;
        foreach (var car in g.Level.Cars)
        {
            if (!Advisor.CanMove(g, car.Id)) continue;
            g.Tap(car.Id);
            double score = Ahead(g, 1) + 6 * (rng.NextDouble() - rng.NextDouble());
            g.Undo();
            if (score > high) { high = score; best = car.Id; }
        }
        return best;
    }

    /// <summary>Quando a parte visível da fila acaba, para de imaginar: não há como saber quem vem, e nenhum carro a mais precisa sair.</summary>
    static double Ahead(GameState g, int depth)
    {
        bool end = g.Boarded < g.QueueLength && g.ColorAt(g.Boarded) < 0;
        if (end) return Bot.Value(g, true) - (g.OpenSlots <= g.Slots.Count ? 60 : 0);
        if (depth == 0 || g.Status != GameStatus.Playing) return Bot.Value(g, false);
        double best = double.MinValue;
        foreach (var car in g.Level.Cars)
        {
            if (!Advisor.CanMove(g, car.Id)) continue;
            g.Tap(car.Id);
            best = Math.Max(best, Ahead(g, depth - 1));
            g.Undo();
        }
        return best == double.MinValue ? Bot.Value(g, false) : best;
    }

    public struct Result
    {
        public int Games, Wins, Jam, Horde, Stuck, Three, Moves;
        public double Rate => 100.0 * Wins / Games;
    }

    public static Result Measure(Level level, string way, int games, int from = 0)
    {
        var r = new Result { Games = games };
        for (int i = from; i < from + games; i++)
        {
            var g = Play(level, way, i);
            r.Moves += g.Moves.Count;
            if (g.Status == GameStatus.Won) { r.Wins++; if (g.Stars == 3) r.Three++; }
            else if (g.Status == GameStatus.LostHorde) r.Horde++;
            else if (g.Status == GameStatus.LostJam) r.Jam++;
            else r.Stuck++;
        }
        return r;
    }

    public static Level With(int n, int extra) { var l = LevelGenerator.Generate(n); l.Slots += extra; return l; }
    /// <summary>Vitórias dos quatro robôs em um tabuleiro, numa linha só.</summary>
    public static string Quick(Level level, int games = 100) =>
        string.Join("  ", new[] { "fila", "atento", "uma", "duas" }.Select(w => w + " " + F(Measure(level, w, games).Wins * 100.0 / games)));

    static string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>-- criticas saida.csv [partidas]: as seis fases do diagnóstico, com e sem a vaga a mais.</summary>
    public static void SaveCritical(string path, int games = 300)
    {
        var rows = new List<string> { "fase;vagas_a_mais;estrategia;partidas;vitorias;lotacao;sem_saida;horda;tres_estrelas;jogadas_medias" };
        var all = (from n in Critical from e in new[] { 0, 1 } from w in Ways select (n, e, w)).AsParallel().AsOrdered()
            .Select(x => (x, r: Measure(With(x.n, x.e), x.w, games))).ToList();
        foreach (var (x, r) in all)
            rows.Add($"{x.n};{x.e};{x.w};{r.Games};{r.Wins};{r.Jam};{r.Stuck};{r.Horde};{r.Three};{F((double)r.Moves / r.Games)}");
        File.WriteAllLines(path, rows);
        foreach (int n in Critical)
            Console.WriteLine($"fase {n,3}: " + string.Join("   ", new[] { 0, 1 }.Select(e => $"+{e} vaga: " + string.Join(" ", Ways.Select(w => $"{w} {F(all.First(a => a.x == (n, e, w)).r.Rate),5}%")))));
    }

    /// <summary>-- varredura saida.csv [partidas]: todas as fases.</summary>
    public static void Sweep(string path, int games = 30)
    {
        var ways = new[] { "atento", "uma", "duas" };
        var all = Enumerable.Range(1, LevelGenerator.LevelCount).AsParallel().AsOrdered().Select(n =>
        {
            var l = LevelGenerator.Generate(n);
            int many = n <= 100 ? Math.Max(games, 100) : games;
            return (n, l, r: ways.Select(w => Measure(l, w, many)).ToArray());
        }).ToList();
        var rows = new List<string> { "fase;dificil;gigante;vagas;carros;pessoas;cores;fila_escondida;meta;limite;acontecimentos;" + string.Join(";", ways.Select(w => $"{w}_partidas;{w}_vitorias;{w}_lotacao;{w}_sem_saida;{w}_horda;{w}_tres_estrelas")) };
        foreach (var (n, l, r) in all)
            rows.Add($"{n};{(l.Hard ? 1 : 0)};{(l.Mega ? 1 : 0)};{l.Slots};{l.Cars.Length};{l.Queue.Length};{l.Queue.Distinct().Count()};{(l.HiddenQueue ? l.VisibleQueue : 0)};{l.Par};{l.HordeLimit};{string.Join("+", LevelGenerator.ChallengesOf(n).OrderBy(c => c))};"
                + string.Join(";", r.Select(t => $"{t.Games};{t.Wins};{t.Jam};{t.Stuck};{t.Horde};{t.Three}")));
        File.WriteAllLines(path, rows);

        for (int w = 0; w < ways.Length; w++)
        {
            var worst = all.OrderBy(a => a.r[w].Rate).Take(20);
            Console.WriteLine($"20 piores, {ways[w]}: " + string.Join(", ", worst.Select(a => $"{a.n} ({a.r[w].Rate:0}%, {(a.r[w].Horde > a.r[w].Jam + a.r[w].Stuck ? "horda" : "lotação")})")));
        }
        int two = 2;
        var drops = new List<string>(); var runs = new List<string>(); var odd = new List<string>();
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i];
            if (!a.l.Hard && a.r[two].Rate < 30) odd.Add($"{a.n} ({a.r[two].Rate:0}%)");
            if (i + 2 < all.Count && all.Skip(i).Take(3).All(x => x.r[two].Rate < 45) && (i == 0 || all[i - 1].r[two].Rate >= 45))
                runs.Add($"{a.n}+{all.Skip(i).TakeWhile(x => x.r[two].Rate < 45).Count() - 1}");
            if (i > 0 && !a.l.Hard && !all[i - 1].l.Hard && all[i - 1].r[two].Rate - a.r[two].Rate > 45) drops.Add($"{all[i - 1].n}→{a.n} ({all[i - 1].r[two].Rate:0}→{a.r[two].Rate:0})");
        }
        Console.WriteLine($"comuns abaixo de 30% (duas): {odd.Count}: " + string.Join(", ", odd));
        Console.WriteLine($"três ou mais seguidas abaixo de 45%: {runs.Count}: " + string.Join(", ", runs));
        Console.WriteLine($"quedas de mais de 45 pontos entre comuns: {drops.Count}: " + string.Join(", ", drops));
        Console.WriteLine("média por centena (atento/uma/duas): " + string.Join("  ", all.Chunk(100).Select(c => string.Join("/", Enumerable.Range(0, 3).Select(w => $"{c.Average(x => x.r[w].Rate):0}")))));
    }

    /// <summary>-- decisoes 60: onde as partidas perdidas deixam de ter saída, quantas opções boas havia e se dava para ver.</summary>
    public static void Decisions(int n, int games = 200, Level level = null)
    {
        level ??= LevelGenerator.Generate(n);
        foreach (var way in new[] { "atento", "duas" })
        {
            var rows = Enumerable.Range(0, games).AsParallel().AsOrdered().Select(i =>
            {
                var g = Play(level, way, i);
                if (g.Status == GameStatus.Won) return null;
                // O primeiro toque depois do qual não se acha mais saída.
                var s = new GameState(level);
                for (int k = 0; k < g.Moves.Count; k++)
                {
                    var next = s.Clone(); next.Tap(g.Moves[k]);
                    if (next.Status == GameStatus.Won || (next.Status == GameStatus.Playing && Advisor.Solve(next, 20000) != null)) { s = next; continue; }
                    var open = level.Cars.Where(c => Advisor.CanMove(s, c.Id)).Select(c => c.Id).ToList();
                    var good = open.Where(id => { var t = s.Clone(); t.Tap(id); return t.Status == GameStatus.Won || (t.Status == GameStatus.Playing && Advisor.Solve(t, 20000) != null); }).ToList();
                    int free = s.OpenSlots - s.Slots.Count, front = s.ColorAt(s.Boarded);
                    bool seen = good.Any(id => level.Cars[id].Color == front);
                    return new { move = k + 1, lost = g.Moves.Count, free, open = open.Count, good = good.Count, bad = g.Moves[k], front = level.Cars[g.Moves[k]].Color == front, seen };
                }
                return null;
            }).Where(x => x != null).ToList();
            if (rows.Count == 0) { Console.WriteLine($"fase {n} {way}: nenhuma derrota explicada"); continue; }
            Console.WriteLine($"fase {n} {way}: {rows.Count} derrotas; erro na jogada {F(rows.Average(r => r.move))}, perdeu na {F(rows.Average(r => r.lost))}; vagas livres no erro {F(rows.Average(r => r.free))}; opções {F(rows.Average(r => r.open))}, boas {F(rows.Average(r => r.good))}; uma boa era da cor da frente em {100 * rows.Count(r => r.seen) / rows.Count}%; o erro foi um carro da cor da frente em {100 * rows.Count(r => r.front) / rows.Count}%");
            foreach (var t in rows.GroupBy(r => (r.move, r.bad)).OrderByDescending(x => x.Count()).Take(5))
                Console.WriteLine($"     {t.Count(),3}x jogada {t.Key.move}: carro {t.Key.bad}, {t.First().good} de {t.First().open} opções serviam, faltavam {F(t.Average(r => r.lost - r.move))} jogadas para perder");
        }
    }

    /// <summary>-- alternativas 60: outras sementes com a mesma mecânica, ordenadas pelo jogador que só usa o que vê.</summary>
    public static void Alternatives(int n, int seeds = 60)
    {
        var now = Tuning.For(n);
        var list = new List<Tune>();
        for (int ease = 0; ease <= Math.Max(2, now.Ease); ease++)
            for (int seed = 0; seed < seeds; seed++) list.Add(new Tune(ease, now.ExtraMargin, seed));
        var found = list.AsParallel().AsOrdered().Select(t =>
        {
            Level l;
            try { l = LevelGenerator.Generate(n, t); } catch (InvalidOperationException) { return null; }
            return new { t, l, print = Boards.Print(l), see = Measure(l, "atento", 60), two = Measure(l, "duas", 60), one = Measure(l, "uma", 60) };
        }).Where(x => x != null).GroupBy(x => x.print).Select(x => x.First()).ToList();
        Console.WriteLine($"fase {n}: agora {now.Ease},{now.ExtraMargin},{now.Seed}; {found.Count} tabuleiros");
        foreach (var x in found.Where(x => x.two.Rate >= 35 && x.two.Rate <= 62 && x.see.Rate >= 30 && x.see.Rate <= 65).OrderBy(x => Math.Abs(x.see.Rate - 45) + Math.Abs(x.two.Rate - 45)).Take(12))
            Console.WriteLine($"   {x.t.Ease},{x.t.ExtraMargin},{x.t.Seed}: atento {F(x.see.Rate)} uma {F(x.one.Rate)} duas {F(x.two.Rate)}  carros {x.l.Cars.Length} pessoas {x.l.Queue.Length} meta {x.l.Par} cadeados {x.l.Cars.Count(c => c.KeyCarId >= 0)} alarmes {x.l.Cars.Count(c => c.AlarmAt > 0)} zumbis {x.l.Cars.Count(c => c.ZombieUntil > 0)} portão {x.l.GateUntil} vaga {x.l.SlotOpensAt} trovão {x.l.ThunderEvery}");
    }

    /// <summary>-- candidatas 60:1,0,34 60:0,0,27: 300 partidas e as decisões de cada candidata, com as mesmas sementes.</summary>
    public static void Candidates(IEnumerable<string> args)
    {
        foreach (var a in args)
        {
            int n = int.Parse(a.Split(':')[0]);
            var t = a.Split(':')[1].Split(',').Select(int.Parse).ToArray();
            var l = LevelGenerator.Generate(n, new Tune(t[0], t[1], t[2]));
            Console.WriteLine($"== {a}  carros {l.Cars.Length} pessoas {l.Queue.Length} meta {l.Par} limite {l.HordeLimit}  " + string.Join(" ", Ways.Select(w => { var r = Measure(l, w, 300); return $"{w} {F(r.Rate)}% (3* {r.Three}, horda {r.Horde}, {F(r.Moves / 300.0)} jogadas)"; })));
            Decisions(n, 200, l);
        }
    }

    /// <summary>-- dicas: as fases difíceis até a 150 com a dica guiada e com a vaga, na mesma ordem de sorteios.</summary>
    public static void Guides()
    {
        foreach (int n in Enumerable.Range(4, 12).Select(x => x * 10))
        {
            Console.WriteLine($"fase {n,3}: sozinho {F(Measure(With(n, 0), "atento", 300).Rate),5}%  com dica {F(Measure(With(n, 0), "guiado", 300).Rate),5}%  com vaga {F(Measure(With(n, 1), "atento", 300).Rate),5}%");
        }
    }

    static string Row(IEnumerable<Tune> row) => "            " + string.Join("  ", row.Select(t => $"{t.Ease},{t.ExtraMargin},{t.Seed},"));

    /// <summary>-- trocar 60:1,0,34 ...: troca só essas fases na tabela gerada e guarda como eram em Tuning.Old.</summary>
    public static void Swap(IEnumerable<string> args)
    {
        var now = Enumerable.Range(1, LevelGenerator.LevelCount).Select(Tuning.For).ToArray();
        var old = Enumerable.Range(1, LevelGenerator.LevelCount).Where(n => Tuning.TryOld(n, out _)).ToDictionary(n => n, n => { Tuning.TryOld(n, out var t); return t; });
        foreach (var a in args)
        {
            int n = int.Parse(a.Split(':')[0]);
            var t = a.Split(':')[1].Split(',').Select(int.Parse).ToArray();
            if (!old.ContainsKey(n)) old[n] = now[n - 1]; // vale sempre a primeira publicada
            now[n - 1] = new Tune(t[0], t[1], t[2]);
        }
        File.WriteAllText("unity/Assets/_Game/Scripts/Core/TuningTable.cs",
            "namespace FugaLotada.Core\n{\n    public static partial class Tuning\n    {\n        // facilidade, folga extra, semente (5 fases por linha)\n        static readonly int[] Table =\n        {\n"
            + string.Join("\n", now.Chunk(5).Select(Row)) + "\n        };\n\n        // fase, facilidade, folga extra, semente, como eram até a versão 5.2\n        static readonly int[] Old =\n        {\n"
            + string.Join("\n", old.OrderBy(o => o.Key).Select(o => $"            {o.Key}, {o.Value.Ease},{o.Value.ExtraMargin},{o.Value.Seed},")) + "\n        };\n    }\n}\n");
    }

    /// <summary>-- revisar: confirma com 300 partidas as fases que a triagem apontou e procura, para cada uma, a troca mais próxima da original.</summary>
    public static void Review()
    {
        var skip = new HashSet<int> { 40, 70, 80, 100 }; // ganham a vaga oferecida, não outro tabuleiro
        bool Flag(Level l, Result see, Result two)
        {
            double ease = (see.Rate + two.Rate) / 2;
            return l.Hard ? ease < 22 || see.Rate < 5 || two.Rate < 5 : ease < 35 || see.Rate < 8 || two.Rate < 25;
        }
        var first = Enumerable.Range(41, LevelGenerator.LevelCount - 40).Where(n => !skip.Contains(n)).AsParallel().AsOrdered()
            .Select(n => (n, l: LevelGenerator.Generate(n))).Where(x => Flag(x.l, Measure(x.l, "atento", 40), Measure(x.l, "duas", 40))).ToList();
        var bad = first.AsParallel().AsOrdered().Select(x => (x.n, x.l, see: Measure(x.l, "atento", 300), two: Measure(x.l, "duas", 300))).Where(x => Flag(x.l, x.see, x.two)).ToList();
        Console.WriteLine($"{first.Count} apontadas, {bad.Count} confirmadas com 300 partidas");
        foreach (var x in bad)
        {
            double goal = x.l.Hard ? 42 : 60;
            var now = Tuning.For(x.n);
            var tunes = from ease in Enumerable.Range(0, 3) from seed in Enumerable.Range(0, 40) select new Tune(ease, 0, seed);
            var options = tunes.AsParallel().AsOrdered().Select(t =>
            {
                var l = LevelGenerator.Generate(x.n, t);
                if (Math.Abs(l.Queue.Length - x.l.Queue.Length) > 14) return (t, l, see: default(Result), two: default(Result), off: 999.0);
                var see = Measure(l, "atento", 60); var two = Measure(l, "duas", 60);
                return (t, l, see, two, off: Math.Abs(see.Rate - goal) + Math.Abs(two.Rate - goal) + Math.Abs(l.Queue.Length - x.l.Queue.Length) * .5);
            }).OrderBy(o => o.off).Take(3).Where(o => o.off < 900)
              .Select(o => (o.t, o.l, see: Measure(o.l, "atento", 300), two: Measure(o.l, "duas", 300))).OrderBy(o => Math.Abs(o.see.Rate - goal) + Math.Abs(o.two.Rate - goal)).ToList();
            Console.WriteLine($"{x.n}{(x.l.Hard ? "*" : x.l.Mega ? "g" : "")}  antes atento {F(x.see.Rate)} duas {F(x.two.Rate)} ({now.Ease},{now.ExtraMargin},{now.Seed}; {x.l.Queue.Length} pessoas)"
                + (options.Count == 0 ? "  sem troca" : $"  -> {options[0].t.Ease},{options[0].t.ExtraMargin},{options[0].t.Seed} atento {F(options[0].see.Rate)} duas {F(options[0].two.Rate)}, {options[0].l.Queue.Length} pessoas"));
        }
    }
}
