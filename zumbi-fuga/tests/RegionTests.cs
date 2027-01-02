using System;
using System.Collections.Generic;
using System.Linq;
using FugaLotada.Core;
using Xunit;

/// <summary>Mapa, regiões, marcos, escolhas, trabalhos e missões além do primeiro assentamento.</summary>
public class RegionTests
{
    static (Memory store, Progress p) At(int won, int unlocked = 0)
    {
        var store = new Memory();
        for (int n = 1; n <= won; n++) store.Set("stars" + n, 3);
        store.Set("unlocked", unlocked > 0 ? unlocked : Math.Min(1000, won + 1));
        store.Set("rescued", won * 115);
        return (store, new Progress(store) { Clock = () => 1_800_000_000 });
    }

    [Fact]
    public void TheTableCoversOneToAThousandWithoutMistakes()
    {
        Assert.Empty(Regions.Check());
        for (int n = 1; n <= 1000; n++) Assert.Single(Regions.All, r => r.From <= n && n <= r.To);
        Assert.Equal(new[] { 81, 90, 100, 110, 125, 140, 150 }, Regions.All[1].Marks.Select(m => m.Level));
        Assert.Equal(49, Regions.Marks.Length);
        Assert.Equal(Enumerable.Range(0, 49), Regions.Marks.Select(m => m.No));
    }

    [Fact]
    public void EveryMarkMissionWorkChoiceAndNewsHasItsTexts()
    {
        var keys = new HashSet<string>(Texts.Keys);
        var need = new List<string>();
        foreach (var r in Regions.All) { need.Add("rg" + r.No); need.Add("rt" + r.No); foreach (var p in r.Projects) { need.Add("pj" + p.No); need.Add("pd" + p.No); } }
        foreach (var m in Regions.Marks) foreach (string k in new[] { "mk", "mb", "mc" }) need.Add(k + m.No);
        foreach (Pick p in Enum.GetValues(typeof(Pick))) { need.Add("pk" + (int)p); for (int i = 1; i <= Regions.Options; i++) need.Add("pk" + (int)p + "_" + i); }
        for (var s = Special.Families; s <= Special.Rail; s++) foreach (string k in new[] { "ms", "mi", "mo", "mw" }) need.Add(k + (int)s);
        foreach (Trip t in Enum.GetValues(typeof(Trip))) need.Add("tn" + (int)t);
        foreach (int b in Progress.Badges) need.Add("bd" + b);
        for (int i = 0; i <= Progress.Ready; i++) need.Add("work" + i);
        int news = 0;
        for (int n = 1; n <= 1000; n++)
            if (Regions.NewsAt(n, out var kind, out int index))
            {
                news++;
                Assert.DoesNotContain(Regions.Marks, m => m.Level == n); // um marco nunca divide a tela com uma novidade
                if (kind != Regions.NewsKind.Photo) need.Add((kind == Regions.NewsKind.Object ? "xo" : "xl") + Regions.Of(n).No + "_" + index);
            }
        Assert.True(news > 60);
        Assert.Empty(need.Where(k => !keys.Contains(k)));
        // As falas têm o mesmo número de partes nos três idiomas.
        foreach (var m in Regions.Marks)
            Assert.Single(new[] { Language.En, Language.PtBr, Language.Es }.Select(l => Texts.Get(l, "mc" + m.No).Split('~').Length).Distinct());
    }

    [Fact]
    public void ALevelOnlyUnlockedDoesNotCountAsWon()
    {
        var (_, p) = At(80);
        Assert.Equal(80, p.Won);
        Assert.Equal(81, p.Unlocked);
        Assert.False(p.RegionOpen(Regions.All[1]));
        var (_, last) = At(999);
        Assert.Equal(1000, last.Unlocked);
        Assert.Equal(999, last.Won);
        Assert.False(last.Finished);
        Assert.False(last.Reached(Regions.Marks[48]));
        last.Win(1000, 3, 100);
        Assert.True(last.Finished);
        Assert.Equal(1000, last.Won);
        Assert.Equal(1000, last.Unlocked);
        Assert.Null(last.NextMark);
    }

    [Fact]
    public void AHoleInTheCampaignHoldsTheRegionsAndIsNamed()
    {
        var (store, p) = At(120);
        store.Set("stars50", 0);
        var again = new Progress(store);
        Assert.Equal(49, again.Won);
        Assert.Equal(50, again.MissingLevel);
        again.Win(50, 1, 40);
        Assert.Equal(120, again.Won);
        Assert.Equal(0, again.MissingLevel);
    }

