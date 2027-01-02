using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FugaLotada.Core;

/// <summary>Quanto o jogador ganha nas primeiras fases, jogando a solução conhecida e sem ajudas.</summary>
static class Economia
{
    sealed class Memory : IStore
    {
        readonly Dictionary<string, int> data = new Dictionary<string, int>();
        readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        public int Get(string key, int fallback) => data.TryGetValue(key, out var v) ? v : fallback;
        public void Set(string key, int value) => data[key] = value;
        public string GetText(string key) => texts.TryGetValue(key, out var v) ? v : "";
        public void SetText(string key, string value) => texts[key] = value;
    }

    public static readonly string Header = "fase;estrelas;salvos;moedas_fase;item_fase;moedas;itens;resgatados;construcoes";

    /// <summary>Uma linha por fase. visit roda depois de cada vitória, como quem passa no refúgio entre as fases.</summary>
    public static List<string> Rows(int levels, Action<Progress> visit = null)
    {
        long now = 1_800_000_000;
        var progress = new Progress(new Memory()) { Clock = () => now };
        var rows = new List<string>();
        for (int n = 1; n <= levels; n++)
        {
            var level = LevelGenerator.Generate(n);
            foreach (Item item in Enum.GetValues(typeof(Item))) progress.GiftItem(item, n);
            var game = new GameState(level);
            foreach (int id in level.Solution) game.Tap(id);
            if (game.Status != GameStatus.Won) throw new Exception("Fase " + n + " sem solução");
            var r = progress.Win(n, game.Stars, game.QueueLength, game.ComboCoins, new Match
            {
                BestCombo = game.BestCombo, Honks = game.HonkNoise, BigCars = level.Cars.Count(c => c.Capacity >= 6)
            });
            now += 86400 / 8; // quem joga oito fases novas por dia
            visit?.Invoke(progress);
            int items = Enum.GetValues(typeof(Item)).Cast<Item>().Sum(progress.Items);
            rows.Add(string.Join(";", n, game.Stars, game.QueueLength, r.Total, r.Item, progress.Coins, items, progress.Rescued, progress.BuiltCount));
        }
        return rows;
    }

    /// <summary>Compara quem nunca abre o refúgio com quem coleta e cozinha depois de cada fase.</summary>
    public static void Compare()
    {
        var alone = Rows(40);
        foreach (var pick in new[] { Supply.Coins, Supply.Flare, Supply.Kit })
        {
            Action<Progress> visit = p => Visit(p, pick);
            var visits = Rows(40, visit);
            foreach (int n in new[] { 10, 20, 30, 40 }) Console.WriteLine($"{pick,-6} fase {n}: sem visitas {Pick(alone[n - 1])}  com visitas {Pick(visits[n - 1])}");
        }
        foreach (int start in new[] { 100, 300, 990 }) Advanced(start);
        foreach (Special s in Enum.GetValues(typeof(Special)))
        {
            var level = SpecialMission.Build(s);
            Console.WriteLine($"{s,-10} carros {level.Cars.Length} pessoas {level.Queue.Length} {level.Width}x{level.Height} meta {level.Par} horda {level.HordeLimit} jogador simulado vence {Bot.WinRate(level, 200):0%}");
        }
    }

    /// <summary>Uma passada completa pelo refúgio: coleta, cozinha, recebe, melhora e envia.</summary>
    static void Visit(Progress p, Supply pick)
    {
        p.See(p.NextScene);
        p.TakeShield();
        while (p.Stock > 0 && p.TakeStock(p.Offers(pick) ? pick : p.Offers(Supply.Flare) && pick != Supply.Coins ? Supply.Flare : Supply.Coins).Any) { }
        p.Cook();
        p.Receive();
        foreach (var u in new[] { Upgrade.Tower, Upgrade.Garden, Upgrade.Workshop }) p.Improve(u, p.UpgradeLevel(u));
        for (var t = Trip.Airport; t >= Trip.Market && !p.TripOut; t--) p.Send(t);
    }

    /// <summary>Sete dias de quem já está adiantado: oito fases e oito visitas por dia, comparadas com nenhuma visita.</summary>
    static void Advanced(int start)
    {
        string Week(bool visits)
        {
            long now = 1_800_000_000;
            var store = new Memory();
            store.Set("rescued", start * 90); store.Set("unlocked", start); store.Set("story", 3); store.Set("coins", 0); store.Set("cityPeople", start * 90);
            var p = new Progress(store) { Clock = () => now };
            store.Set("refugeSeen", p.BuiltCount);
            p.PrepareRefuge();
            for (int i = 0; i < 56; i++)
            {
                now += 86400 / 8;
                if (start + i <= LevelGenerator.LevelCount) p.Win(start + i, 3, 90);
                if (visits) Visit(p, Supply.Kit);
            }
            return p.Coins + " moedas, " + Enum.GetValues(typeof(Item)).Cast<Item>().Sum(p.Items) + " itens";
        }
        Console.WriteLine($"Uma semana a partir da fase {start}: sem visitas {Week(false)}  com visitas {Week(true)}");
    }

