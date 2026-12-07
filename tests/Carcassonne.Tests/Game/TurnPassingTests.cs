using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Подблок 3.3: передача хода, выдача следующей плитки и неизменность состояния при отказе.
// Передача хода завершает действия хода: активный игрок меняется по часовой стрелке, а из
// колоды ему предлагается следующая плитка. Любое отклонённое действие не меняет ни очередь,
// ни счёт, ни поле, ни колоду, ни фигурки.
public class TurnPassingTests
{
    private static readonly string[] PlayerIds = ["red", "blue", "green", "yellow", "black"];

    // Клетки вокруг стартовой плитки: на юге поле, на западе и востоке — дорога.
    private static readonly BoardPosition South = new(0, 1);
    private static readonly BoardPosition West = new(-1, 0);
    private static readonly BoardPosition East = new(1, 0);

    // RoadEnd с поворотом 270° выходит дорогой на восток и подходит к западной стороне стартовой плитки.
    private const int RoadToEast = 270;

    // RoadEnd с поворотом 90° выходит дорогой на запад и подходит к восточной стороне стартовой плитки.
    private const int RoadToWest = 90;

    private static GameState GameWithPlayers(int playerCount, params TileDefinition[] drawPile) =>
        GameState.Start(new GameSetup(
            [.. PlayerIds.Take(playerCount).Select(id => new Player(id))],
            drawPile));

    private static GameState TwoPlayerGame(params TileDefinition[] drawPile) =>
        GameWithPlayers(2, drawPile);

    private static GameState ThreePlayerGame(params TileDefinition[] drawPile) =>
        GameWithPlayers(3, drawPile);

    // Полный ход без фигурки: выложить плитку, пропустить установку, передать ход.
    private static void PlayTurnWithoutMeeple(GameState state, TilePlacement placement)
    {
        Assert.True(state.PlaceTile(placement).IsAllowed);
        state.SkipMeeple();
        state.PassTurn();
    }

    // Снимок всего наблюдаемого состояния: очередь, этап, колода, поле с поворотами плиток,
    // фигурки и счёт. Сравнение снимков доказывает, что отклонённое действие ничего не изменило.
    private static string[] Snapshot(GameState state) =>
    [
        $"игрок: {state.CurrentPlayer.Id} (индекс {state.CurrentPlayerIndex})",
        $"этап: {state.CurrentPhase}",
        $"клетка хода: {(state.PlacedTilePosition is { } placed ? $"({placed.X}, {placed.Y})" : "нет")}",
        .. state.Deck.Remaining.Select(tile => $"колода: {tile.Id}"),
        .. state.Board
            .OrderBy(pair => pair.Key.Y)
            .ThenBy(pair => pair.Key.X)
            .Select(pair => $"поле: ({pair.Key.X}, {pair.Key.Y}) {Describe(pair.Value)}"),
        .. state.Meeples.Select(meeple => $"фигурка: {meeple.PlayerId} на {meeple.Segment}"),
        .. state.Players.Select(player => $"счёт: {player.Id} = {state.GetScore(player.Id)}")
    ];

    // Идентификатора плитки мало: поворот меняет её стороны, поэтому они тоже входят в снимок.
    private static string Describe(TileDefinition tile) =>
        $"{tile.Id} [С:{tile.GetSide(TileSide.North)} В:{tile.GetSide(TileSide.East)} " +
        $"Ю:{tile.GetSide(TileSide.South)} З:{tile.GetSide(TileSide.West)}]";

    private static void AssertSameState(string[] before, GameState state) =>
        Assert.Equal(before, Snapshot(state));

