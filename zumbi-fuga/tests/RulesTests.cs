using System;
using System.Linq;
using FugaLotada.Core;
using Xunit;

/// <summary>Avisos, derrota explicada, repetição da partida, recordes, história e progresso guardado.</summary>
public class RulesTests
{
    public static GameState Play(Level level, bool best = true)
    {
        var game = new GameState(level);
        foreach (int id in level.Solution) game.Tap(id);
        Assert.Equal(GameStatus.Won, game.Status);
        return game;
    }

    [Fact]
    public void LevelTenGivesOneMoreHonkAndKeepsTheStarGoal()
    {
        var level = LevelGenerator.Generate(10);
        Assert.Equal(4, level.HordeLimit);
        Assert.Equal(3, Play(level).Stars);
        Assert.Equal(0, Balance.HordeExtra(9));
    }

    [Fact]
    public void ReplayRebuildsTheSameGame()
    {
        foreach (int n in new[] { 1, 10, 20, 34, 40, 77, 300 })
        {
            var level = LevelGenerator.Generate(n);
            var game = Play(level);
            var again = Boards.Replay(LevelGenerator.Generate(n), Boards.Encode(game.Moves));
            Assert.NotNull(again);
            Assert.Equal((game.Stars, game.BestCombo, game.Horde), (again.Stars, again.BestCombo, again.Horde));
        }
    }

    [Fact]
    public void ReplayRefusesBrokenOrUnfinishedGames()
    {
        var level = LevelGenerator.Generate(12);
        string moves = Boards.Encode(Play(level).Moves);
        Assert.Null(Boards.Replay(level, ""));
        Assert.Null(Boards.Replay(level, moves.Substring(1)));
        Assert.Null(Boards.Replay(level, moves.Substring(0, moves.Length - 1)));
        Assert.Null(Boards.Replay(level, moves + moves[0]));
        Assert.Null(Boards.Replay(level, moves + "!"));
        Assert.Null(Boards.Replay(level, new string('0', Boards.MaxMoves + 1)));
    }

    [Fact]
    public void UndoRemovesTheMoveFromTheRecord()
    {
        var level = LevelGenerator.Generate(20);
        var game = new GameState(level);
        game.Tap(level.Solution[0]);
        game.Tap(level.Solution[1]);
        game.Undo();
        Assert.Equal(new[] { level.Solution[0] }, game.Moves);
        Assert.False(game.Altered);
        Assert.Equal(1, game.Helps);
        game.AddExtraSlot();
        Assert.True(game.Altered);
    }

    [Fact]
    public void CloneDoesNotTouchTheOriginal()
    {
        var level = LevelGenerator.Generate(34);
        var game = new GameState(level);
        game.Tap(level.Solution[0]);
        var copy = game.Clone();
        copy.Tap(level.Solution[1]);
        Assert.Single(game.Moves);
        Assert.Equal(2, copy.Moves.Count);
        Assert.False(game.HasLeft(level.Solution[1]));
    }

    static GameState Lose(int level, int seed)
    {
        var random = new Random(seed);
        var game = new GameState(LevelGenerator.Generate(level));
        for (int i = 0; i < 300 && game.Status == GameStatus.Playing; i++)
        {
            var free = game.Level.Cars.Where(c => Advisor.CanMove(game, c.Id)).ToList();
            if (free.Count == 0) break;
            game.Tap(free[random.Next(free.Count)].Id);
        }
        return game;
    }

    [Fact]
    public void ASuggestedCarAlwaysStillWins()
    {
        int suggested = 0;
        foreach (int n in new[] { 10, 20, 34, 40 })
            for (int seed = 0; seed < 12; seed++)
            {
                var game = Lose(n, seed);
                if (game.Status == GameStatus.Won) continue;
                var report = Advisor.Explain(game);
                Assert.Equal(game.QueueLength, report.Escaped + report.Missing);
                Assert.True(report.Missing > 0);
                if (report.BetterCar < 0) continue;
                suggested++;
                var before = new GameState(game.Level);
                foreach (int id in game.Moves.Take(report.BetterMove - 1)) before.Tap(id);
                Assert.Equal(TapResult.Moved, before.Tap(report.BetterCar));
                Assert.True(before.Status == GameStatus.Won || Advisor.Solve(before, 200000) != null);
            }
        Assert.True(suggested > 10, "sugestões: " + suggested);
    }

    [Fact]
    public void HintsAppearOnlyWithFewSpotsAndNeverInTheTutorial()
    {
        int seen = 0;
        foreach (int n in new[] { 2, 3, 20, 26, 34 })
            for (int seed = 0; seed < 10; seed++)
            {
                var random = new Random(seed);
                var game = new GameState(LevelGenerator.Generate(n));
                while (game.Status == GameStatus.Playing)
                {
                    var hint = Advisor.Hint(game);
                    if (hint != null)
                    {
                        seen++;
                        Assert.True(n >= Balance.HintsFrom && game.OpenSlots - game.Slots.Count <= 2);
                    }
                    var free = game.Level.Cars.Where(c => Advisor.CanMove(game, c.Id)).ToList();
                    if (free.Count == 0) break;
                    game.Tap(free[random.Next(free.Count)].Id);
                }
            }
        Assert.True(seen > 0);
    }