    /// <summary>A campanha inteira por perfil de visita. Grava o CSV e uma tabela em Markdown.</summary>
    public static void Long(string path)
    {
        var levels = Enumerable.Range(1, LevelGenerator.LevelCount).AsParallel().AsOrdered().Select(n =>
        {
            var g = new GameState(LevelGenerator.Generate(n));
            foreach (int id in g.Level.Solution) g.Tap(id);
            return g;
        }).ToArray();
        int[] marks = { 40, 80, 100, 150, 250, 400, 600, 800, 1000 };
        var csv = new List<string> { "perfil;fase;moedas;itens;alimentos;suprimentos_perdidos;fases_com_reserva_cheia;expedicoes;obras;regioes;missoes;trabalhos;gastos;compras_sem_dinheiro;itens_usados" };
        foreach (var (name, every, pick, spend) in new[]
        {
            ("nunca visita", 0, Supply.Coins, false), ("visita a cada 10 fases", 10, Supply.Kit, false), ("visita sempre, moedas", 1, Supply.Coins, false),
            ("visita sempre, itens", 1, Supply.Kit, false), ("visita a cada 10 e gasta", 10, Supply.Kit, true), ("nunca visita e gasta", 0, Supply.Coins, true)
        })
        {
            long now = 1_800_000_000;
            var p = new Progress(new Memory()) { Clock = () => now };
            int lost = 0, full = 0, trips = 0, spent = 0, broke = 0, used = 0;
            for (int n = 1; n <= levels.Length; n++)
            {
                var g = levels[n - 1];
                foreach (Item item in Enum.GetValues(typeof(Item))) p.GiftItem(item, n);
                // Quem gasta: a cada 10 fases perde algumas vezes, usa um item que tenha e compra uma vaga e um desfazer.
                if (spend && n >= 10 && LevelGenerator.IsHard(n))
                {
                    var have = Enum.GetValues(typeof(Item)).Cast<Item>().Where(i => p.Items(i) > 0).ToArray();
                    if (have.Length > 0) { p.AddItem(have[n / 10 % have.Length], -1); used++; }
                    foreach (int price in new[] { Progress.ExtraSlotPrice, Progress.UndoPrice }) if (p.Spend(price)) spent += price; else broke++;
                }
                bool wasFull = p.Stock >= p.StockCap;
                int left = p.StockLeft;
                p.Win(n, g.Stars, g.QueueLength, g.ComboCoins, new Match { BestCombo = g.BestCombo, Honks = g.HonkNoise, BigCars = g.Level.Cars.Count(c => c.Capacity >= 6) });
                if (wasFull && p.Built(Progress.Campfire)) { full++; if (full % RefugeConfig.StockEvery == 0) lost++; }
                now += 86400 / 8;
                if (every > 0 && n % every == 0)
                {
                    bool was = p.TripOut;
                    Visit(p, pick);
                    if (!was && p.TripOut || was && p.TripOut && p.TripLeft > 0) trips++;
                    p.SeeStory(); p.WinStory(); p.SeeStory();
                    foreach (Special s in Enum.GetValues(typeof(Special))) if (s != Special.Ambulance && p.MissionOpen(s) && !p.MissionWon(s)) { p.WinMission(s); p.See(p.NextScene); }
                    foreach (var r in Regions.All) if (r.Projects != null && (p.Working(r) == null || p.ProjectDone(p.Working(r)))) foreach (var j in r.Projects) if (!p.ProjectDone(j) && p.Work(r, j)) break;
                    p.StepProjects();
                }
                if (Array.IndexOf(marks, n) < 0) continue;
                int items = Enum.GetValues(typeof(Item)).Cast<Item>().Sum(p.Items), won = Enum.GetValues(typeof(Special)).Cast<Special>().Count(p.MissionWon), jobs = Regions.All.Where(r => r.Projects != null).Sum(r => r.Projects.Count(p.ProjectDone));
                csv.Add(string.Join(";", name, n, p.Coins, items, p.Food, lost, full, trips, p.BuiltCount, Regions.Marks.Count(p.Reached), won, jobs, spent, broke, used));
            }
        }
        File.WriteAllLines(path, csv);
        foreach (var row in csv) Console.WriteLine(row);

        // Quantas fases seguidas passam sem nenhuma novidade na cidade.
        int gap = 0, worst = 0, at = 0, people = 0; var gaps = new List<string>();
        for (int n = 1; n <= levels.Length; n++)
        {
            int before = people;
            people += levels[n - 1].QueueLength;
            bool news = Progress.Buildings.Any(b => before < b && people >= b) || Regions.Marks.Any(m => m.Level == n) || Regions.NewsAt(n, out _, out _)
                || Regions.Marks.Any(m => Progress.WorkStage(m, n) != Progress.WorkStage(m, n - 1)) || Regions.All.Any(r => r.From == n);
            gap = news ? 0 : gap + 1;
            if (gap > worst) { worst = gap; at = n; }
            if (Array.IndexOf(marks, n) >= 0) { gaps.Add($"até {n}: {worst} (na fase {at})"); worst = gap; at = n; }
        }
        Console.WriteLine("Maior intervalo sem novidade, por trecho: " + string.Join("; ", gaps));
    }

    static string Pick(string row) { var c = row.Split(';'); return c[5] + " moedas, " + c[6] + " itens"; }

    public static void Save(string path)
    {
        File.WriteAllLines(path, new[] { Header }.Concat(Rows(40)));
        Console.WriteLine("Gravado em " + path);
    }
}
