using System.Linq;
using FugaLotada.Core;
using Xunit;

public class GameTests
{
    static Car NewCar(int id, int color, int x, int y, Direction facing) =>
        new Car { Id = id, Color = color, Capacity = 4, Length = 2, Head = new Cell(x, y), Facing = facing };

    // Carro 1 (cor 1) está na saída do carro 0 (cor 0).
    static Level Small(int hordeLimit, params int[] queue) => new Level
    {
        Width = 4, Height = 4, HordeLimit = hordeLimit, Queue = queue,
        Cars = new[] { NewCar(0, 0, 1, 1, Direction.Right), NewCar(1, 1, 3, 0, Direction.Up) }
    };

    static int[] Line(params int[] colors) => colors.SelectMany(c => Enumerable.Repeat(c, 4)).ToArray();

    [Fact]
    public void BlockedCarHonksAndAttractsHorde()
    {
        var game = new GameState(Small(5, Line(1, 0)));
        Assert.Equal(TapResult.Blocked, game.Tap(0));
        Assert.Equal(1, game.Horde);
        Assert.False(game.HasLeft(0));
    }

    [Fact]
    public void RightOrderWinsWithoutNoise()
    {
        var game = new GameState(Small(5, Line(1, 0)));
        game.Tap(1);
        game.Tap(0);
        Assert.Equal(GameStatus.Won, game.Status);
        Assert.Equal(0, game.Horde);
    }

    [Fact]
    public void WaitingCarAttractsHorde()
    {
        var game = new GameState(Small(1, Line(0, 1)));
        game.Tap(1);
        Assert.Equal(GameStatus.LostHorde, game.Status);
    }

    [Fact]
    public void UndoRestoresEverything()
    {
        var game = new GameState(Small(5, Line(0, 1)));
        game.Tap(1);
        Assert.True(game.Undo());
        Assert.False(game.HasLeft(1));
        Assert.Empty(game.Slots);
        Assert.Equal(0, game.Horde);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void FullSpotsJamAndExtraSpotRescues()
    {
        // Cinco carros verticais lado a lado; a fila pede a cor do último.
        var cars = Enumerable.Range(0, 5).Select(i => NewCar(i, i, i, 0, Direction.Up)).ToArray();
        var game = new GameState(new Level { Width = 5, Height = 2, Cars = cars, Queue = Line(4, 0, 1, 2, 3) });
        for (int i = 0; i < 4; i++) game.Tap(i);
        Assert.Equal(GameStatus.LostJam, game.Status);
        Assert.True(game.AddExtraSlot());
        game.Tap(4);
        Assert.Equal(GameStatus.Won, game.Status);
    }

    [Fact]
    public void LockedCarWaitsForKey()
    {
        var level = Small(5, Line(1, 0));
        level.Cars[0].KeyCarId = 1;
        var game = new GameState(level);
        Assert.Equal(TapResult.Locked, game.Tap(0));
        Assert.Equal(0, game.Horde);
        game.Tap(1);
        Assert.False(game.IsLocked(0));
        Assert.Equal(TapResult.Moved, game.Tap(0));
    }

    [Fact]
    public void ZombieLetsGoAfterOtherCarsLeave()
    {
        var level = Small(5, Line(1, 0));
        level.Cars[0].ZombieUntil = 1;
        var game = new GameState(level);
        Assert.Equal(TapResult.Zombie, game.Tap(0));
        game.Tap(1);
        Assert.False(game.HasZombie(0));
    }

    [Fact]
    public void CallFillsParkedCarsAndCanBeUndone()
    {
        var game = new GameState(Small(5, Line(0, 1)));
        game.Tap(1);
        Assert.True(game.CallSurvivors());
        Assert.Empty(game.Slots);
        Assert.Equal(4, game.Boarded);
        Assert.False(game.CallSurvivors());
        Assert.True(game.Undo());
        Assert.Single(game.Slots);
        Assert.Equal(0, game.Boarded);
        Assert.Equal(0, game.ColorAt(0));
        Assert.True(game.CallUsed);
    }

    [Fact]
    public void EventsDescribeTheLastMove()
    {
        var game = new GameState(Small(5, Line(1, 0)));
        game.Tap(1);
        Assert.Equal(new[] { 1, 1, 1, 1 }, game.LastBoardings);
        Assert.Equal(new[] { 1 }, game.LastDepartures);
        game.Undo();
        Assert.Empty(game.LastBoardings);
    }

    [Fact]
    public void EveryLevelIsValidAndWinnable()
    {
        for (int n = 1; n <= LevelGenerator.LevelCount; n++)
        {
            var level = LevelGenerator.Generate(n);
            var cells = level.Cars.SelectMany(c => c.Cells()).Select(c => (c.X, c.Y)).ToList();
            Assert.Equal(cells.Count, cells.Distinct().Count());
            Assert.All(cells, c => Assert.True(c.X >= 0 && c.X < level.Width && c.Y >= 0 && c.Y < level.Height));
            foreach (var color in level.Cars.GroupBy(c => c.Color))
                Assert.Equal(color.Sum(c => c.Capacity), level.Queue.Count(q => q == color.Key));

            var game = new GameState(level);
            foreach (var id in level.Solution) Assert.Equal(TapResult.Moved, game.Tap(id));
            Assert.Equal(GameStatus.Won, game.Status);
            Assert.Equal(3, game.Stars);
        }
    }

    [Fact]
    public void AllTextsExistInThreeLanguages()
    {
        foreach (var key in Texts.Keys)
            foreach (Language language in System.Enum.GetValues(typeof(Language)))
                Assert.False(string.IsNullOrWhiteSpace(Texts.Get(language, key)));
    }
}
