using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Подблок 3.2: фазы хода — выложить плитку → поставить или пропустить фигурку → передать ход.
public class TurnPhaseTests
{
    // Клетки вокруг стартовой плитки: на юге поле, на западе и востоке — дорога.
    private static readonly BoardPosition South = new(0, 1);
    private static readonly BoardPosition North = new(0, -1);
    private static readonly BoardPosition West = new(-1, 0);
    private static readonly BoardPosition East = new(1, 0);

    // RoadEnd с поворотом 270° выходит дорогой на восток и подходит к западной стороне стартовой плитки.
    private const int RoadToEast = 270;

    // RoadEnd с поворотом 90° выходит дорогой на запад и подходит к восточной стороне стартовой плитки.
    private const int RoadToWest = 90;

    private static GameState Game(params TileDefinition[] drawPile) =>
        GameState.Start(new GameSetup([new Player("red"), new Player("blue")], drawPile));

    private static GameState ThreePlayerGame(params TileDefinition[] drawPile) =>
        GameState.Start(new GameSetup(
            [new Player("red"), new Player("blue"), new Player("green")],
            drawPile));

    [Fact]
    public void TheGameStartsInTheTilePhase()
    {
        GameState state = Game(SampleTiles.RoadEnd);

        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Equal("red", state.CurrentPlayer.Id);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Null(state.PlacedTilePosition);
    }