    [Fact]
    public void EveryMarkOpensExactlyOnItsLevel()
    {
        foreach (var m in Regions.Marks)
        {
            var (_, p) = At(m.Level - 1);
            Assert.False(p.Reached(m));
            Assert.NotEqual(Progress.Ready, p.WorkStage(m));
            Assert.Equal(m, p.NextMark);
            int coins = p.Coins;
            p.Win(m.Level, 3, 10);
            Assert.True(p.Reached(m));
            Assert.Equal(Progress.Ready, p.WorkStage(m));
            Assert.Equal(m, p.Waiting(Regions.Of(m)));
            if (m.Level < 1000) { p.Win(m.Level + 1, 3, 10); Assert.True(p.Reached(m)); }
        }
    }

    [Fact]
    public void TheWorkMovesEveryFiveWinsAndNeverGoesBack()
    {
        foreach (var m in Regions.Marks)
        {
            var region = Regions.Of(m);
            int before = 0, changes = 0;
            for (int won = region.From; won <= m.Level; won++)
            {
                int stage = Progress.WorkStage(m, won);
                Assert.True(stage >= before);
                if (stage > before) changes++;
                before = stage;
            }
            Assert.Equal(Progress.Ready, before);
            Assert.Equal(0, Progress.WorkStage(m, region.From - 2));
            Assert.True(changes >= 1);
        }
        // Entre dois marcos sempre há uma mudança a cada cinco vitórias.
        foreach (var r in Regions.All.Skip(1))
            for (int won = r.From; won + 5 <= r.To; won++)
                Assert.Contains(r.Marks, m => Progress.WorkStage(m, won + 5) > Progress.WorkStage(m, won));
    }

    [Fact]
    public void WinningPaysTheSameAsBeforeAndRegionsAddNoCoins()
    {
        var (_, p) = At(99);
        var reward = p.Win(100, 3, 100);
        Assert.Equal(50, reward.Coins - (reward.Building >= 0 ? Progress.BuildingBonus : 0) - (reward.Supply ? Progress.SupplyCoins : 0));
        Assert.Equal(0, p.Win(100, 3, 100).Coins);
    }

    [Fact]
    public void AnAdvancedSaveOpensEverythingOnceWithoutCoins()
    {
        var (store, p) = At(260);
        int coins = p.Coins;
        p.PrepareRegions();
        Assert.True(p.WelcomeBack);
        Assert.Equal(coins, p.Coins);
        Assert.All(Regions.All.Take(4), r => Assert.True(p.RegionOpen(r)));
        Assert.All(Regions.All, r => Assert.Null(p.Waiting(r))); // nada de dezenas de cenas
        Assert.False(p.Told(Regions.Marks[0]));                  // mas as histórias continuam lá para ver
        p.SeeWelcome();
        p.PrepareRegions();
        Assert.False(new Progress(store).WelcomeBack);
        var (_, early) = At(79);
        early.PrepareRegions();
        Assert.False(early.WelcomeBack);
        early.Win(80, 3, 10);
        early.Win(81, 3, 10);
        Assert.Equal(Regions.Marks[0], early.Waiting(Regions.All[1]));
        Assert.Equal(Regions.All[1], early.BestVisit);
    }

    [Fact]
    public void OnlyOneSceneTellsItselfPerVisitAndTheOthersWait()
    {
        var (_, p) = At(80);
        p.PrepareRegions();
        for (int n = 81; n <= 100; n++) p.Win(n, 3, 10);
        var homes = Regions.All[1];
        var now = p.Waiting(homes);
        Assert.Equal(100, now.Level);
        p.Tell(now);
        Assert.Null(p.Waiting(homes));
        Assert.False(p.Told(homes.Marks[0]));
        p.Tell(homes.Marks[0]);
        Assert.True(p.Told(homes.Marks[0]));
        p.Tell(Regions.Marks[20]); // ainda fechado: não marca
        Assert.False(p.Told(Regions.Marks[20]));
    }

    [Fact]
    public void LooksAreFreeChangeableAndIndependent()
    {
        var (store, p) = At(1000);
        foreach (Pick pick in Enum.GetValues(typeof(Pick))) { Assert.Equal(0, p.Chosen(pick)); Assert.Equal(1, p.Style(pick)); Assert.True(p.Choose(pick, 1 + (int)pick % 3)); }
        foreach (Pick pick in Enum.GetValues(typeof(Pick))) Assert.Equal(1 + (int)pick % 3, p.Chosen(pick));
        Assert.True(p.Choose(Pick.Square, 3));
        Assert.False(p.Choose(Pick.Square, 3));
        Assert.False(p.Choose(Pick.Square, 4));
        Assert.Equal(1, p.Chosen(Pick.Facade));
        Assert.Equal(0, p.Coins);
        Assert.False(At(89).p.Choose(Pick.Facade, 2));
    }

