using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Application;

// Подблок 3.4: действия интерфейса возвращают обновлённое состояние или причину отказа,
// а поиск ходов идёт в фоне по снимку партии.
public class GameSessionTests
{
    private static readonly BoardPosition South = new(0, 1);
    private static readonly BoardPosition West = new(-1, 0);
    private static readonly BoardPosition East = new(1, 0);

    private const int RoadToEast = 270;
    private const int RoadToWest = 90;

    private static GameSession Session(params TileDefinition[] drawPile) =>
        new(new GameSetup([new Player("red"), new Player("blue")], drawPile));

    // Стартовая плитка — монастырь, поэтому вытянутому перекрёстку некуда лечь.
    private static GameSession StuckSession(params TileDefinition[] drawPile) =>
        new(new GameSetup(
            [new Player("red"), new Player("blue")],
            drawPile,
            SampleTiles.Monastery));

    // Наблюдаемые признаки состояния одной строкой: очередь, этап, колода, поле, фигурки и счёт.
    private static string Describe(GameState state) => string.Join(" | ",
        $"игрок={state.CurrentPlayer.Id}",
        $"этап={state.CurrentPhase}",
        $"клетка={(state.PlacedTilePosition is { } placed ? $"({placed.X},{placed.Y})" : "нет")}",
        $"колода={string.Join(",", state.Deck.Remaining.Select(tile => tile.Id))}",
        $"поле={DescribeBoard(state.Board)}",
        $"фигурки={string.Join(",", state.Meeples)}",
        $"счёт={string.Join(",", state.Players.Select(player => $"{player.Id}:{state.GetScore(player.Id)}"))}");

    private static string DescribeBoard(IReadOnlyDictionary<BoardPosition, TileDefinition> board) =>
        string.Join(",", board
            .OrderBy(pair => pair.Key.Y)
            .ThenBy(pair => pair.Key.X)
            .Select(pair =>
                $"({pair.Key.X},{pair.Key.Y}){pair.Value.Id}:{pair.Value.GetSide(TileSide.North)}"));

