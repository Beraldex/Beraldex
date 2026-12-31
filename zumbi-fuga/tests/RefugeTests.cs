using System;
using System.IO;
using System.Linq;
using FugaLotada.Core;
using Xunit;

public class RefugeTests
{
    /// <summary>Um progresso de antes das funções do refúgio.</summary>
    static (Memory store, Progress p) Old(int rescued, int unlocked = 60, int story = 0)
    {
        var store = new Memory();
        store.Set("rescued", rescued);
        store.Set("unlocked", unlocked);
        store.Set("story", story);
        var p = new Progress(store);
        store.Set("refugeSeen", p.BuiltCount);
        p.PrepareRefuge();
        return (store, p);
    }

    static GameState Solve(Level level)
    {
        var game = new GameState(level);
        foreach (int id in level.Solution) game.Tap(id);
        return game;
    }

    [Theory]
    [InlineData(24, 0)] [InlineData(25, 1)] [InlineData(119, 1)] [InlineData(120, 2)] [InlineData(349, 2)] [InlineData(350, 3)]
    [InlineData(699, 3)] [InlineData(700, 4)] [InlineData(730, 4)] [InlineData(1199, 4)] [InlineData(1200, 5)] [InlineData(1799, 5)]
    [InlineData(1800, 6)] [InlineData(2599, 6)] [InlineData(2600, 7)] [InlineData(3499, 7)] [InlineData(3500, 8)] [InlineData(4599, 8)]
    [InlineData(4600, 9)] [InlineData(5899, 9)] [InlineData(5900, 10)] [InlineData(7399, 10)] [InlineData(7400, 11)]
    [InlineData(8999, 11)] [InlineData(9000, 12)] [InlineData(10000, 12)]
    public void EveryMarkOpensOnlyWhatIsBuilt(int rescued, int built)
    {
        var (_, p) = Old(rescued);
        Assert.Equal(built, p.BuiltCount);
        Assert.Equal(built > 0, p.CanTakeShield);
        Assert.Equal(built > 2 ? 1 : 0, p.Stock);
        Assert.Equal(built > 4 ? 3 : 0, p.Food);
        for (int i = 0; i < Progress.Buildings.Length; i++)
        {
            Assert.Equal(built > i, p.Built(i));
            if (built <= i) Assert.False(p.HasOffer(i) || p.DeliveryAt(i) || p.Unread(i));
        }
        foreach (Special s in Enum.GetValues(typeof(Special)))
            if (s != Special.Ambulance && s <= Special.Training) Assert.Equal(built > Progress.MissionPlace[(int)s], p.MissionOpen(s));
        // Tudo o que se pode apertar, apertado mil vezes, rende uma vez só.
        int total = 0;
        for (int i = 0; i < 1000; i++) { var h = p.TakeAll(); total += h.Coins + (h.Items?.Sum() ?? 0) * 1000; }
        Assert.Equal((built > 0 ? 1000 : 0) + (built > 2 ? RefugeConfig.StockCoins : 0), total);
    }

    [Fact]
    public void ANewPlayerSeesTheBarricadeAndTheNextGoal()
    {
        var p = new Progress(new Memory());
        p.PrepareRefuge();
        Assert.False(p.RefugeNews);
        var game = Solve(LevelGenerator.Generate(1));
        var r = p.Win(1, game.Stars, game.QueueLength);
        Assert.Equal((28, 0, 2), (p.Rescued, r.Building, p.Unlocked));
        Assert.Equal((28, 1), (p.NewPeople, p.BuiltCount - p.SeenBuildings));
        Assert.False(p.ShieldReady); // progresso novo não ganha entrega de boas-vindas
        Assert.True(p.RefugeNews);
        p.SeeArrivals();
        Assert.False(p.RefugeNews);
        int coins = p.Coins;
        Assert.Equal(-1, p.Win(1, game.Stars, game.QueueLength).Building);
        Assert.Equal((28, coins, 0), (p.Rescued, p.Coins, p.NewPeople));
    }