    [Fact]
    public void MercyComesAfterTwoLossesInARowAndOnlyOnce()
    {
        var progress = new Progress(new Memory());
        progress.AddLoss(40);
        Assert.False(Balance.OffersMercy(40, progress.Losses(40)));
        progress.AddLoss(40);
        Assert.True(Balance.OffersMercy(40, progress.Losses(40)));
        Assert.False(Balance.OffersMercy(39, 5));
        progress.ClearLosses();
        Assert.False(Balance.OffersMercy(40, progress.Losses(40)));
        progress.AddLoss(40);
        progress.AddLoss(41);
        Assert.Equal(0, progress.Losses(40));
    }

    [Fact]
    public void VeryHardLevelsOfferTipsFirstAndTheSpotLater()
    {
        foreach (int n in new[] { 40, 70 }) { Assert.True(Balance.OffersMercy(n, 2)); Assert.False(Balance.OffersGuide(n, 2)); }
        foreach (int n in new[] { 80, 100 })
        {
            Assert.False(Balance.OffersGuide(n, 1));
            Assert.True(Balance.OffersGuide(n, 2)); Assert.False(Balance.OffersMercy(n, 2));
            Assert.True(Balance.OffersMercy(n, 3)); Assert.False(Balance.OffersGuide(n, 3)); // nunca as duas juntas
        }
        foreach (int n in new[] { 60, 90 }) { Assert.True(Balance.OffersGuide(n, 5)); Assert.False(Balance.OffersMercy(n, 5)); }
        // A vaga oferecida ocupa o lugar da comprada, e a partida com ajuda não vai para o ranking.
        var game = new GameState(LevelGenerator.Generate(70));
        Assert.True(game.AddExtraSlot());
        Assert.False(game.AddExtraSlot());
        Assert.Equal(game.Level.Slots + 1, game.SlotCount);
    }

    [Fact]
    public void GuidePointsToACarThatStillWinsAndCountsAsHelp()
    {
        int seen = 0;
        foreach (int n in Balance.GuideLevels)
            for (int seed = 0; seed < 6; seed++)
            {
                var random = new Random(seed);
                var game = new GameState(LevelGenerator.Generate(n));
                while (game.Status == GameStatus.Playing)
                {
                    int car = Guide.Point(game);
                    if (car >= 0)
                    {
                        seen++;
                        var next = game.Clone();
                        Assert.Equal(TapResult.Moved, next.Tap(car));
                        Assert.True(next.Status == GameStatus.Won || Advisor.Solve(next, 200000) != null);
                    }
                    var free = game.Level.Cars.Where(c => Advisor.CanMove(game, c.Id)).ToList();
                    if (free.Count == 0) break;
                    game.Tap(free[random.Next(free.Count)].Id);
                }
            }
        Assert.True(seen > 10, "dicas: " + seen);
        var aided = new GameState(LevelGenerator.Generate(60));
        aided.CountHelp();
        foreach (int id in aided.Level.Solution) aided.Tap(id);
        Assert.Equal(GameStatus.Won, aided.Status);
        Assert.False(new Progress(new Memory()).KeepRun(aided));
    }

    [Fact]
    public void ChangedLevelsStillRecognizeTheirOldBoards()
    {
        int changed = 0;
        for (int n = 1; n <= LevelGenerator.LevelCount; n++)
        {
            if (!Tuning.TryOld(n, out var old)) continue;
            changed++;
            Level before = LevelGenerator.Generate(n, old, true), now = LevelGenerator.Generate(n);
            string print = Boards.Print(before);
            Assert.NotEqual(print, Boards.Print(now));
            Assert.Equal(print, Boards.Print(new Board(n).Build(print)));
            Assert.Equal(Boards.Print(now), Boards.Print(new Board(n).Build(Boards.Print(now))));
            Assert.Null(new Board(n).Build("00000000"));
            Assert.Equal(3, Play(now).Stars);
            foreach (var g in now.Cars.GroupBy(c => c.Color)) Assert.Equal(g.Sum(c => c.Capacity), now.Queue.Count(c => c == g.Key));
        }
        Assert.Equal(24, changed);
        Assert.False(Tuning.TryOld(1, out _));
        // A impressão da 60 publicada na 5.2: se mudar, o gerador mudou e as partidas antigas se perdem.
        Assert.True(Tuning.TryOld(60, out var sixty));
        Assert.Equal("decf0812", Boards.Print(LevelGenerator.Generate(60, sixty)));
    }

    [Fact]
    public void OnlyUnaidedWinsAreKeptForTheRanking()
    {
        var progress = new Progress(new Memory());
        var helped = new GameState(LevelGenerator.Generate(5));
        helped.AddExtraSlot();
        foreach (int id in helped.Level.Solution) helped.Tap(id);
        Assert.Equal(GameStatus.Won, helped.Status);
        Assert.False(progress.KeepRun(helped));
        Assert.Equal(0, progress.RunStars(5));
        Assert.True(progress.KeepRun(Play(LevelGenerator.Generate(5))));
        Assert.Equal(3, progress.RunStars(5));
        Assert.False(progress.KeepRun(Play(LevelGenerator.Generate(5))));
    }