    [Fact]
    public void PlaceTileReturnsTheUpdatedState()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);

        GameActionResult result = session.PlaceTile(new TilePlacement(South, 0));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Same(session.State, result.State);
        Assert.Equal(TurnPhase.PlaceMeeple, result.State.CurrentPhase);
        Assert.Same(SampleTiles.RoadEnd, result.State.Board[South]);
        Assert.Equal(1, result.State.Deck.Count);
        Assert.Equal(South, result.State.PlacedTilePosition);
    }

    [Theory]
    [InlineData(0, 0, 0, "занята")]
    [InlineData(9, 9, 0, "касаться")]
    [InlineData(-1, 0, 0, "не совпадает")]
    public void PlaceTileRefusalsReturnTheReasonAndKeepTheState(
        int x,
        int y,
        int rotationDegrees,
        string expectedReason)
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceTile(new TilePlacement(new BoardPosition(x, y), rotationDegrees));

        Assert.False(result.IsSuccess);
        Assert.Contains(expectedReason, result.Error!);
        Assert.Same(session.State, result.State);
        Assert.Equal(before, Describe(result.State));
    }

    [Fact]
    public void PlaceTileOnTheWrongPhaseIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceTile(new TilePlacement(West, RoadToEast));

        Assert.False(result.IsSuccess);
        Assert.Contains("этап", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceTileWithANonRightAngleRotationIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceTile(new TilePlacement(South, 45));

        Assert.False(result.IsSuccess);
        Assert.Contains("90", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceTileWithoutTilesInTheDeckIsRefused()
    {
        GameSession session = Session(SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceTile(new TilePlacement(new BoardPosition(0, 2), 0));

        Assert.False(result.IsSuccess);
        Assert.Contains("колоде", result.Error!);
        Assert.Equal(before, Describe(session.State));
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
    }

    [Fact]
    public void DiscardTileWithAPlaceableTileIsRefused()
    {
        GameSession session = Session(SampleTiles.StraightRoad, SampleTiles.Monastery);
        string before = Describe(session.State);

        GameActionResult result = session.DiscardTile();

        Assert.False(result.IsSuccess);
        Assert.Contains("есть куда выложить", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void DiscardTileOnTheWrongPhaseIsRefused()
    {
        GameSession session = Session(SampleTiles.StraightRoad, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, RoadToEast)).IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.DiscardTile();

        Assert.False(result.IsSuccess);
        Assert.Contains("этап", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void DiscardTileWithoutTilesInTheDeckIsRefused()
    {
        // В колоде только перекрёсток: после сброса выкладывать нечего.
        GameSession session = StuckSession(SampleTiles.Crossroads);
        Assert.True(session.DiscardTile().IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.DiscardTile();

        Assert.False(result.IsSuccess);
        Assert.Contains("колоде", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceMeepleReturnsTheUpdatedState()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);

        GameActionResult result = session.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(TurnPhase.PassTurn, result.State.CurrentPhase);
        MeeplePlacement meeple = Assert.Single(result.State.Meeples);
        Assert.Equal("red", meeple.PlayerId);
        Assert.Equal(new FeatureSegmentRef(South, "road"), meeple.Segment);
    }

    [Fact]
    public void PlaceMeepleOnAnOccupiedFeatureIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.RoadEnd);
        Assert.True(session.PlaceTile(new TilePlacement(West, RoadToEast)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        Assert.True(session.PlaceTile(new TilePlacement(East, RoadToWest)).IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceMeeple(new FeatureSegmentRef(East, "road"));

        Assert.False(result.IsSuccess);
        Assert.Contains("уже стоит фигурка", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceMeepleOnAnEarlierTileIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        Assert.True(session.PlaceTile(new TilePlacement(new BoardPosition(1, 1), 0)).IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsSuccess);
        Assert.Contains("выложенную в этом ходу", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceMeepleWithoutFreeMeeplesIsRefused()
    {
        GameSession session = new(new GameSetup(
            [new Player("red", 0), new Player("blue", 5)],
            [SampleTiles.RoadEnd, SampleTiles.Monastery]));
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsSuccess);
        Assert.Contains("свободных фигурок", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceMeepleOnAnUnknownSegmentIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        string before = Describe(session.State);

        GameActionResult result = session.PlaceMeeple(new FeatureSegmentRef(new BoardPosition(9, 9), "road"));

        Assert.False(result.IsSuccess);
        Assert.Contains("нет участка", result.Error!);
        Assert.Equal(before, Describe(session.State));
    }

    [Fact]
    public void PlaceMeepleOnTheWrongPhaseIsRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);

        GameActionResult result = session.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsSuccess);
        Assert.Contains("этап", result.Error!);
        Assert.Empty(session.State.Meeples);
    }

    [Fact]
    public void SkipMeepleAndPassTurnReturnTheUpdatedState()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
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
    public void SkipMeepleAndPassTurnOnTheWrongPhaseAreRefused()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);

        Assert.False(session.SkipMeeple().IsSuccess);
        Assert.False(session.PassTurn().IsSuccess);

        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);

        // Ход ещё не завершён: передавать его рано, но пропустить фигурку можно.
        Assert.False(session.PassTurn().IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
    }

    [Fact]
    public void AFullTurnThroughTheSessionChangesThePlayerAndHandsTheNextTile()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery, SampleTiles.CurvedRoad);

        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(South, "road")).IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        Assert.Equal("blue", session.State.CurrentPlayer.Id);
        Assert.Same(SampleTiles.Monastery, session.State.CurrentTile);
        Assert.Equal("red", Assert.Single(session.State.Meeples).PlayerId);

        // Из колоды ушла только выложенная плитка, порядок остальных сохранился.
        Assert.Equal(2, session.State.Deck.Count);
        Assert.Equal(
            new[] { SampleTiles.Monastery.Id, SampleTiles.CurvedRoad.Id },
            session.State.Deck.Remaining.Select(tile => tile.Id));
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncReturnsTheSamePlacementsAsTheReadyRules()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        IReadOnlyList<TilePlacement> expected =
            TilePlacementValidator.FindLegalPlacements(session.State.Board, SampleTiles.RoadEnd);

        IReadOnlyList<TilePlacement> found = await session.FindLegalPlacementsAsync();

        Assert.NotEmpty(found);
        Assert.Equal(expected.Count, found.Count);
        Assert.All(expected, placement => Assert.Contains(placement, found));
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncSearchesTheSnapshotTakenWhenCalled()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        IReadOnlyList<TilePlacement> expected =
            TilePlacementValidator.FindLegalPlacements(session.State.Board, SampleTiles.RoadEnd);

        Task<IReadOnlyList<TilePlacement>> search = session.FindLegalPlacementsAsync();

        // Пока поиск идёт, партия уже ушла вперёд — но результат должен описывать прежний снимок.
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        IReadOnlyList<TilePlacement> found = await search;

        Assert.Equal(expected.Count, found.Count);
        Assert.All(expected, placement => Assert.Contains(placement, found));
        Assert.Equal("blue", session.State.CurrentPlayer.Id);
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncIsEmptyOutsideTheTilePhase()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);

        Assert.Empty(await session.FindLegalPlacementsAsync());

        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        // Blue получил следующую плитку — поиск снова работает.
        Assert.NotEmpty(await session.FindLegalPlacementsAsync());
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncIsEmptyWhenTheDeckIsEmpty()
    {
        GameSession session = Session(SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        Assert.Null(session.State.CurrentTile);
        Assert.Empty(await session.FindLegalPlacementsAsync());
    }

    [Fact]
    public async Task FindLegalPlacementsAsyncCanBeCancelled()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => session.FindLegalPlacementsAsync(cancellation.Token));
    }

    [Fact]
    public async Task FindAvailableMeeplePlacementsAsyncFindsTheFeaturesOfThePlacedTile()
    {
        GameSession session = Session(SampleTiles.Monastery, SampleTiles.Monastery);

        Assert.Empty(await session.FindAvailableMeeplePlacementsAsync());

        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        IReadOnlyList<FeatureSegmentRef> segments = await session.FindAvailableMeeplePlacementsAsync();

        Assert.Equal(2, segments.Count);
        Assert.Contains(new FeatureSegmentRef(South, "monastery"), segments);
        Assert.Contains(new FeatureSegmentRef(South, "field"), segments);
    }

    [Fact]
    public async Task FindAvailableMeeplePlacementsAsyncExcludesOccupiedFeatures()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.RoadEnd);
        Assert.True(session.PlaceTile(new TilePlacement(West, RoadToEast)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        Assert.True(session.PlaceTile(new TilePlacement(East, RoadToWest)).IsSuccess);

        IReadOnlyList<FeatureSegmentRef> segments = await session.FindAvailableMeeplePlacementsAsync();

        Assert.Equal(new FeatureSegmentRef(East, "field"), Assert.Single(segments));
    }

    [Fact]
    public async Task FindAvailableMeeplePlacementsAsyncIsEmptyOutsideTheMeeplePhase()
    {
        GameSession session = Session(SampleTiles.Monastery, SampleTiles.Monastery);

        Assert.Empty(await session.FindAvailableMeeplePlacementsAsync());

        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);

        Assert.Empty(await session.FindAvailableMeeplePlacementsAsync());
    }

    [Fact]
    public void SessionCanStartFromASetupAndRejectsNull()
    {
        GameSession session = new(new GameSetup(
            [new Player("red"), new Player("blue")],
            [SampleTiles.Monastery]));

        Assert.Equal("red", session.State.CurrentPlayer.Id);
        Assert.Same(SampleTiles.Monastery, session.State.CurrentTile);

        Assert.Throws<ArgumentNullException>(() => new GameSession((GameState)null!));
        Assert.Throws<ArgumentNullException>(() => new GameSession((GameSetup)null!));
    }

    [Fact]
    public void SnapshotReflectsTheCurrentSessionState()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);

        GameSnapshot snapshot = session.Snapshot();

        Assert.Equal(TurnPhase.PlaceMeeple, snapshot.Phase);
        Assert.Equal(South, snapshot.PlacedTilePosition);
        Assert.Single(snapshot.DrawPile);
        Assert.Same(session.State.Board[South], snapshot.Board[South]);
    }
}