    [Fact]
    public void TheFirstTurnBelongsToTheFirstPlayerAndOffersTheFirstTile()
    {
        GameState state = TwoPlayerGame(SampleTiles.Monastery, SampleTiles.RoadEnd);

        Assert.Equal(0, state.CurrentPlayerIndex);
        Assert.Equal("red", state.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Same(SampleTiles.Monastery, state.CurrentTile);

        // Плитка выдаётся из колоды в момент выкладывания, поэтому до него колода не меняется.
        Assert.Equal(2, state.Deck.Count);
    }

    [Fact]
    public void PassingTheTurnChangesTheActivePlayerAndKeepsEverythingElse()
    {
        GameState state = TwoPlayerGame(SampleTiles.Monastery, SampleTiles.RoadEnd);
        state.PlaceTile(new TilePlacement(South, 0));
        state.SkipMeeple();

        state.PassTurn();

        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(1, state.CurrentPlayerIndex);
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Null(state.PlacedTilePosition);

        // Изменился только активный игрок: поле, колода, фигурки и счёт те же.
        Assert.Equal(2, state.PlacedTileCount);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Empty(state.Meeples);
        Assert.All(state.Players, player => Assert.Equal(0, state.GetScore(player.Id)));
    }

    [Fact]
    public void PassingTheTurnOnlyAfterTheMeeplePhaseChangesTheActivePlayer()
    {
        GameState state = TwoPlayerGame(SampleTiles.Monastery, SampleTiles.Monastery);

        // После выкладывания плитки и пропуска фигурки ход ещё у Red: действия хода не завершены.
        state.PlaceTile(new TilePlacement(South, 0));
        Assert.Equal("red", state.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);

        state.SkipMeeple();
        Assert.Equal("red", state.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);

        state.PassTurn();
        Assert.Equal("blue", state.CurrentPlayer.Id);
    }

    [Fact]
    public void EachPassHandsTheNextTileOfTheDeckToTheNextPlayer()
    {
        GameState state = TwoPlayerGame(
            SampleTiles.Monastery,
            SampleTiles.RoadEnd,
            SampleTiles.CurvedRoad);

        Assert.Same(SampleTiles.Monastery, state.CurrentTile);

        PlayTurnWithoutMeeple(state, new TilePlacement(South, 0));

        // Blue получил вторую плитку заданного порядка.
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Equal(2, state.Deck.Count);

        PlayTurnWithoutMeeple(state, new TilePlacement(new BoardPosition(1, 1), 0));

        // Ход снова у Red, и ему выдана третья плитка.
        Assert.Equal("red", state.CurrentPlayer.Id);
        Assert.Same(SampleTiles.CurvedRoad, state.CurrentTile);
        Assert.Equal(1, state.Deck.Count);
    }

    [Fact]
    public void EveryTurnGivesTheNextTileOfTheDeckInTheGivenOrder()
    {
        GameState state = ThreePlayerGame(
            SampleTiles.RoadEnd,
            SampleTiles.Monastery,
            SampleTiles.CurvedRoad,
            SampleTiles.RoadEnd);

        string[] expectedPlayers = ["red", "blue", "green", "red"];
        string[] expectedTiles = ["sample-road-end", "sample-monastery", "sample-curved-road", "sample-road-end"];
        TilePlacement[] placements =
        [
            new(new(0, 1), 0),
            new(new(1, 1), 0),
            new(new(0, 2), 0),
            new(new(-1, 1), 0)
        ];

        for (int turn = 0; turn < placements.Length; turn++)
        {
            Assert.Equal(expectedPlayers[turn], state.CurrentPlayer.Id);
            Assert.Equal(expectedTiles[turn], state.CurrentTile?.Id);

            Assert.True(state.PlaceTile(placements[turn]).IsAllowed);
            Assert.Equal(expectedTiles[turn], state.Board[placements[turn].Position].Id);

            state.SkipMeeple();
            state.PassTurn();
        }

        Assert.Equal(5, state.PlacedTileCount);
        Assert.True(state.Deck.IsEmpty);
    }

    [Fact]
    public void FivePlayersPassTheTurnInACircleAndComeBackToTheFirst()
    {
        GameState state = GameWithPlayers(
            5,
            SampleTiles.Monastery,
            SampleTiles.Monastery,
            SampleTiles.Monastery,
            SampleTiles.Monastery,
            SampleTiles.Monastery,
            SampleTiles.Monastery);

        TilePlacement[] placements =
        [
            new(new(0, 1), 0),
            new(new(0, 2), 0),
            new(new(1, 1), 0),
            new(new(-1, 1), 0),
            new(new(1, 2), 0),
            new(new(2, 1), 0)
        ];

        for (int turn = 0; turn < placements.Length; turn++)
        {
            Assert.Equal(PlayerIds[turn % PlayerIds.Length], state.CurrentPlayer.Id);
            Assert.Equal(turn % PlayerIds.Length, state.CurrentPlayerIndex);

            PlayTurnWithoutMeeple(state, placements[turn]);
        }

        // Шестой ход достался Blue: после Black очередь снова идёт с начала списка.
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(1, state.CurrentPlayerIndex);
        Assert.Equal(7, state.PlacedTileCount);
        Assert.True(state.Deck.IsEmpty);
    }

    [Fact]
    public void ATurnCannotBePassedTwice()
    {
        GameState state = TwoPlayerGame(SampleTiles.Monastery, SampleTiles.Monastery, SampleTiles.Monastery);
        PlayTurnWithoutMeeple(state, new TilePlacement(South, 0));

        Assert.Throws<InvalidOperationException>(() => state.PassTurn());

        // Отклонённое действие не пропустило Blue и не выдало лишнюю плитку.
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(1, state.CurrentPlayerIndex);
        Assert.Equal(2, state.Deck.Count);
        Assert.Equal(2, state.PlacedTileCount);
    }

    [Theory]
    [InlineData(0, 0, 0, TilePlacementError.Occupied)]
    [InlineData(9, 9, 0, TilePlacementError.NoAdjacentTile)]
    [InlineData(-1, 0, 0, TilePlacementError.SideMismatch)]
    public void ARejectedTilePlacementLeavesTheStateAndTheTurnUnchanged(
        int x,
        int y,
        int rotationDegrees,
        TilePlacementError expected)
    {
        GameState state = TwoPlayerGame(SampleTiles.RoadEnd, SampleTiles.Monastery);
        string[] before = Snapshot(state);

        TilePlacementResult result = state.PlaceTile(new TilePlacement(new BoardPosition(x, y), rotationDegrees));

        Assert.False(result.IsAllowed);
        Assert.Equal(expected, result.Error);
        AssertSameState(before, state);

        // Та же плитка всё ещё доступна текущему игроку.
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
    }

    [Fact]
    public void ARejectedMeeplePlacementLeavesTheStateAndTheTurnUnchanged()
    {
        GameState state = TwoPlayerGame(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        // Red замыкает западный конец дороги и ставит на неё фигурку.
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        // Blue выкладывает восточный конец: это та же дорога, что занята фигуркой Red.
        Assert.True(state.PlaceTile(new TilePlacement(East, RoadToWest)).IsAllowed);
        string[] before = Snapshot(state);

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(East, "road"));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
        AssertSameState(before, state);

        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
        Assert.Equal("red", Assert.Single(state.Meeples).PlayerId);
    }

    [Fact]
    public void ARejectedMeeplePlacementOnAnEarlierTileLeavesTheStateUnchanged()
    {
        GameState state = TwoPlayerGame(SampleTiles.RoadEnd, SampleTiles.Monastery);
        PlayTurnWithoutMeeple(state, new TilePlacement(South, 0));
        Assert.True(state.PlaceTile(new TilePlacement(new BoardPosition(1, 1), 0)).IsAllowed);

        string[] before = Snapshot(state);

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NotOnPlacedTile, result.Error);
        AssertSameState(before, state);
    }

