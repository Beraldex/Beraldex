using System.Linq;
using FugaLotada.Core;
using Xunit;

public class EncoreTests
{
    [Fact]
    public void EveryDayHasAGoalTheKnownSolutionMeets()
    {
        for (int day = 2400; day < 2800; day++)
        {
            var e = Progress.EncoreOf(day);
            Assert.InRange(e.Level, 30, LevelGenerator.LevelCount);
            var g = new GameState(LevelGenerator.Generate(e.Level));
            foreach (int id in g.Level.Solution) g.Tap(id);
            Assert.True(e.Met(g), "dia " + day);
        }
        Assert.Equal(3, Enumerable.Range(2400, 30).Select(d => Progress.EncoreOf(d).Goal).Distinct().Count());
    }

    [Fact]
    public void ThePrizeComesOnceADayAndOnlyAfterTheCampaign()
    {
        var store = new Memory();
        var p = new Progress(store);
        var e = Progress.EncoreOf(2557);
        var g = new GameState(LevelGenerator.Generate(e.Level));
        foreach (int id in g.Level.Solution) g.Tap(id);
        Assert.Equal(0, p.WinEncore(2557, g));
        for (int n = 1; n <= 1000; n++) store.Set("stars" + n, n == 7 ? 2 : 3);
        store.Set("unlocked", 1000);
        p = new Progress(store);
        int coins = p.Coins;
        Assert.Equal(Progress.EncoreCoins, p.WinEncore(2557, g));
        Assert.Equal(0, p.WinEncore(2557, g));
        Assert.Equal(0, p.WinEncore(2556, g));
        Assert.Equal(coins + Progress.EncoreCoins, p.Coins);
        Assert.Equal(7, p.NextToPerfect);
    }

    [Fact]
    public void TheLastLevelShowsEverything()
    {
        var l = LevelGenerator.Generate(1000);
        Assert.False(l.HiddenQueue);
        Assert.DoesNotContain(l.Cars, c => c.Mystery || c.AlarmAt > 0 || c.ZombieUntil > 0);
        Assert.Contains(l.Cars, c => c.KeyCarId >= 0);
        Assert.True(l.Width <= 7);
        Assert.InRange(l.Cars.Length, 15, 24);
    }
}
