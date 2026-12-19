using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Game.TestTurns;
using Xunit;

namespace Carcassonne.Tests.Application;

public class GameSessionTests
{
    private readonly GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);

    // Стартовая плитка — монастырь, поэтому вытянутому перекрёстку некуда лечь.
    private static GameSession StuckSession(params TileDefinition[] drawPile) =>
        new(new GameSetup(
            [new Player("red"), new Player("blue")],
            drawPile,
            SampleTiles.Monastery));

    private static void AssertRefused(GameSession session, Func<GameActionResult> action, string reason)
    {
        AssertUnchanged(session.State, () =>
        {
            var result = action();
            Assert.False(result.IsSuccess);
            Assert.Contains(reason, result.Error);
            Assert.Same(session.State, result.State);
            Assert.Empty(result.Scoring);
        });
    }

    [Theory]
    [InlineData(0, 1, 45, "90")]
    [InlineData(0, 0, 0, "занята")]
    [InlineData(9, 9, 0, "касаться")]
    [InlineData(-1, 0, 0, "не совпадает")]
    public void PlaceTileRefusalsReturnTheReasonAndKeepTheState(
        int x,
        int y,
        int rotationDegrees,
        string expectedReason)
    {
        AssertRefused(session, () => session.PlaceTile(new TilePlacement(new BoardPosition(x, y), rotationDegrees)), expectedReason);
    }

    [Fact]
    public void DiscardTileTakesTheNextTile()
    {
        GameSession session = StuckSession(SampleTiles.Crossroads, SampleTiles.StraightRoad);

        GameActionResult result = session.DiscardTile();

        Assert.True(result.IsSuccess);
        Assert.Same(session.State, result.State);
        Assert.Equal(TurnPhase.PlaceTile, result.State.CurrentPhase);
        Assert.Same(SampleTiles.StraightRoad, result.State.CurrentTile);
        Assert.Equal(1, result.State.Deck.Count);
        Assert.Single(result.State.Board);
        Assert.Equal("red", result.State.CurrentPlayer.Id);
        AssertRefused(session, session.DiscardTile, "есть куда выложить");
    }

    [Fact]
    public void DiscardTileWithAPlaceableTileIsRefused()
    {
        GameSession session = Session(SampleTiles.StraightRoad, SampleTiles.Monastery);
        AssertRefused(session, () => session.DiscardTile(), "есть куда выложить");
    }

    [Fact]
    public void DiscardTileWithoutTilesInTheDeckIsRefused()
    {
        // В колоде только перекрёсток: после сброса выкладывать нечего.
        GameSession session = StuckSession(SampleTiles.Crossroads);
        Assert.True(session.DiscardTile().IsSuccess);
        AssertRefused(session, () => session.DiscardTile(), "колоде");
    }

    [Fact]
    public void PlaceMeepleOnAnOccupiedFeatureIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.RoadEnd);
        Assert.True(session.PlaceTile(new TilePlacement(West, RoadToEast)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        Assert.True(session.PlaceTile(new TilePlacement(East, RoadToWest)).IsSuccess);
        var available = session.Snapshot().FindAvailableMeeplePlacements();
        Assert.Equal(new FeatureSegmentRef(East, "field"), Assert.Single(available));
        AssertRefused(session, () => session.PlaceMeeple(new FeatureSegmentRef(East, "road")), "уже стоит фигурка");
    }

    [Fact]
    public void PlaceMeepleOnAnEarlierTileIsRefused()
    {
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        Assert.True(session.PlaceTile(new TilePlacement(new BoardPosition(1, 1), 0)).IsSuccess);
        AssertRefused(session, () => session.PlaceMeeple(new FeatureSegmentRef(South, "road")), "выложенную в этом ходу");
    }

    [Fact]
    public void PlaceMeepleWithoutFreeMeeplesIsRefused()
    {
        GameSession session = new(new GameSetup(
            [new Player("red", 0), new Player("blue", 5)],
            [SampleTiles.RoadEnd, SampleTiles.Monastery]));
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        AssertRefused(session, () => session.PlaceMeeple(new FeatureSegmentRef(South, "road")), "свободных фигурок");
    }

    [Fact]
    public void SkipMeepleAndPassTurnReturnTheUpdatedState()
    {
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);

        GameActionResult skipped = session.SkipMeeple();
        Assert.True(skipped.IsSuccess);
        Assert.Same(session.State, skipped.State);
        Assert.Equal(TurnPhase.PassTurn, session.State.CurrentPhase);
        Assert.Empty(session.State.Meeples);

        GameActionResult passed = session.PassTurn();
        Assert.True(passed.IsSuccess);
        Assert.Equal("blue", session.State.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceTile, session.State.CurrentPhase);
        Assert.Same(SampleTiles.Monastery, session.State.CurrentTile);
    }

    [Fact]
    public void SessionExplainsRefusalsInEachPhase()
    {
        AssertRefused(session, session.SkipMeeple, "этап");
        AssertRefused(session, session.PassTurn, "этап");
        AssertRefused(session, () => session.PlaceMeeple(new(South, "road")), "этап");

        AssertRefused(session, session.DiscardTile, "есть куда выложить");
        var placed = session.PlaceTile(new(South, 0));
        Assert.True(placed.IsSuccess);
        Assert.Null(placed.Error);
        Assert.Same(session.State, placed.State);
        Assert.Equal(South, placed.State.PlacedTilePosition);
        Assert.Equal(TurnPhase.PlaceMeeple, placed.State.CurrentPhase);
        Assert.Same(SampleTiles.RoadEnd, placed.State.Board[South]);
        Assert.Single(placed.State.Deck.Remaining);
        AssertRefused(session, session.DiscardTile, "этап");
        AssertRefused(session, session.PassTurn, "этап");
        AssertRefused(session, () => session.PlaceTile(new(West, RoadToEast)), "этап");
        AssertRefused(session, () => session.PlaceMeeple(new(new(9, 9), "road")), "нет участка");
        Assert.True(session.SkipMeeple().IsSuccess);
        AssertRefused(session, session.SkipMeeple, "этап");
        AssertRefused(session, () => session.PlaceMeeple(new(South, "road")), "этап");
        AssertRefused(session, () => session.PlaceTile(new(West, RoadToEast)), "этап");
        Assert.True(session.PassTurn().IsSuccess);
        AssertRefused(session, session.PassTurn, "этап");
        Assert.Equal("blue", session.State.CurrentPlayer.Id);
    }

    [Fact]
    public void AFullTurnThroughTheSessionChangesThePlayerAndHandsTheNextTile()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery, SampleTiles.CurvedRoad);

        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        var result = session.PlaceMeeple(new(South, "road"));
        Assert.Null(result.Error);
        Assert.True(result.IsSuccess);
        Assert.Equal(TurnPhase.PassTurn, result.State.CurrentPhase);
        Assert.Equal(new MeeplePlacement("red", new(South, "road")), Assert.Single(result.State.Meeples));
        Assert.True(session.PassTurn().IsSuccess);

        Assert.Equal("blue", session.State.CurrentPlayer.Id);
        Assert.Same(SampleTiles.Monastery, session.State.CurrentTile);
        Assert.Equal("red", Assert.Single(session.State.Meeples).PlayerId);
        Assert.Equal(session.State.Players[0].MeepleSupply - 1, session.State.Players[0].AvailableMeeples(session.State.Meeples));
        Assert.Equal(session.State.Players[1].MeepleSupply, session.State.Players[1].AvailableMeeples(session.State.Meeples));

        // Из колоды ушла только выложенная плитка, порядок остальных сохранился.
        Assert.Equal(2, session.State.Deck.Count);
        Assert.Equal(
            new[] { SampleTiles.Monastery.Id, SampleTiles.CurvedRoad.Id },
            session.State.Deck.Remaining.Select(tile => tile.Id));
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncSearchesTheSnapshotTakenWhenCalled()
    {
        IReadOnlyList<TilePlacement> expected =
            new GameBoard(session.State.Board).FindLegalPlacements(SampleTiles.RoadEnd);

        Task<IReadOnlyList<TilePlacement>> search = session.FindLegalPlacementsAsync();

        // Пока поиск идёт, партия уже ушла вперёд — но результат должен описывать прежний снимок.
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.Empty(await session.FindLegalPlacementsAsync());
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        IReadOnlyList<TilePlacement> found = await search;
        Assert.NotEmpty(await session.FindLegalPlacementsAsync());

        Assert.NotEmpty(found);
        Assert.Equal(expected, found);
        Assert.Equal("blue", session.State.CurrentPlayer.Id);
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncIsEmptyWhenTheDeckIsEmpty()
    {
        GameSession session = Session(SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        AssertRefused(session, () => session.PlaceTile(new(South, 0)), "колоде");
        Assert.Null(session.State.CurrentTile);
        Assert.Empty(await session.FindLegalPlacementsAsync());
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncCanBeCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => session.FindLegalPlacementsAsync(cancellation.Token));
    }
}