    [Fact]
    public void WorksMoveWithWinsKeepTheirStateAndFitInTheRegion()
    {
        foreach (var region in Regions.All.Where(r => r.Projects.Length > 0))
        {
            var (_, p) = At(region.Projector.Level - 1);
            p.PrepareRegions();
            Assert.False(p.Work(region, region.Projects[0]));
            p.Win(region.Projector.Level, 3, 10);
            Assert.True(p.Work(region, region.Projects[0]));
            Assert.Equal(1, p.Points(region.Projects[0]));
            p.Win(region.Projector.Level + 1, 3, 10);
            Assert.Equal(2, p.Points(region.Projects[0]));
            Assert.True(p.Work(region, region.Projects[1]));
            p.Win(region.Projector.Level + 2, 3, 10);
            Assert.Equal(2, p.Points(region.Projects[0]));
            Assert.Equal(1, p.Points(region.Projects[1]));
            p.Win(region.Projector.Level + 2, 3, 10); // repetir não anda
            Assert.Equal(1, p.Points(region.Projects[1]));
            for (int n = region.Projector.Level + 3; n <= region.To; n++)
            {
                if (p.ProjectDone(p.Working(region))) { var next = region.Projects.FirstOrDefault(x => !p.ProjectDone(x)); if (next != null) p.Work(region, next); }
                p.Win(n, 1, 10);
            }
            foreach (var x in region.Projects) p.Work(region, x);
            Assert.All(region.Projects, x => Assert.True(p.ProjectDone(x)));
        }
    }

    [Fact]
    public void AnAdvancedSaveFinishesWorksWithStoredWins()
    {
        var (_, p) = At(400);
        var factory = Regions.All[2];
        Assert.Equal(100, p.Effort(factory));
        foreach (var x in factory.Projects) Assert.True(p.Work(factory, x));
        Assert.All(factory.Projects, x => Assert.True(p.ProjectDone(x)));
        Assert.Equal(20, p.Effort(factory));
    }

    [Fact]
    public void DistrictMissionsPayOnceAndOnlyAfterTheirMark()
    {
        for (var s = Special.Families; s <= Special.Rail; s++)
        {
            var mark = Regions.Of(s);
            Assert.False(At(mark.Level - 1).p.MissionOpen(s));
            var (_, p) = At(mark.Level);
            int coins = p.Coins, stock = p.Stock;
            Assert.Equal(RefugeConfig.Prizes[(int)s].coins, p.WinMission(s).Coins);
            Assert.True(p.MissionWon(s));
            Assert.False(p.WinMission(s).Any);
            Assert.Equal(coins + RefugeConfig.Prizes[(int)s].coins, p.Coins);
            for (var other = Special.Ambulance; other <= Special.Rail; other++) if (other != s) Assert.False(p.MissionWon(other));
        }
        Assert.Equal(Enum.GetValues(typeof(Special)).Length, RefugeConfig.Prizes.Length);
    }

    [Fact]
    public void DistrictBoardsAreFixedBalancedAndWinnableWithThreeStars()
    {
        for (var s = Special.Families; s <= Special.Rail; s++)
        {
            var level = SpecialMission.Build(s);
            Assert.Equal(Boards.Print(level), Boards.Print(SpecialMission.Build(s)));
            var game = new GameState(level);
            foreach (int id in level.Solution) game.Tap(id);
            Assert.Equal(GameStatus.Won, game.Status);
            Assert.Equal(3, game.Stars);
            for (int c = 0; c < 6; c++) Assert.Equal(level.Queue.Count(q => q == c), level.Cars.Where(x => x.Color == c).Sum(x => x.Capacity));
            if (level.Group != null) Assert.All(level.Group, i => Assert.InRange(i, 0, level.Queue.Length - 1));
            if (level.Flagged != null) Assert.NotEmpty(level.Flagged);
        }
        // Cada missão tem mesmo o que o texto promete.
        Assert.True(SpecialMission.Build(Special.Corridor).GateUntil > 0);
        Assert.Contains(SpecialMission.Build(Special.DrillKeys).Cars, c => c.KeyCarId >= 0);
        Assert.Equal(3, SpecialMission.Build(Special.DrillSpots).Slots);
        Assert.Contains(SpecialMission.Build(Special.DrillAlarm).Cars, c => c.AlarmAt > 0);
        Assert.Contains(SpecialMission.Build(Special.RouteHill).Cars, c => c.AlarmAt > 0);
        Assert.Equal(0, SpecialMission.Build(Special.RouteRiver).HordeLimit);
        Assert.True(SpecialMission.Build(Special.RouteRiver).SlotOpensAt > 0);
        var last = SpecialMission.Build(Special.LastPass);
        Assert.True(last.GateUntil > 0 && last.SlotOpensAt > 0 && last.Cars.Any(c => c.KeyCarId >= 0));
        Assert.Contains(SpecialMission.Build(Special.Noise3).Cars, c => c.AlarmAt > 0);
        Assert.Contains(SpecialMission.Build(Special.Space3).Cars, c => c.KeyCarId >= 0);
        Assert.Contains(SpecialMission.Build(Special.Sight2).Cars, c => c.Mystery);
        Assert.True(SpecialMission.Build(Special.Thunder).ThunderEvery > 0);
        Assert.True(SpecialMission.Build(Special.Sim3).GateUntil > 0);
        Assert.Equal(4, SpecialMission.Build(Special.Night).VisibleQueue);
        var joint = SpecialMission.Build(Special.Joint);
        Assert.True(joint.GateUntil > 0 && joint.Cars.Any(c => c.AlarmAt > 0) && joint.Group.Length == 2);
    }

