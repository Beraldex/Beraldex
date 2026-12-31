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
    public void ItemsAreGiftedOnceAndSpent()
    {
        var p = new Progress(new Memory());
        Assert.False(p.GiftItem(Item.Flare, 4));
        Assert.True(p.GiftItem(Item.Flare, 5));
        Assert.False(p.GiftItem(Item.Flare, 5));
        Assert.Equal(Progress.ItemGift, p.Items(Item.Flare));
        Assert.True(p.TakeItem(Item.Flare));
        Assert.True(p.TakeItem(Item.Flare));
        Assert.False(p.TakeItem(Item.Flare));
        Assert.True(p.Win(10, 3, 10).Item >= 0); // fase difícil dá um item
        Assert.Equal(-1, p.Win(10, 3, 10).Item);
    }

    [Fact]
    public void OldPlayersContinueAfterTheFormerLastLevel()
    {
        var store = new Memory();
        store.Set("unlocked", 100);
        Assert.Equal(100, new Progress(store).Unlocked);
        store.Set("stars100", 2);
        Assert.Equal(101, new Progress(store).Unlocked);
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

    [Fact]
    public void MissionsAdvanceOnlyOnNewLevelsAndArePaidOnce()
    {
        var p = new Progress(new Memory());
        int slot = Enumerable.Range(0, Progress.MissionSlots).First(i => p.MissionAt(i).Kind == MissionKind.Rescue);
        var mission = p.MissionAt(slot);
        p.Win(1, 1, mission.Goal - 1);
        Assert.Equal(mission.Goal - 1, p.MissionDone(slot));
        p.Win(1, 3, 50); // repetida
        Assert.Equal(mission.Goal - 1, p.MissionDone(slot));
        int before = p.Coins;
        var win = p.Win(2, 1, 5);
        Assert.Contains(win.Missions, m => m.Kind == MissionKind.Rescue);
        Assert.Equal(mission.Coins, win.MissionCoins);
        Assert.Equal(before + win.Total, p.Coins);
        Assert.Equal(0, p.MissionDone(slot));
        Assert.NotEqual(MissionKind.Rescue, p.MissionAt(slot).Kind);
    }

    [Fact]
    public void OpenMissionsNeverRepeatAKind()
    {
        var p = new Progress(new Memory());
        int done = 0;
        for (int level = 1; level <= 200; level++)
        {
            p.AddRunOver(level, 1);
            done += p.Win(level, 3, 60, 10, new Match { BestCombo = 5, RunOver = 2, BigCars = 4 }).Missions.Count;
            Assert.Equal(Progress.MissionSlots, Enumerable.Range(0, Progress.MissionSlots).Select(i => p.MissionAt(i).Kind).Distinct().Count());
        }
        Assert.InRange(done, 40, 200);
    }

    [Fact]
    public void ChestOpensEveryFiveNewLevels()
    {
        var p = new Progress(new Memory());
        for (int level = 1; level <= 10; level++)
        {
            var win = p.Win(level, 3, 10);
            Assert.Equal(level % Progress.ChestEvery == 0, win.Chest);
            Assert.Equal(level % Progress.ChestEvery, p.ChestSteps);
            Assert.False(p.Win(level, 3, 10).Chest);
        }
    }

    [Fact]
    public void HelpsAreCounted()
    {
        var game = new GameState(LevelGenerator.Generate(1));
        game.Tap(game.Level.Solution[0]);
        game.Undo();
        game.AddExtraSlot();
        Assert.Equal(2, game.Helps);
    }
}
