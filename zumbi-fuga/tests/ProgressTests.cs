using System.Collections.Generic;
using System.Linq;
using FugaLotada.Core;
using Xunit;

public class ProgressTests
{
    sealed class Memory : IStore
    {
        readonly Dictionary<string, int> data = new Dictionary<string, int>();
        public int Get(string key, int fallback) => data.TryGetValue(key, out var v) ? v : fallback;
        public void Set(string key, int value) => data[key] = value;
    }

    [Fact]
    public void FirstWinPaysAndUnlocksAndReplayPaysOnlyImprovement()
    {
        var p = new Progress(new Memory());
        var first = p.Win(1, 2, 28);
        Assert.Equal(20 + Progress.BuildingBonus, first.Coins);
        Assert.Equal(0, first.Building);
        Assert.Equal(2, p.Unlocked);
        Assert.Equal(28, p.Rescued);

        Assert.Equal(5, p.Win(1, 3, 28).Coins);
        Assert.Equal(0, p.Win(1, 3, 28).Coins);
        Assert.Equal(28, p.Rescued);
    }

    [Fact]
    public void AbandoningAStartedLevelResetsTheStreak()
    {
        var p = new Progress(new Memory());
        p.Win(1, 3, 10);
        p.Win(2, 3, 10);
        p.StartLevel();
        Assert.Equal(2, p.Streak); // abrir sem jogar não conta
        p.MarkPlayed();
        p.StartLevel();
        Assert.Equal(0, p.Streak);
    }

    [Fact]
    public void CannotSpendMoreThanOwned()
    {
        var p = new Progress(new Memory());
        Assert.False(p.Spend(1));
        p.ClaimDaily(100);
        Assert.True(p.Spend(20));
        Assert.Equal(0, p.Coins);
    }

    [Fact]
    public void DailyGiftGrowsOnConsecutiveDaysAndCannotBeRepeated()
    {
        var p = new Progress(new Memory());
        Assert.Equal(20, p.ClaimDaily(100));
        Assert.Equal(0, p.ClaimDaily(100));
        Assert.Equal(0, p.ClaimDaily(99)); // relógio voltado
        Assert.Equal(30, p.ClaimDaily(101));
        Assert.Equal(20, p.ClaimDaily(105)); // perdeu a sequência
    }

    [Fact]
    public void TheWholeRefugeCanBeBuilt()
    {
        int total = Enumerable.Range(1, LevelGenerator.LevelCount).Sum(n => LevelGenerator.Generate(n).Queue.Length);
        Assert.True(total >= Progress.Buildings.Last(), "total de sobreviventes: " + total);
    }
}