    [Fact]
    public void ComboRecordIsKeptAndOnlyBeatenOnce()
    {
        var progress = new Progress(new Memory());
        Assert.False(progress.Win(1, 3, 10, 0, new Match { BestCombo = 4 }).ComboRecord);
        Assert.True(progress.Win(2, 3, 10, 0, new Match { BestCombo = 6 }).ComboRecord);
        var again = progress.Win(2, 3, 10, 0, new Match { BestCombo = 6 });
        Assert.False(again.ComboRecord);
        Assert.False(again.FirstWin);
        Assert.Equal(6, progress.BestCombo);
    }

    [Fact]
    public void StoryPlaysOnceAndPaysOnce()
    {
        var store = new Memory();
        var progress = new Progress(store);
        Assert.False(progress.StoryScene);
        store.Set("rescued", 100000);
        Assert.True(progress.StoryScene);
        Assert.Equal(0, progress.WinStory());
        progress.SeeStory();
        Assert.False(new Progress(store).StoryScene);
        Assert.Equal(Progress.StoryCoins, progress.WinStory());
        Assert.Equal(0, progress.WinStory());
        Assert.True(progress.StoryScene);
        progress.SeeStory();
        progress.SeeStory();
        Assert.Equal(3, progress.Story);
    }

    [Fact]
    public void AmbulanceMissionHasACheckedSolution()
    {
        var level = SpecialMission.Ambulance();
        var game = Play(level);
        Assert.Equal(3, game.Stars);
        Assert.True(level.Cars[level.Ambulance].AlarmAt > 0);
        Assert.Equal(Boards.Print(level), Boards.Print(SpecialMission.Ambulance()));
        Assert.NotEqual(Boards.Print(level), Boards.Print(LevelGenerator.Generate(level.Number)));
    }

    [Fact]
    public void SaveGoesToAnotherDeviceAndBadTextChangesNothing()
    {
        var a = new Memory();
        var progress = new Progress(a);
        for (int n = 1; n <= 12; n++)
        {
            var game = Play(LevelGenerator.Generate(n));
            progress.KeepRun(game);
            progress.Win(n, game.Stars, game.QueueLength, 3, new Match { BestCombo = game.BestCombo });
        }
        string text = SaveData.Export(a);
        var b = new Memory();
        Assert.True(SaveData.Import(b, text));
        Assert.Equal(text, SaveData.Export(b));
        var other = new Progress(b);
        Assert.Equal((progress.Coins, progress.Unlocked, progress.Rescued, progress.RunStars(7)), (other.Coins, other.Unlocked, other.Rescued, other.RunStars(7)));
        Assert.False(SaveData.Import(b, "lixo"));
        Assert.False(SaveData.Import(b, "honk1;coins=abc"));
        Assert.Equal(text, SaveData.Export(b));
        Assert.Equal((13, 36), (SaveData.Summary(text).level, SaveData.Summary(text).stars));
    }

    [Fact]
    public void MetricsAreOffUntilThePlayerTurnsThemOn()
    {
        var m = new Metrics(new Memory());
        m.Count("retry");
        Assert.Equal(0, m.Of("retry"));
        m.On = true;
        m.Count("retry");
        m.Quit(20);
        Assert.Equal((1, 1), (m.Of("retry"), m.Of("quit20")));
        m.Clear();
        Assert.Equal((0, 0), (m.Of("retry"), m.Of("quit20")));
    }

    [Fact]
    public void WeeksStartOnMondayAtMidnightUtc()
    {
        var sunday = new DateTime(2027, 1, 3, 23, 59, 59, DateTimeKind.Utc);
        Assert.Equal(Boards.WeekOf(sunday) + 1, Boards.WeekOf(sunday.AddSeconds(1)));
        Assert.Equal(DayOfWeek.Monday, Boards.WeekStart(Boards.WeekOf(sunday)).DayOfWeek);
    }

    [Fact]
    public void WeeklyBoardsAreSolvableDifferentEachWeekAndUnlikeTheCampaign()
    {
        int week = Boards.WeekOf(new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));
        var prints = Enumerable.Range(week, 4).SelectMany(w => Enumerable.Range(0, 5).Select(i =>
        {
            var level = Boards.Weekly(w, i).Build();
            Assert.Equal(3, Play(level).Stars);
            return Boards.Print(level);
        })).ToList();
        Assert.Equal(prints.Count, prints.Distinct().Count());
        foreach (int n in Boards.WeeklyLevels) Assert.DoesNotContain(Boards.Print(LevelGenerator.Generate(n)), prints);
    }

    [Fact]
    public void ScoreFollowsThePublishedRules()
    {
        var s = new Score { Stars = 3, Combo = 42, Quiet = 9 };
        Assert.Equal((3000, 300, 20, 3320), (s.StarPoints, s.ComboPoints, s.QuietPoints, s.Total));
        Assert.Equal(0, Boards.ScoreOf(new GameState(LevelGenerator.Generate(5))).Total);
    }
}
