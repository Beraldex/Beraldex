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

    static string Pick(string row) { var c = row.Split(';'); return c[5] + " moedas, " + c[6] + " itens"; }

    public static void Save(string path)
    {
        File.WriteAllLines(path, new[] { Header }.Concat(Rows(40)));
        Console.WriteLine("Gravado em " + path);
    }
}