    [Fact]
    public void HelpfulPerksChangeOnlyTheRefuge()
    {
        Assert.Equal(At(109).p.FoodCap + RefugeConfig.PantryRoom, At(110).p.FoodCap);
        Assert.Equal(At(449).p.StockCap + 1, At(450).p.StockCap);
        Assert.Equal(RefugeConfig.ShieldEvery, At(674).p.ShieldEvery);
        Assert.Equal(RefugeConfig.ShieldEverySafe, At(675).p.ShieldEvery);
        Assert.Equal(RefugeConfig.CallFood + 1, At(825).p.CallFood);
        Assert.False(At(374).p.TripSeen(Trip.Outpost));
        Assert.True(At(375).p.TripSeen(Trip.Outpost));
    }

    [Fact]
    public void CarsOutMatchesTheRealBoards()
    {
        for (int n = 1; n <= 1000; n += 37) Assert.Equal(LevelGenerator.Generate(n).Cars.Length, CarTable.Of(n));
        int sum = 0;
        for (int n = 1; n <= 100; n++) sum += LevelGenerator.Generate(n).Cars.Length;
        Assert.Equal(sum, At(100).p.CarsOut);
    }

    [Fact]
    public void TheNewProgressTravelsInTheSave()
    {
        var (store, p) = At(300);
        p.PrepareRegions();
        p.Tell(Regions.Marks[2]);
        p.Tell(Regions.Marks[3]);
        p.Choose(Pick.Facade, 3);
        p.Work(Regions.All[2], Regions.All[2].Projects[1]);
        p.WinMission(Special.Families);
        p.Do(Progress.Once.Scene100);
        var copy = new Memory();
        Assert.True(SaveData.Import(copy, SaveData.Export(store)));
        var q = new Progress(copy);
        q.PrepareRegions();
        Assert.Equal(300, q.Won);
        Assert.True(q.Told(Regions.Marks[2]) && q.Told(Regions.Marks[3]) && !q.Told(Regions.Marks[4]));
        Assert.Equal(3, q.Chosen(Pick.Facade));
        Assert.True(q.ProjectDone(Regions.All[2].Projects[1]));
        Assert.True(q.MissionWon(Special.Families) && !q.MissionWon(Special.Convoy));
        Assert.True(q.Did(Progress.Once.Scene100) && !q.Did(Progress.Once.Call100));
        Assert.Equal(SaveData.Export(store), SaveData.Export(copy));
    }

    [Fact]
    public void ASaveFromTheLastVersionKeepsEverythingAndOpensTheRegions()
    {
        var (store, p) = At(120);
        store.Set("coins", 777); store.Set("item1", 4); store.Set("cityFood", 9); store.Set("decor3", 2);
        string old = string.Join(";", SaveData.Export(store).Split(';').Where(x => !x.StartsWith("x") && !x.StartsWith("tripTo5") && !x.StartsWith("trip5"))).Replace("v=5", "v=4");
        var copy = new Memory();
        copy.Set("xPick", 99); copy.Set("xV", 1); // sobras de outro progresso no mesmo aparelho
        Assert.True(SaveData.Import(copy, old));
        var q = new Progress(copy);
        q.PrepareRegions();
        Assert.Equal((777, 4, 9, 2), (q.Coins, q.Items((Item)1), q.Food, q.Decor(Slot.Floor)));
        Assert.Equal(0, q.Chosen(Pick.Facade));
        Assert.True(q.WelcomeBack && q.RegionOpen(Regions.All[1]));
        Assert.False(SaveData.Import(copy, old.Replace("v=4", "v=6")));
    }
}
