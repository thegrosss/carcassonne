using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Game.TestTurns;
using Xunit;

namespace Carcassonne.Tests.Game;

public class TurnPhaseTests
{
    private readonly GameState state = StartGame(SampleTiles.RoadEnd, SampleTiles.Monastery);

    [Fact]
    public void TheGameStartsInTheTilePhase()
    {
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Equal("red", state.CurrentPlayer.Id);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Null(state.PlacedTilePosition);
    }

    [Fact]
    public void PlacingATileSwitchesToTheMeeplePhase()
    {
        TilePlacementResult result = state.PlaceTile(new TilePlacement(South, 0));

        Assert.True(result.IsAllowed);
        Assert.Null(result.Message);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
        Assert.Equal(South, state.PlacedTilePosition);
        Assert.Equal(2, state.PlacedTileCount);
        Assert.Same(SampleTiles.RoadEnd, state.Board[South]);

        // Плитка ушла из колоды, следующая ещё не вытянута.
        Assert.Equal(1, state.Deck.Count);
        Assert.Null(state.CurrentTile);
    }

    [Fact]
    public void SkippingTheMeepleSwitchesToThePassPhase()
    {
        state.PlaceTile(new TilePlacement(South, 0));

        state.SkipMeeple();

        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
        Assert.Empty(state.Meeples);
        Assert.Equal(South, state.PlacedTilePosition);
    }

    [Fact]
    public void PlacingAMeepleSwitchesToThePassPhase()
    {
        state.PlaceTile(new TilePlacement(South, 0));

        var segment = new FeatureSegmentRef(South, "road");
        MeeplePlacementResult result = state.PlaceMeeple(segment);

        Assert.True(result.IsAllowed);
        Assert.Null(result.Message);
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);