    [Fact]
    public void ShieldComesEveryFewNewWinsOneAtATimeAndWaitsForTheItem()
    {
        var p = new Progress(new Memory());
        int every = RefugeConfig.ShieldEvery;
        for (int n = 1; n <= every + 1; n++) p.Win(n, 3, 5 + (n == 1 ? 20 : 0)); // a primeira constrói e não conta
        Assert.True(p.CanTakeShield);
        Assert.Equal(1, p.TakeShield().Items[(int)Item.Barricade]);
        Assert.False(p.TakeShield().Any);
        for (int n = 1; n <= every + 1; n++) p.Win(n, 3, 50); // repetir não anda
        Assert.Equal(RefugeConfig.ShieldEvery, p.ShieldLeft);
        for (int n = every + 2; n <= every * 2 + 1; n++) { Assert.False(p.ShieldReady); p.Win(n, 3, 1); }
        Assert.True(p.ShieldReady);

        var (_, early) = Old(30, 3); // entrega pronta antes de o item aparecer na campanha
        Assert.True(early.ShieldReady);
        Assert.False(early.CanTakeShield || early.TakeShield().Any);
        Assert.Equal(0, early.Deliveries);
    }

    [Fact]
    public void StockIsSharedCappedAndPaysWhatWasChosen()
    {
        var (store, p) = Old(710, 20);
        Assert.False(p.Offers(Supply.Kit));
        Assert.False(p.TakeStock(Supply.Kit).Any);
        Assert.Equal(1, p.Stock);
        Assert.Equal(1, p.TakeStock(Supply.Flare).Items[(int)Item.Flare]);
        Assert.False(p.TakeStock(Supply.Flare).Any);
        for (int n = 20; n < 40; n++) p.Win(n, 3, 1);
        Assert.Equal(RefugeConfig.StockCap, p.Stock);
        int flares = p.Items(Item.Flare), coins = p.Coins;
        var all = p.TakeAll(); // segue a última escolha
        Assert.Equal((flares + 3, coins, 0), (p.Items(Item.Flare), p.Coins, p.Deliveries));
        Assert.Equal((3, 1), (all.Items[0], all.Items[1]));
    }

    [Fact]
    public void GardenFillsStopsAtTheCapAndMealsBringJoao()
    {
        var (_, p) = Old(1200, 20);
        for (int n = 20; n < 40; n++) p.Win(n, 3, 1);
        Assert.Equal(RefugeConfig.FoodCap, p.Food);
        int people = p.Rescued, coins = p.Coins;
        Assert.Equal(RefugeConfig.MealCoins, p.Cook());
        Assert.Equal((7, people, coins + RefugeConfig.MealCoins), (p.Food, p.Rescued, p.Coins));
        Assert.True(p.SceneReady(Scene.Joao));
        p.See(Scene.Joao);
        p.See(Scene.Joao);
        Assert.True(p.Met(Resident.Joao));
        Assert.Equal(RefugeConfig.FoodCapJoao, p.FoodCap);
        p.Cook(); p.Cook();
        Assert.Equal((1, 0), (p.Food, p.Cook()));
    }

    [Fact]
    public void MissionsPayOnceAndTouchNothingElse()
    {
        var (store, p) = Old(9000, 60, 1);
        p.TakeAll();
        int streak = p.Streak, people = p.Rescued, unlocked = p.Unlocked, chest = p.ChestSteps, best = p.BestCombo;
        int stars = Enumerable.Range(1, 60).Sum(p.Stars);
        for (var s = Special.Ambulance; s <= Special.Training; s++)
        {
            int coins = p.Coins;
            Assert.Equal(RefugeConfig.Prizes[(int)s].coins, p.WinMission(s).Coins);
            Assert.Equal(coins + RefugeConfig.Prizes[(int)s].coins, p.Coins);
            Assert.True(p.MissionWon(s));
            var again = p.WinMission(s);
            Assert.Equal(0, again.Coins);
            Assert.Null(again.Items);
        }
        Assert.Equal((streak, people, unlocked, chest, best), (p.Streak, p.Rescued, p.Unlocked, p.ChestSteps, p.BestCombo));
        Assert.Equal(stars, Enumerable.Range(1, 60).Sum(p.Stars));
    }

