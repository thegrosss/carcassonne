using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Подблок 3.4: снимок партии — неизменяемая копия состояния, по которой ищутся ходы в фоне.
public class GameSnapshotTests
{
    private static readonly BoardPosition South = new(0, 1);
    private static readonly BoardPosition West = new(-1, 0);
    private static readonly BoardPosition East = new(1, 0);

    private const int RoadToEast = 270;
    private const int RoadToWest = 90;

    private static GameState Game(params TileDefinition[] drawPile) =>
        GameState.Start(new GameSetup([new Player("red"), new Player("blue")], drawPile));

    [Fact]
    public void SnapshotCopiesTheCurrentState()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

        GameSnapshot snapshot = state.CaptureSnapshot();

        Assert.Single(snapshot.Board);
        Assert.Same(SampleTiles.StartingTile, snapshot.Board[snapshot.StartPosition]);
        Assert.Equal(new BoardPosition(0, 0), snapshot.StartPosition);
        Assert.Equal(new[] { "red", "blue" }, snapshot.Players.Select(player => player.Id));
        Assert.Equal(0, snapshot.CurrentPlayerIndex);
        Assert.Equal("red", snapshot.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceTile, snapshot.Phase);
        Assert.Null(snapshot.PlacedTilePosition);
        Assert.Same(SampleTiles.RoadEnd, snapshot.CurrentTile);
        Assert.Equal(2, snapshot.DrawPile.Count);
        Assert.Empty(snapshot.Meeples);
        Assert.All(snapshot.Players, player => Assert.Equal(0, snapshot.Scores[player.Id]));
    }

    [Fact]
    public void SnapshotIsIndependentOfLaterStateChanges()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        GameSnapshot snapshot = state.CaptureSnapshot();

        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "road")).IsAllowed);
        state.PassTurn();

        // Снимок остался прежним: старый этап, игрок, колода, поле и фигурки.
        Assert.Equal(TurnPhase.PlaceTile, snapshot.Phase);
        Assert.Equal("red", snapshot.CurrentPlayer.Id);
        Assert.Same(SampleTiles.RoadEnd, snapshot.CurrentTile);
        Assert.Equal(2, snapshot.DrawPile.Count);
        Assert.Single(snapshot.Board);
        Assert.Null(snapshot.PlacedTilePosition);
        Assert.Empty(snapshot.Meeples);
    }

    [Fact]
    public void SnapshotKeepsMeeplesAtTheMomentOfCapture()
    {
        GameState state = Game(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "monastery")).IsAllowed);

        GameSnapshot snapshot = state.CaptureSnapshot();
        MeeplePlacement meeple = Assert.Single(snapshot.Meeples);
        Assert.Equal("red", meeple.PlayerId);
        Assert.Equal(new FeatureSegmentRef(South, "monastery"), meeple.Segment);

        state.PassTurn();

        Assert.Equal("red", Assert.Single(snapshot.Meeples).PlayerId);
        Assert.Equal("blue", state.CurrentPlayer.Id);
    }

    [Fact]
    public void SnapshotFindsTheSamePlacementsAsTheReadyRules()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        GameSnapshot snapshot = state.CaptureSnapshot();

        IReadOnlyList<TilePlacement> fromSnapshot = snapshot.FindLegalPlacements();
        IReadOnlyList<TilePlacement> fromBoard =
            TilePlacementValidator.FindLegalPlacements(state.Board, SampleTiles.RoadEnd);

        Assert.NotEmpty(fromSnapshot);
        Assert.Equal(fromBoard.Count, fromSnapshot.Count);
        Assert.All(fromBoard, placement => Assert.Contains(placement, fromSnapshot));
    }

    [Fact]
    public void SnapshotValidationAcceptsMatchingRotations()
    {
        GameSnapshot snapshot = Game(SampleTiles.RoadEnd, SampleTiles.Monastery).CaptureSnapshot();

        Assert.True(snapshot.ValidatePlacement(new TilePlacement(South, 0)).IsAllowed);
        Assert.True(snapshot.ValidatePlacement(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(snapshot.ValidatePlacement(new TilePlacement(East, RoadToWest)).IsAllowed);
    }

    [Theory]
    [InlineData(0, 0, 0, TilePlacementError.Occupied)]
    [InlineData(9, 9, 0, TilePlacementError.NoAdjacentTile)]
    [InlineData(-1, 0, 0, TilePlacementError.SideMismatch)]
    public void SnapshotValidationUsesTheReadyPlacementRules(
        int x,
        int y,
        int rotationDegrees,
        TilePlacementError expected)
    {
        GameSnapshot snapshot = Game(SampleTiles.RoadEnd, SampleTiles.Monastery).CaptureSnapshot();

        TilePlacementResult result = snapshot.ValidatePlacement(new TilePlacement(new BoardPosition(x, y), rotationDegrees));

        Assert.Equal(expected, result.Error);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Fact]
    public void SnapshotValidationRejectsANonRightAngleRotation()
    {
        GameSnapshot snapshot = Game(SampleTiles.RoadEnd, SampleTiles.Monastery).CaptureSnapshot();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            snapshot.ValidatePlacement(new TilePlacement(South, 45)));
    }

    [Fact]
    public void SnapshotWithoutATileFindsNothingToPlace()
    {
        GameState state = Game(SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        GameSnapshot snapshot = state.CaptureSnapshot();

        Assert.Null(snapshot.CurrentTile);
        Assert.Empty(snapshot.FindLegalPlacements());
        Assert.Throws<InvalidOperationException>(() =>
            snapshot.ValidatePlacement(new TilePlacement(West, RoadToEast)));
    }

    [Fact]
    public void SnapshotBuildsTheFeatureGraphOfItsOwnBoard()
    {
        GameState state = Game(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        GameSnapshot snapshot = state.CaptureSnapshot();

        // Партия идёт дальше: в снимке новой плитки быть не должно.
        state.SkipMeeple();
        state.PassTurn();
        Assert.True(state.PlaceTile(new TilePlacement(new BoardPosition(0, 2), 0)).IsAllowed);

        BoardFeatureGraph graph = snapshot.BuildFeatureGraph();

        Assert.Equal(2, graph.GetSegmentsAt(South).Count);
        Assert.False(graph.HasTile(new BoardPosition(0, 2)));
    }

    [Fact]
    public void SnapshotFindsAvailableMeeplePlacementsOnThePlacedTile()
    {
        GameState state = Game(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        IReadOnlyList<FeatureSegmentRef> segments = state.CaptureSnapshot().FindAvailableMeeplePlacements();

        Assert.Equal(2, segments.Count);
        Assert.All(segments, segment => Assert.Equal(South, segment.Position));
        Assert.Contains(new FeatureSegmentRef(South, "monastery"), segments);
        Assert.Contains(new FeatureSegmentRef(South, "field"), segments);
    }

    [Fact]
    public void SnapshotExcludesOccupiedFeaturesFromMeeplePlacements()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        // Red занимает дорогу на западной плите.
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        // Blue выкладывает восточную плиту: дорога занята, поле свободно.
        Assert.True(state.PlaceTile(new TilePlacement(East, RoadToWest)).IsAllowed);

        FeatureSegmentRef only = Assert.Single(state.CaptureSnapshot().FindAvailableMeeplePlacements());
        Assert.Equal(new FeatureSegmentRef(East, "field"), only);
    }

    [Fact]
    public void SnapshotWithoutPlacedTileOrOutsideTheMeeplePhaseHasNoMeeplePlacements()
    {
        GameState state = Game(SampleTiles.Monastery, SampleTiles.Monastery);

        Assert.Empty(state.CaptureSnapshot().FindAvailableMeeplePlacements());

        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "monastery")).IsAllowed);

        // Ход перешёл на этап передачи: свободных участков для фигурки больше не ищем.
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
        Assert.Empty(state.CaptureSnapshot().FindAvailableMeeplePlacements());
    }

    [Fact]
    public void SnapshotWithoutFreeMeeplesHasNoMeeplePlacements()
    {
        GameState state = GameState.Start(new GameSetup(
            [new Player("red", 0), new Player("blue")],
            [SampleTiles.Monastery, SampleTiles.Monastery]));
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        Assert.Empty(state.CaptureSnapshot().FindAvailableMeeplePlacements());
    }
}