        MeeplePlacement meeple = Assert.Single(state.Meeples);
        Assert.Equal("red", meeple.PlayerId);
        Assert.Equal(segment, meeple.Segment);
        foreach (Player player in state.Players)
        {
            int expected = player.Id == meeple.PlayerId ? player.MeepleSupply - 1 : player.MeepleSupply;
            Assert.Equal(expected, MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, player));
        }
    }

    [Fact]
    public void TheTileIsPlacedWithTheRequestedRotation()
    {
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);

        TileDefinition placed = state.Board[West];
        Assert.Equal(TileTerrain.Road, placed.GetSide(TileSide.East));
        Assert.Equal(TileTerrain.Field, placed.GetSide(TileSide.North));
        Assert.Equal(TileTerrain.Field, placed.GetSide(TileSide.South));
        Assert.Equal(TileTerrain.Field, placed.GetSide(TileSide.West));
    }

    [Theory]
    [InlineData(-270)]
    [InlineData(450)]
    public void TheRotationIsNormalisedIntoFourRightAngles(int rotationDegrees)
    {
        Assert.True(state.PlaceTile(new TilePlacement(East, rotationDegrees)).IsAllowed);

        // Повороты -270° и 450° равноценны 90°: дорога выходит на запад.
        Assert.Equal(TileTerrain.Road, state.Board[East].GetSide(TileSide.West));
    }

    [Theory]
    [InlineData(45)]
    [InlineData(1)]
    public void ANonRightAngleRotationIsRejected(int rotationDegrees)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            state.PlaceTile(new TilePlacement(South, rotationDegrees)));

        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Equal(1, state.PlacedTileCount);
        Assert.Equal(2, state.Deck.Count);
    }

    [Theory]
    [InlineData(0, 0, 0, TilePlacementError.Occupied)]
    [InlineData(5, 5, 0, TilePlacementError.NoAdjacentTile)]
    [InlineData(-1, 0, 0, TilePlacementError.SideMismatch)]
    public void ARejectedPlacementKeepsTheTurnInTheTilePhase(
        int x,
        int y,
        int rotationDegrees,
        TilePlacementError expected)
    {
        AssertUnchanged(state, () =>
        {
            TilePlacementResult result = state.PlaceTile(new TilePlacement(new BoardPosition(x, y), rotationDegrees));

            Assert.False(result.IsAllowed);
            Assert.Equal(expected, result.Error);
            Assert.False(string.IsNullOrWhiteSpace(result.Message));

        });
    }

    [Fact]
    public void TheTilePhaseRejectsOtherActions()
    {
        AssertUnchanged(state, () =>
        {
            Assert.Throws<InvalidOperationException>(() => state.PassTurn());
            Assert.Throws<InvalidOperationException>(() => state.SkipMeeple());
            Assert.Throws<InvalidOperationException>(() =>
                state.PlaceMeeple(new FeatureSegmentRef(South, "road")));
        });
    }

    [Fact]
    public void TheMeeplePhaseRejectsPassingAndASecondTile()
    {
        state.PlaceTile(new TilePlacement(South, 0));

        AssertUnchanged(state, () =>
        {
            Assert.Throws<InvalidOperationException>(() => state.PassTurn());
            Assert.Throws<InvalidOperationException>(() => state.PlaceTile(new TilePlacement(West, RoadToEast)));
        });
    }

    [Fact]
    public void ThePassPhaseRejectsFurtherActions()
    {
        state.PlaceTile(new TilePlacement(South, 0));
        state.SkipMeeple();

        AssertUnchanged(state, () =>
        {
            Assert.Throws<InvalidOperationException>(() =>
                state.PlaceMeeple(new FeatureSegmentRef(South, "road")));
            Assert.Throws<InvalidOperationException>(() => state.SkipMeeple());
            Assert.Throws<InvalidOperationException>(() => state.PlaceTile(new TilePlacement(West, RoadToEast)));
        });
    }

    [Fact]
    public void AMeepleCannotBePlacedOnATileFromAnEarlierTurn()
    {
        Play(state, South, 0);

        Assert.True(state.PlaceTile(new TilePlacement(new BoardPosition(1, 1), 0)).IsAllowed);

        AssertUnchanged(state, () =>
        {
            MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

            Assert.False(result.IsAllowed);
            Assert.Equal(MeeplePlacementError.NotOnPlacedTile, result.Error);
        });
    }

    [Fact]
    public void APlayerCannotClaimAFeatureOccupiedByAnotherPlayersMeeple()
    {
        GameState state = StartGame(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        // Red замыкает западный конец дороги и ставит на неё фигурку.
        Play(state, West, RoadToEast, "road");

        // Blue выкладывает восточный конец: теперь это одна дорога с фигуркой Red.
        Assert.True(state.PlaceTile(new TilePlacement(East, RoadToWest)).IsAllowed);
        AssertUnchanged(state, () =>
        {
            MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(East, "road"));

            Assert.False(result.IsAllowed);
            Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
            Assert.Equal("red", Assert.Single(state.Meeples).PlayerId);
        });
        // Установку можно пропустить, и тогда ход передаётся.
        state.SkipMeeple();
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
    }

    [Fact]
    public void AFollowerMayBePlacedOnAFeatureCompletedByTheSameTile()
    {
        GameState state = StartGame(SampleTiles.RoadEnd, SampleTiles.RoadEnd);
        Play(state, West, RoadToEast);

        Assert.True(state.PlaceTile(new TilePlacement(East, RoadToWest)).IsAllowed);

        FeatureGroup road = BoardFeatureGraph.Build(state.Board).GetGroup(new FeatureSegmentRef(East, "road"));
        Assert.True(road.IsComplete);
        Assert.Equal(3, road.TileCount);

        // Фигурку можно поставить на объект, который завершается этой же плиткой.
        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(East, "road"));

        Assert.True(result.IsAllowed);
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
        Assert.Equal("blue", Assert.Single(state.Meeples).PlayerId);
    }

    [Fact]
    public void APlayerWithoutFreeMeeplesCanOnlySkip()
    {
        GameState state = GameState.Start(new GameSetup(
            [new Player("red", 0), new Player("blue")],
            [SampleTiles.RoadEnd, SampleTiles.Monastery]));
        state.PlaceTile(new TilePlacement(South, 0));

        AssertUnchanged(state, () =>
        {
            MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

            Assert.False(result.IsAllowed);
            Assert.Equal(MeeplePlacementError.NoMeeplesAvailable, result.Error);
        });
        state.SkipMeeple();
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
    }

    [Theory]
    [InlineData("monastery")]
    [InlineData("field")]
    public void APlayerMayClaimAnyFreeFeatureOfThePlacedTile(string featureId)
    {
        GameState state = StartGame(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, featureId));

        Assert.True(result.IsAllowed);
        Assert.Equal(featureId, Assert.Single(state.Meeples).Segment.FeatureId);
    }

    [Fact]
    public void AfterTheLastTileThereIsNothingLeftToPlace()
    {
        GameState state = StartGame(SampleTiles.Monastery);
        Play(state, South, 0);

        Assert.Equal(TurnPhase.Finished, state.CurrentPhase);
        Assert.Null(state.CurrentTile);
        Assert.Throws<InvalidOperationException>(() =>
            state.PlaceTile(new TilePlacement(new BoardPosition(0, 2), 0)));
        Assert.Equal(2, state.PlacedTileCount);
    }

    [Fact]
    public void AMeepleOnAnUnknownSegmentIsARejectedCall()
    {
        state.PlaceTile(new TilePlacement(South, 0));

        Assert.Throws<ArgumentException>(() =>
            state.PlaceMeeple(new FeatureSegmentRef(new BoardPosition(9, 9), "road")));
    }
}
