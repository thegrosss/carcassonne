using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using static Carcassonne.Tests.Game.TestTurns;
using Xunit;

namespace Carcassonne.Tests.Game;

// Задача 3.1: начальное состояние партии — игроки, стартовое поле и колода с заданным порядком.
public class GameStateTests
{
    private static readonly TileDefinition[] DrawPile =
    [
        SampleTiles.RoadEnd,
        SampleTiles.StraightRoad,
        SampleTiles.CurvedRoad,
        SampleTiles.Crossroads
    ];

    private static GameState StartedGame() =>
        GameState.Start(new GameSetup([new Player("red"), new Player("blue"), new Player("green")], DrawPile));

    private readonly GameState state = StartedGame();

    [Fact]
    public void StartPlacesTheStartingTileInTheCentre()
    {
        Assert.Equal(new BoardPosition(0, 0), state.StartPosition);
        var placement = TilePlacementValidator.Validate(state.Board, state.StartPosition, SampleTiles.RoadEnd);
        Assert.False(placement.IsAllowed);
        Assert.Equal(TilePlacementError.Occupied, placement.Error);
        Assert.Equal(1, state.PlacedTileCount);
        Assert.Single(state.Board);
        Assert.Same(state.StartTile, state.Board[state.StartPosition]);
        Assert.Same(SampleTiles.StartingTile, state.Board[new BoardPosition(0, 0)]);

        Assert.Equal(TileTerrain.City, state.StartTile.GetSide(TileSide.North));
        Assert.Equal(TileTerrain.Road, state.StartTile.GetSide(TileSide.East));
        Assert.Equal(TileTerrain.Field, state.StartTile.GetSide(TileSide.South));
        Assert.Equal(TileTerrain.Road, state.StartTile.GetSide(TileSide.West));
    }

    [Fact]
    public void TheStartingRoadSeparatesTheTwoFields()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(state.Board);

