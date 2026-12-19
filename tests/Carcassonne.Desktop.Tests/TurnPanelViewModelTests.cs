using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class TurnPanelViewModelTests
{
    [Theory]
    [InlineData(1, "Выложить плитку", "Поверни плитку и выбери место")]
    [InlineData(2, "Поставить или пропустить фигурку", "Фигурку можно поставить или пропустить")]
    [InlineData(3, "Начислить очки и передать ход", "Очки начислятся, и ход перейдёт дальше")]
    public void PanelShowsTheCurrentStepAndItsActions(int step, string title, string hint)
    {
        var state = StartDemo("Аня", "Боря");
        if (step >= 2)
            PlaceFirstTile(state);
        if (step == 3)
            state.SkipMeeple();

        var panel = CreatePanel(state, "Аня", "Боря");
        Assert.Equal(step, panel.PhaseNumber);
        Assert.Equal(title, panel.PhaseTitle);
        Assert.Equal(hint, panel.PhaseHint);
        Assert.Equal("Аня", panel.ActivePlayer.Name);
        Assert.False(panel.CanDiscardTile);
        Assert.Equal(step == 2, panel.CanSkipMeeple);
        Assert.Equal(step == 3, panel.CanEndTurn);
        Assert.Equal(new[] { 1, 2, 3 }, panel.Steps.Select(dot => dot.Number));
        Assert.All(panel.Steps, dot =>
        {
            Assert.Equal(dot.Number <= step, dot.IsReached);
            Assert.Equal(dot.Number == step, dot.IsCurrent);
        });
    }

    [Fact]
    public void RowsFollowTheTurnOrder()
    {
        GameState state = StartDemo("Аня", "Боря", "Вера");

        TurnPanelViewModel panel = CreatePanel(state, "Аня", "Боря", "Вера");

        Assert.Equal(new[] { 1, 2, 3 }, panel.Rows.Select(row => row.Number));
        Assert.Equal(new[] { "Аня", "Боря", "Вера" }, panel.Rows.Select(row => row.Name));
        Assert.Equal(new[] { "red", "blue", "green" }, panel.Rows.Select(row => row.Color.Key));
        Assert.All(panel.Rows, row => Assert.Equal(0, row.Score));
        Assert.All(panel.Rows, row => Assert.Equal(GameSetup.DemoMeepleSupply, row.MeeplesLeft));
        Assert.Equal(new[] { true, false, false }, panel.Rows.Select(row => row.IsActive));
    }

    [Fact]
    public void MeepleStepWithoutMeeplesAllowsOnlySkipping()
    {
        var setup = new GameSetup([new Player("Аня", 0), new Player("Боря", 0)], GameSetup.DemoDeck());
        GameState state = new GameState(setup);
        PlaceFirstTile(state);

        TurnPanelViewModel panel = CreatePanel(state, "Аня", "Боря");

        Assert.Empty(state.CaptureSnapshot().FindAvailableMeeplePlacements());
        Assert.True(panel.CanSkipMeeple);
        Assert.Equal(0, panel.Rows[0].MeeplesLeft);
    }

    [Fact]
    public void DemoDeckFillsTheDemoGameSize()
    {
        IReadOnlyList<TileDefinition> deck = GameSetup.DemoDeck();
        GameSnapshot snapshot = new GameSession(GameSetup.CreateDemo(["Аня", "Боря"])).Snapshot();

        Assert.Equal(GameSetup.DemoTileCount - 1, deck.Count);
        Assert.Equal(deck.Count, snapshot.DrawPile.Count);
        Assert.Equal(GameSetup.DemoTileCount, snapshot.PlacedTileCount + snapshot.DrawPile.Count);
        Assert.All(snapshot.Players, player => Assert.Equal(GameSetup.DemoMeepleSupply, player.MeepleSupply));
    }

    [Fact]
    public void TileWithNowhereToGoCanBeDiscarded()
    {
        GameState state = new GameState(new GameSetup(
            [new Player("Аня"), new Player("Боря")],
            [SampleTiles.Crossroads, SampleTiles.StraightRoad],
            SampleTiles.Monastery));

        TurnPanelViewModel panel = CreatePanel(state, "Аня", "Боря");

        Assert.True(panel.CanDiscardTile);
        Assert.Equal("Плитку некуда положить — сбрось её", panel.PhaseHint);
    }

    private static GameState StartDemo(params string[] names) =>
        new GameState(GameSetup.CreateDemo(names, GameSetup.DemoDeck()));

    private static void PlaceFirstTile(GameState state)
    {
        TilePlacement placement = state.CaptureSnapshot().FindLegalPlacements()[0];
        state.PlaceTile(placement);
    }

    private static TurnPanelViewModel CreatePanel(GameState state, params string[] names) =>
        new(Roster(names), state.CaptureSnapshot());

    private static GameRosterEntry[] Roster(params string[] names) =>
        [.. names.Select((name, index) => new GameRosterEntry(index + 1, name, PlayerPalette.All[index]))];
}