    // Переходы «поставить плитку → поставить или пропустить фигурку → передать ход» (правила, п. 3).
    [Fact]
    public void ATurnGoesThroughTileMeepleAndPassPhases()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);

        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "road")).IsAllowed);
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);

        state.PassTurn();
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Equal("blue", state.CurrentPlayer.Id);
    }

    [Fact]
    public void PlacingATileSwitchesToTheMeeplePhase()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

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
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));

        state.SkipMeeple();

        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
        Assert.Empty(state.Meeples);
        Assert.Equal(South, state.PlacedTilePosition);
    }

    [Fact]
    public void PlacingAMeepleSwitchesToThePassPhase()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));

        var segment = new FeatureSegmentRef(South, "road");
        MeeplePlacementResult result = state.PlaceMeeple(segment);

        Assert.True(result.IsAllowed);
        Assert.Null(result.Message);
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);

        MeeplePlacement meeple = Assert.Single(state.Meeples);
        Assert.Equal("red", meeple.PlayerId);
        Assert.Equal(segment, meeple.Segment);
    }

    [Fact]
    public void PassingTheTurnGivesItToTheNextPlayerAndStartsANewTilePhase()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));
        state.SkipMeeple();

        state.PassTurn();

        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(1, state.CurrentPlayerIndex);
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Null(state.PlacedTilePosition);
        Assert.Same(SampleTiles.Monastery, state.CurrentTile);
        Assert.Equal(1, state.Deck.Count);
    }

    [Fact]
    public void PassingTheTurnKeepsTheMeepleOnTheBoard()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));
        state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        state.PassTurn();

        Assert.Equal("red", Assert.Single(state.Meeples).PlayerId);
        Assert.Equal("blue", state.CurrentPlayer.Id);
    }

    [Fact]
    public void TheTileIsPlacedWithTheRequestedRotation()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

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
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

        Assert.True(state.PlaceTile(new TilePlacement(East, rotationDegrees)).IsAllowed);

        // Повороты -270° и 450° равноценны 90°: дорога выходит на запад.
        Assert.Equal(TileTerrain.Road, state.Board[East].GetSide(TileSide.West));
    }

    [Theory]
    [InlineData(45)]
    [InlineData(1)]
    public void ANonRightAngleRotationIsRejected(int rotationDegrees)
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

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
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

        TilePlacementResult result = state.PlaceTile(new TilePlacement(new BoardPosition(x, y), rotationDegrees));

        Assert.False(result.IsAllowed);
        Assert.Equal(expected, result.Error);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));

        // Отказ не меняет ни поле, ни колоду, ни этап: плитку можно поставить иначе.
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Equal(1, state.PlacedTileCount);
        Assert.Equal(2, state.Deck.Count);
        Assert.Null(state.PlacedTilePosition);
    }

    [Fact]
    public void TheTilePhaseRejectsOtherActions()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);

        Assert.Throws<InvalidOperationException>(() => state.PassTurn());
        Assert.Throws<InvalidOperationException>(() => state.SkipMeeple());
        Assert.Throws<InvalidOperationException>(() =>
            state.PlaceMeeple(new FeatureSegmentRef(South, "road")));
    }

    [Fact]
    public void TheMeeplePhaseRejectsPassingAndASecondTile()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));

        Assert.Throws<InvalidOperationException>(() => state.PassTurn());
        Assert.Throws<InvalidOperationException>(() => state.PlaceTile(new TilePlacement(West, RoadToEast)));

        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
        Assert.Equal(1, state.Deck.Count);
    }

    [Fact]
    public void ThePassPhaseRejectsFurtherActions()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));
        state.SkipMeeple();

        Assert.Throws<InvalidOperationException>(() =>
            state.PlaceMeeple(new FeatureSegmentRef(South, "road")));
        Assert.Throws<InvalidOperationException>(() => state.SkipMeeple());
        Assert.Throws<InvalidOperationException>(() => state.PlaceTile(new TilePlacement(West, RoadToEast)));
    }

    [Fact]
    public void AMeepleCannotBePlacedOnATileFromAnEarlierTurn()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));
        state.SkipMeeple();
        state.PassTurn();

        Assert.True(state.PlaceTile(new TilePlacement(new BoardPosition(1, 1), 0)).IsAllowed);

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NotOnPlacedTile, result.Error);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
        Assert.Empty(state.Meeples);
    }

    [Fact]
    public void APlayerCannotClaimAFeatureOccupiedByAnotherPlayersMeeple()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        // Red замыкает западный конец дороги и ставит на неё фигурку.
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        // Blue выкладывает восточный конец: теперь это одна дорога с фигуркой Red.
        Assert.True(state.PlaceTile(new TilePlacement(East, RoadToWest)).IsAllowed);
        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(East, "road"));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
        Assert.Equal("red", Assert.Single(state.Meeples).PlayerId);

        // Установку можно пропустить, и тогда ход передаётся.
        state.SkipMeeple();
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
    }

    [Fact]
    public void AFollowerMayBePlacedOnAFeatureCompletedByTheSameTile()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd);
        state.PlaceTile(new TilePlacement(West, RoadToEast));
        state.SkipMeeple();
        state.PassTurn();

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

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NoMeeplesAvailable, result.Error);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
        Assert.Empty(state.Meeples);

        state.SkipMeeple();
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
    }

    [Theory]
    [InlineData("monastery")]
    [InlineData("field")]
    public void APlayerMayClaimAnyFreeFeatureOfThePlacedTile(string featureId)
    {
        GameState state = Game(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, featureId));

        Assert.True(result.IsAllowed);
        Assert.Equal(featureId, Assert.Single(state.Meeples).Segment.FeatureId);
    }

    [Fact]
    public void PlayersTakeTurnsClockwiseAndTheOrderWrapsAround()
    {
        GameState state = ThreePlayerGame(
            SampleTiles.Monastery,
            SampleTiles.Monastery,
            SampleTiles.Monastery,
            SampleTiles.Monastery);

        string[] expectedPlayers = ["red", "blue", "green", "red"];
        BoardPosition[] positions = [South, new(0, 2), new(1, 1), new(-1, 1)];

        for (int turn = 0; turn < expectedPlayers.Length; turn++)
        {
            Assert.Equal(expectedPlayers[turn], state.CurrentPlayer.Id);
            Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);

            Assert.True(state.PlaceTile(new TilePlacement(positions[turn], 0)).IsAllowed);
            Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);

            state.SkipMeeple();
            Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);

            state.PassTurn();
        }

        Assert.Equal(5, state.PlacedTileCount);
        Assert.True(state.Deck.IsEmpty);

        // После четырёх ходов трёх игроков ход снова у Blue.
        Assert.Equal("blue", state.CurrentPlayer.Id);
    }

    [Fact]
    public void EachTurnUsesTheNextTileOfTheDeckInTheGivenOrder()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.CityEnd, SampleTiles.Monastery);

        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        state.SkipMeeple();
        state.PassTurn();

        Assert.Same(SampleTiles.CityEnd, state.CurrentTile);
        Assert.True(state.PlaceTile(new TilePlacement(North, 180)).IsAllowed);
        state.SkipMeeple();
        state.PassTurn();

        Assert.Same(SampleTiles.Monastery, state.CurrentTile);
        Assert.Equal(1, state.Deck.Count);
        Assert.Equal(3, state.PlacedTileCount);
    }

    [Fact]
    public void AfterTheLastTileThereIsNothingLeftToPlace()
    {
        GameState state = Game(SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));
        state.SkipMeeple();
        state.PassTurn();

        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Null(state.CurrentTile);
        Assert.Throws<InvalidOperationException>(() =>
            state.PlaceTile(new TilePlacement(new BoardPosition(0, 2), 0)));
        Assert.Equal(2, state.PlacedTileCount);
    }

    [Fact]
    public void AMeepleOnAnUnknownSegmentIsARejectedCall()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        state.PlaceTile(new TilePlacement(South, 0));

        Assert.Throws<ArgumentException>(() =>
            state.PlaceMeeple(new FeatureSegmentRef(new BoardPosition(9, 9), "road")));
    }

    [Fact]
    public void PlacingAMeepleReducesOnlyTheCurrentPlayersFreeSupply()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.Monastery);
        Player red = state.Players[0];
        Player blue = state.Players[1];

        state.PlaceTile(new TilePlacement(South, 0));
        state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.Equal(
            red.MeepleSupply - 1,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, red));
        Assert.Equal(
            blue.MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, blue));
    }
}