        Assert.Equal(4, graph.GetAllGroups().Count);
        Assert.Single(graph.GetGroups(TileFeatureType.City));
        Assert.Single(graph.GetGroups(TileFeatureType.Road));
        Assert.Equal(2, graph.GetGroups(TileFeatureType.Field).Count);
        Assert.NotSame(graph.GetGroup(state.StartPosition, "field"), graph.GetGroup(state.StartPosition, "north-field"));
    }

    [Fact]
    public void TheStartingTileFeaturesStayUnfinishedUntilNewTilesAreAdded()
    {
        BoardPosition centre = state.StartPosition;
        BoardFeatureGraph graph = BoardFeatureGraph.Build(state.Board);

        FeatureGroup city = graph.GetGroup(centre, "city");
        Assert.False(city.IsComplete);
        Assert.Equal(TileSide.North, Assert.Single(city.OpenExits).Exit.Side);

        FeatureGroup road = graph.GetGroup(centre, "road");
        Assert.False(road.IsComplete);
        Assert.Equal(2, road.OpenExits.Count);
        Assert.Contains(road.OpenExits, exit => exit.Exit.Side == TileSide.West);
        Assert.Contains(road.OpenExits, exit => exit.Exit.Side == TileSide.East);

        FeatureGroup field = graph.GetGroup(centre, "field");
        Assert.False(field.IsComplete);
        Assert.Equal(4, field.OpenExits.Count);
        Assert.Contains(field.OpenExits, exit => exit.Exit == new FeatureExit(TileSide.East, EdgeSlot.AfterCenter));
        Assert.Contains(field.OpenExits, exit => exit.Exit == new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter));
        Assert.Equal(2, field.OpenExits.Count(exit => exit.Exit.Side == TileSide.South));

        // Незавершённые объекты очков не приносят — так же, как в готовом подсчёте (задачи 2.3–2.4).
        Assert.False(RoadScoring.Score(graph, new FeatureSegmentRef(centre, "road"), []).IsCompleted);
        Assert.False(CityScoring.Score(graph, new FeatureSegmentRef(centre, "city"), []).IsCompleted);
    }

    [Fact]
    public void DrawingTheDeckInOrderLeavesTheStartingTile()
    {
        Assert.Equal(DrawPile.Length, state.Deck.Count);
        Assert.Equal(DrawPile.Select(tile => tile.Id), state.Deck.Remaining.Select(tile => tile.Id));
        Assert.Same(DrawPile[0], state.Deck.Peek());
        Assert.Equal(1, state.PlacedTileCount);

        Assert.Equal(DrawPile.Select(tile => tile.Id), DrawAll(state.Deck));
        Assert.True(state.Deck.IsEmpty);
        Assert.Equal(0, state.Deck.Count);
        Assert.Equal(1, state.PlacedTileCount);
        Assert.Same(state.StartTile, state.Board[state.StartPosition]);
    }

    [Fact]
    public void TheSameSetupProducesTheSameInitialState()
    {
        GameState second = StartedGame();

        Assert.Equal(DrawAll(state.Deck), DrawAll(second.Deck));
        Assert.Equal(state.Board.Keys, second.Board.Keys);
    }

    [Fact]
    public void PlayersStartInOrderWithZeroScoresAndAllMeeples()
    {
        Assert.Equal(new[] { "red", "blue", "green" }, state.Players.Select(player => player.Id));
        Assert.Equal(0, state.CurrentPlayerIndex);
        Assert.Equal("red", state.CurrentPlayer.Id);

        Assert.Equal(state.Players.Count, state.Scores.Count);
        Assert.All(state.Players, player => Assert.Equal(0, state.GetScore(player.Id)));
        Assert.All(state.Players, player => Assert.Equal(0, state.Scores[player.Id]));

        Assert.Empty(state.Meeples);
        Assert.All(state.Players, player => Assert.Equal(
            player.MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, player)));
    }

    [Fact]
    public void TheScoreOfAnUnknownPlayerIsRejected()
    {
        Assert.Throws<KeyNotFoundException>(() => state.GetScore("yellow"));
        Assert.Throws<ArgumentException>(() => state.GetScore(" "));
    }

    [Fact]
    public void StartHonoursACustomStartingPositionAndTile()
    {
        var position = new BoardPosition(-2, 3);

        GameState state = GameState.Start(new GameSetup(
            [new Player("red"), new Player("blue")],
            DrawPile,
            SampleTiles.Monastery,
            position));

        Assert.Equal(position, state.StartPosition);
        Assert.Same(SampleTiles.Monastery, state.StartTile);
        Assert.Equal(1, state.PlacedTileCount);
        Assert.True(state.Board.ContainsKey(position));
        Assert.False(state.Board.ContainsKey(new BoardPosition(0, 0)));
    }

    [Fact]
    public void StateDoesNotDependOnTheListsUsedToBuildTheSetup()
    {
        var players = new List<Player> { new("red"), new("blue") };
        var tiles = new List<TileDefinition> { SampleTiles.RoadEnd, SampleTiles.StraightRoad };
        GameState state = GameState.Start(new GameSetup(players, tiles));

        players.Clear();
        tiles.Clear();

        Assert.Equal(2, state.Players.Count);
        Assert.Equal(2, state.Deck.Count);
        Assert.Equal(1, state.PlacedTileCount);
    }

    [Fact]
    public void StartRejectsANullSetup()
    {
        Assert.Throws<ArgumentNullException>(() => GameState.Start(null!));
    }

    [Fact]
    public void TheStartingBoardAcceptsTheFirstTileOfTheDeck()
    {
        TileDefinition first = state.Deck.Peek();

        IReadOnlyList<TilePlacement> placements = TilePlacementValidator.FindLegalPlacements(state.Board, first);

        Assert.NotEmpty(placements);

        // На поле только стартовая плитка, поэтому все клетки — её соседи.
        Assert.All(placements, placement =>
            Assert.Equal(1, Math.Abs(placement.Position.X - state.StartPosition.X) +
                Math.Abs(placement.Position.Y - state.StartPosition.Y)));

        // Каждое найденное размещение действительно проходит проверку правил (задача 1.4).
        foreach (TilePlacement placement in placements)
        {
            TileDefinition rotated = FeatureGraphTestBoard.Rotated(first, placement.RotationDegrees / 90);
            Assert.True(TilePlacementValidator.Validate(state.Board, placement.Position, rotated).IsAllowed);
        }
    }

    [Fact]
    public void DemoStartsWithFortyEightTilesAndFiveMeeplesPerPlayer()
    {
        TileDefinition[] tiles = [.. Enumerable.Repeat(SampleTiles.StraightRoad, 46), SampleTiles.RoadEnd];

        GameState state = GameState.Start(GameSetup.CreateDemo(["red", "blue", "green"], tiles));

        Assert.Equal(GameSetup.DemoTileCount, state.PlacedTileCount + state.Deck.Count);
        Assert.Equal(47, state.Deck.Count);
        Assert.Equal(1, state.PlacedTileCount);
        Assert.All(state.Players, player => Assert.Equal(GameSetup.DemoMeepleSupply, player.MeepleSupply));
        Assert.All(state.Players, player => Assert.Equal(
            GameSetup.DemoMeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, player)));

        Assert.Equal(tiles.Select(tile => tile.Id), DrawAll(state.Deck));
        Assert.True(state.Deck.IsEmpty);
        Assert.Equal(1, state.PlacedTileCount);
    }
}