    [Fact]
    public void AFinishedCampaignKeepsMovingWithDifferentMissions()
    {
        var (_, p) = Old(9000, 1000, 3);
        p.TakeAll();
        for (int i = 0; i < 20; i++) p.WinMission(Special.Max); // a mesma missão conta uma vez por entrega
        Assert.Equal((0, RefugeConfig.StockEvery - 1), (p.Stock, p.StockLeft));
        foreach (var s in new[] { Special.Escort, Special.Radio, Special.Training, Special.TrainNando }) p.WinMission(s);
        Assert.Equal(1, p.Stock);
        p.WinMission(Special.Max);
        Assert.Equal(RefugeConfig.StockEvery - 1, p.StockLeft);
    }

    [Fact]
    public void MissionsClosedByTheMapGiveNothing()
    {
        var (_, p) = Old(119);
        foreach (Special s in Enum.GetValues(typeof(Special))) Assert.False(p.WinMission(s).Any);
    }

    [Fact]
    public void OldAmbulanceStoriesAreKept()
    {
        var (_, done) = Old(5000, 60, 3);
        Assert.True(done.Met(Resident.Nando) && done.MissionWon(Special.Ambulance));
        Assert.Equal(Scene.Helena, done.NextScene); // a ambulância pronta permite encontrar a médica
        int coins = done.Coins;
        Assert.Equal(0, done.WinMission(Special.Ambulance).Coins);
        Assert.Equal(coins, done.Coins);

        var (_, half) = Old(5000, 60, 1);
        Assert.True(half.Met(Resident.Nando));
        Assert.False(half.SceneReady(Scene.Helena));
        Assert.True(half.MissionOpen(Special.Ambulance));
        Assert.Equal(Progress.StoryCoins, half.WinMission(Special.Ambulance).Coins);
        Assert.Equal(Scene.Ambulance, half.NextScene);
        half.See(Scene.Ambulance);
        Assert.Equal(Scene.Helena, half.NextScene);
        half.See(Scene.Helena);
        Assert.True(half.Offers(Supply.Kit));
    }

    [Fact]
    public void ScenesWaitUntilSeenAndNewsStopAfterRead()
    {
        var (store, p) = Old(9000, 60, 3);
        p.TakeAll();
        Assert.True(p.Unread(Progress.Tent));
        p.Read(Progress.Tent);
        Assert.False(p.Unread(Progress.Tent));
        Assert.True(p.HasOffer(Progress.Tent)); // continua disponível, só não avisa mais
        p.WinMission(Special.Max);
        p = new Progress(store);                 // fechou o jogo antes da cena
        Assert.True(p.SceneReady(Scene.Max));
        Assert.True(p.Unread(Progress.Tent));
        while (p.NextScene != Scene.None) p.See(p.NextScene);
        for (int i = 0; i < Progress.Buildings.Length; i++) p.Read(i);
        p.TakeAll();
        p.SeeArrivals();
        Assert.False(p.RefugeNews);
        Assert.False(new Progress(store).RefugeNews);
        p.SwitchLights();
        Assert.True(p.SceneReady(Scene.Sofia));
    }

    [Fact]
    public void ResidentsCanBeMovedOnlyWithAHouse()
    {
        var (_, p) = Old(2599, 60, 3);
        p.MoveNext(Resident.Nando);
        Assert.Equal(0, p.SpotOf(Resident.Nando));
        (_, p) = Old(2600, 60, 3);
        p.MoveNext(Resident.Nando);
        p.MoveNext(Resident.Max); // ainda não foi encontrado
        Assert.Equal((1, 0), (p.SpotOf(Resident.Nando), p.SpotOf(Resident.Max)));
    }