    [Fact]
    public void ARejectedMeeplePlacementWithoutFreeMeeplesLeavesTheStateUnchanged()
    {
        GameState state = GameState.Start(new GameSetup(
            [new Player("red", 0), new Player("blue", 5)],
            [SampleTiles.RoadEnd, SampleTiles.Monastery]));
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        string[] before = Snapshot(state);

        MeeplePlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, "road"));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NoMeeplesAvailable, result.Error);
        AssertSameState(before, state);
    }

    [Fact]
    public void AnActionOnTheWrongPhaseLeavesTheStateAndTheTurnUnchanged()
    {
        GameState state = TwoPlayerGame(SampleTiles.RoadEnd, SampleTiles.Monastery);
        string[] atStart = Snapshot(state);

        Assert.Throws<InvalidOperationException>(() => state.PassTurn());
        Assert.Throws<InvalidOperationException>(() => state.SkipMeeple());
        AssertSameState(atStart, state);

        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        string[] afterTile = Snapshot(state);

        Assert.Throws<InvalidOperationException>(() => state.PlaceTile(new TilePlacement(West, RoadToEast)));
        Assert.Throws<InvalidOperationException>(() => state.PassTurn());
        AssertSameState(afterTile, state);
    }

    [Fact]
    public void RejectedActionsDoNotConsumeTheDeckNorSkipTheQueue()
    {
        GameState state = TwoPlayerGame(
            SampleTiles.RoadEnd,
            SampleTiles.RoadEnd,
            SampleTiles.Monastery);

        // Два отказа подряд: клетка без соседа и несовпадение стороны.
        Assert.Equal(TilePlacementError.NoAdjacentTile, state.PlaceTile(new TilePlacement(new BoardPosition(9, 9), 0)).Error);
        Assert.Equal(TilePlacementError.SideMismatch, state.PlaceTile(new TilePlacement(West, 0)).Error);

        // После отказов первая плитка колоды всё ещё у Red.
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Equal(3, state.Deck.Count);

        PlayTurnWithoutMeeple(state, new TilePlacement(West, RoadToEast));

        // Выложена именно первая плитка, а Blue получил вторую — очередь не сбилась.
        Assert.Equal("sample-road-end", state.Board[West].Id);
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Equal(2, state.Deck.Count);
    }

    [Fact]
    public void RejectedActionsKeepTheTurnOrderListUnchanged()
    {
        GameState state = ThreePlayerGame(SampleTiles.RoadEnd, SampleTiles.Monastery, SampleTiles.Monastery);
        string[] orderBefore = [.. state.Players.Select(player => player.Id)];

        state.PlaceTile(new TilePlacement(new BoardPosition(9, 9), 0));
        state.PlaceTile(new TilePlacement(West, 0));
        Assert.Throws<InvalidOperationException>(() => state.PassTurn());

        Assert.Equal(orderBefore, state.Players.Select(player => player.Id).ToArray());
        Assert.Equal(0, state.CurrentPlayerIndex);
        Assert.Equal("red", state.CurrentPlayer.Id);
    }

    [Fact]
    public void PassingTheTurnDoesNotChangeTheScoreOrReturnMeeples()
    {
        GameState state = ThreePlayerGame(SampleTiles.Monastery, SampleTiles.Monastery, SampleTiles.Monastery);
        int[] scoresBefore = [.. state.Players.Select(player => state.GetScore(player.Id))];

        state.PlaceTile(new TilePlacement(South, 0));
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "monastery")).IsAllowed);
        state.PassTurn();

        // Монастырь ещё не окружён, поэтому ход не приносит очков и не возвращает фигурку.
        Assert.Equal(scoresBefore, state.Players.Select(player => state.GetScore(player.Id)).ToArray());
        Assert.Equal("red", Assert.Single(state.Meeples).PlayerId);
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
    }

    [Fact]
    public void MeeplesOfFinishedTurnsStayOnTheBoardAcrossPasses()
    {
        GameState state = TwoPlayerGame(
            SampleTiles.RoadEnd,
            SampleTiles.Monastery,
            SampleTiles.Monastery);

        state.PlaceTile(new TilePlacement(South, 0));
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "road")).IsAllowed);
        state.PassTurn();

        PlayTurnWithoutMeeple(state, new TilePlacement(new BoardPosition(1, 1), 0));

        MeeplePlacement meeple = Assert.Single(state.Meeples);
        Assert.Equal("red", meeple.PlayerId);
        Assert.Equal(new FeatureSegmentRef(South, "road"), meeple.Segment);

        // Занятая фигурка Red по-прежнему уменьшает его запас, у Blue запас не тронут.
        Assert.Equal(
            state.Players[0].MeepleSupply - 1,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, state.Players[0]));
        Assert.Equal(
            state.Players[1].MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, state.Players[1]));
    }
}
