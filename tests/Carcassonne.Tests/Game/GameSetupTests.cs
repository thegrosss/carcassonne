using Carcassonne.Core.Board;
using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Задача 3.1: параметры партии — игроки, стартовое поле и колода с заданным порядком.
public class GameSetupTests
{
    private static readonly TileDefinition[] DrawPile =
    [
        SampleTiles.RoadEnd,
        SampleTiles.StraightRoad,
        SampleTiles.CurvedRoad
    ];

    private static Player[] Players(params string[] ids) => [.. ids.Select(id => new Player(id))];

    [Fact]
    public void SetupKeepsTurnOrderSuppliesAndStartingPosition()
    {
        Player[] players = [new("red", 5), new("blue"), new("green")];
        var setup = new GameSetup(players, DrawPile);
        Assert.Equal(players, setup.Players);
        Assert.Equal(new[] { 5, Player.StandardMeepleSupply, Player.StandardMeepleSupply }, setup.Players.Select(p => p.MeepleSupply));
        Assert.Equal(DrawPile, setup.DrawPile);
        Assert.Same(SampleTiles.StartingTile, setup.StartTile);
        Assert.Equal(new BoardPosition(0, 0), setup.StartPosition);
        Assert.Equal(GameSetup.DefaultStartPosition, setup.StartPosition);
    }

    [Fact]
    public void SetupKeepsACustomStartingTileAndPosition()
    {
        var position = new BoardPosition(2, -1);

        GameSetup setup = new(Players("red", "blue"), DrawPile, SampleTiles.Monastery, position);

        Assert.Same(SampleTiles.Monastery, setup.StartTile);
        Assert.Equal(position, setup.StartPosition);
    }

    [Fact]
    public void SetupDoesNotDependOnLaterChangesToTheSources()
    {
        var players = new List<Player> { new("red"), new("blue") };
        var tiles = new List<TileDefinition> { SampleTiles.RoadEnd };
        GameSetup setup = new(players, tiles);

        players.Clear();
        tiles.Clear();

        Assert.Equal(2, setup.Players.Count);
        Assert.Single(setup.DrawPile);
    }

    [Fact]
    public void SetupAcceptsTheMinimumAndMaximumNumberOfPlayers()
    {
        Assert.Equal(GameSetup.MinPlayers, new GameSetup(Players("a", "b"), DrawPile).Players.Count);
        Assert.Equal(GameSetup.MaxPlayers, new GameSetup(Players("a", "b", "c", "d", "e"), DrawPile).Players.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(6)]
    public void SetupRejectsAnUnsupportedNumberOfPlayers(int count)
    {
        Player[] players = [.. Enumerable.Range(0, count).Select(index => new Player($"player-{index}"))];

        ArgumentException error = Assert.Throws<ArgumentException>(() => new GameSetup(players, DrawPile));

        Assert.Contains("от 2 до 5", error.Message);
    }

    [Fact]
    public void SetupRejectsDuplicatePlayerIds()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new GameSetup(Players("red", "red"), DrawPile));

        Assert.Contains("red", error.Message);
    }

    [Fact]
    public void SetupRejectsMissingPlayers()
    {
        Assert.Throws<ArgumentNullException>(() => new GameSetup(null!, DrawPile));
        Assert.Throws<ArgumentException>(() => new GameSetup([new Player("red"), null!], DrawPile));
    }

    [Fact]
    public void SetupRejectsMissingTiles()
    {
        Assert.Throws<ArgumentNullException>(() => new GameSetup(Players("red", "blue"), null!));
        Assert.Throws<ArgumentException>(() => new GameSetup(Players("red", "blue"), [SampleTiles.RoadEnd, null!]));
    }

    [Fact]
    public void SetupAcceptsAnEmptyDrawPile()
    {
        GameSetup setup = new(Players("red", "blue"), []);

        Assert.Empty(setup.DrawPile);
    }

    [Fact]
    public void CreateDemoGivesFiveMeeplesToEachPlayer()
    {
        GameSetup setup = GameSetup.CreateDemo(["red", "blue"], DrawPile);

        Assert.Equal(new[] { "red", "blue" }, setup.Players.Select(player => player.Id));
        Assert.All(setup.Players, player => Assert.Equal(GameSetup.DemoMeepleSupply, player.MeepleSupply));
        Assert.Equal(5, GameSetup.DemoMeepleSupply);
        Assert.Equal(DrawPile, setup.DrawPile);
        Assert.Same(SampleTiles.StartingTile, setup.StartTile);
        Assert.Equal(new BoardPosition(0, 0), setup.StartPosition);
    }

    [Fact]
    public void DemoRequiresPlayerNames()
    {
        Assert.Throws<ArgumentNullException>(() => GameSetup.CreateDemo(null!, DrawPile));
        Assert.Throws<ArgumentException>(() => GameSetup.CreateDemo(["red", " "], DrawPile));
    }
}