    [Fact]
    public void RefugeSurvivesExportRestoreExport()
    {
        var (a, p) = Old(9100, 60, 1);
        for (var s = Special.Ambulance; s <= Special.Training; s++) p.WinMission(s);
        while (p.NextScene != Scene.None) p.See(p.NextScene);
        p.Cook(); p.See(Scene.Joao); p.SwitchLights(); p.SwitchLights(); p.Celebrate(); p.Read(5); p.MoveNext(Resident.Max); p.SeeArrivals();
        string text = SaveData.Export(a);
        var b = new Memory();
        Assert.True(SaveData.Import(b, text));
        Assert.Equal(text, SaveData.Export(b));
        var q = new Progress(b);
        q.PrepareRefuge(); // não dá boas-vindas de novo
        Assert.Equal(text, SaveData.Export(b));
        Assert.Equal((p.Food, p.Stock, p.Lights, p.Meals), (q.Food, q.Stock, q.Lights, q.Meals));
        Assert.True(q.Met(Resident.Max) && q.Celebrated && q.MissionWon(Special.Radio));
        Assert.Equal(0, q.WinMission(Special.Radio).Coins);
    }

    [Fact]
    public void SavesFromBeforeAndAfterThisVersion()
    {
        // Um progresso antigo substitui o do aparelho: nada do refúgio de outro perfil sobra.
        var (store, p) = Old(9100, 60, 3);
        p.WinMission(Special.Max);
        Assert.True(SaveData.Import(store, "honk1;coins=70;rescued=130;unlocked=6;refugeSeen=2"));
        p.PrepareRefuge();
        Assert.False(p.MissionWon(Special.Max));
        Assert.Equal((70, 130, 0, 2), (p.Coins, p.Rescued, p.Food, p.SeenBuildings));
        Assert.True(p.ShieldReady);
        string before = SaveData.Export(store);
        Assert.False(SaveData.Import(store, "honk1;v=99;coins=1"));
        Assert.Equal(before, SaveData.Export(store));
    }

    [Fact]
    public void EveryMissionHasACheckedSolutionAndNeverChanges()
    {
        foreach (Special s in Enum.GetValues(typeof(Special)))
        {
            var level = SpecialMission.Build(s);
            var game = Solve(level);
            Assert.Equal((GameStatus.Won, 3), (game.Status, game.Stars));
            Assert.Equal(Boards.Print(level), Boards.Print(SpecialMission.Build(s)));
            Assert.True(level.Guest < level.Queue.Length);
        }
    }

    [Fact]
    public void TheFirstFortyLevelsPayExactlyWhatTheyPaidBefore()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "GDD.md"))) dir = Path.GetDirectoryName(dir);
        var p = new Progress(new Memory());
        foreach (var row in File.ReadLines(Path.Combine(dir, "ferramentas", "referencia-40.csv")).Skip(1))
        {
            var c = row.Split(';').Select(int.Parse).ToArray();
            var level = LevelGenerator.Generate(c[0]);
            foreach (Item item in Enum.GetValues(typeof(Item))) p.GiftItem(item, c[0]);
            var game = Solve(level);
            p.Win(c[0], game.Stars, game.QueueLength, game.ComboCoins, new Match { BestCombo = game.BestCombo, Honks = game.HonkNoise, BigCars = level.Cars.Count(x => x.Capacity >= 6) });
            int items = Enum.GetValues(typeof(Item)).Cast<Item>().Sum(p.Items);
            Assert.Equal((c[1], c[2], c[5], c[6], c[7], c[8]), (game.Stars, game.QueueLength, p.Coins, items, p.Rescued, p.BuiltCount));
        }
        Assert.Equal(40, Enumerable.Range(1, 60).Count(n => p.Stars(n) > 0));
    }
}
