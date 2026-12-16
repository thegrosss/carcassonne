using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class GameScreenViewModelTests
{
    [Fact]
    public void GameScreenBuildsTheTurnPanel()
    {
        GameRosterEntry[] players = [Entry(1, "Аня", "red"), Entry(2, "Боря", "blue")];

        var screen = new GameScreenViewModel(players, DemoPosition.CreateSession(["Аня", "Боря"]), () => { });

        Assert.Equal("Партия", screen.Title);
        Assert.Equal(new[] { "Аня", "Боря" }, screen.Panel.Rows.Select(row => row.Name));
        Assert.Equal("Аня", screen.Panel.ActivePlayer.Name);
        Assert.Equal(1, screen.Panel.PhaseNumber);
    }

    [Fact]
    public void ShellOpensTheGameScreenWithTheGivenRoster()
    {
        var shell = new MainWindowViewModel(() => { });
        GameRosterEntry[] roster = [Entry(1, "Аня", "red"), Entry(2, "Боря", "blue")];

        shell.ShowGame(roster);

        var screen = Assert.IsType<GameScreenViewModel>(shell.CurrentScreen);
        Assert.Equal(new[] { "Аня", "Боря" }, screen.Panel.Rows.Select(row => row.Name));
        Assert.Equal(new[] { "red", "blue" }, screen.Panel.Rows.Select(row => row.Color.Key));
        Assert.All(screen.Panel.Rows, row => Assert.Equal(GameSetup.DemoMeepleSupply, row.MeeplesLeft));
    }

    [Fact]
    public void GameScreenBackReturnsToTheMenu()
    {
        var shell = new MainWindowViewModel(() => { });
        shell.ShowGame([Entry(1, "Аня", "red"), Entry(2, "Боря", "blue")]);
        var screen = Assert.IsType<GameScreenViewModel>(shell.CurrentScreen);

        screen.Back.Execute(null);

        Assert.IsType<MainMenuViewModel>(shell.CurrentScreen);
    }

    [Fact]
    public void SetupStartOpensTheGameScreen()
    {
        var shell = new MainWindowViewModel(() => { });
        shell.ShowPlayerSetup();
        var setup = Assert.IsType<PlayerSetupViewModel>(shell.CurrentScreen);

        setup.StartGame.Execute(null);

        var screen = Assert.IsType<GameScreenViewModel>(shell.CurrentScreen);
        Assert.Equal(new[] { "Игрок 1", "Игрок 2" }, screen.Panel.Rows.Select(row => row.Name));
        Assert.Equal(new[] { "red", "blue" }, screen.Panel.Rows.Select(row => row.Color.Key));
        Assert.NotNull(screen.Field.Tile);
    }

    [Fact]
    public void CommandsFollowThePhaseOfTheTurn()
    {
        var screen = CreateScreen(out _);

        Assert.False(screen.PlaceMeeple.CanExecute(null));
        Assert.False(screen.SkipMeeple.CanExecute(null));
        Assert.False(screen.EndTurn.CanExecute(null));

        PlaceAt(screen, screen.Field.Cells[0]);

        Assert.False(screen.PlaceMeeple.CanExecute(null));
        Assert.True(screen.SkipMeeple.CanExecute(null));
        Assert.False(screen.EndTurn.CanExecute(null));

        screen.Field.Select(screen.Field.AvailableSegments[0]);

        Assert.True(screen.PlaceMeeple.CanExecute(null));

        screen.PlaceMeeple.Execute(null);

        Assert.False(screen.PlaceMeeple.CanExecute(null));
        Assert.False(screen.SkipMeeple.CanExecute(null));
        Assert.True(screen.EndTurn.CanExecute(null));
    }

    [Fact]
    public void PlacingAMeeplePutsItOnTheChosenSegment()
    {
        var screen = CreateScreen(out GameSession session);
        PlaceAt(screen, screen.Field.Cells[0]);
        FeatureSegmentRef road = screen.Field.AvailableSegments.Single(segment => segment.FeatureId == "road");

        screen.Field.Select(road);
        screen.PlaceMeeple.Execute(null);

        GameSnapshot after = session.Snapshot();
        MeeplePlacement meeple = Assert.Single(after.Meeples);
        Assert.Equal(road, meeple.Segment);
        Assert.Equal("Аня", meeple.PlayerId);
        Assert.Equal(TurnPhase.PassTurn, after.Phase);
        Assert.Equal(3, screen.Panel.PhaseNumber);
        Assert.Equal(GameSetup.DemoMeepleSupply - 1, screen.Panel.Rows[0].MeeplesLeft);
        Assert.Null(screen.Message);
    }

    [Fact]
    public void SkippingTheMeepleGoesToTheLastStepAndEndingTheTurnPassesIt()
    {
        var screen = CreateScreen(out GameSession session);
        int deckBefore = screen.Panel.DeckCount;
        PlaceAt(screen, screen.Field.Cells[0]);

        screen.SkipMeeple.Execute(null);

        Assert.Equal(TurnPhase.PassTurn, session.Snapshot().Phase);
        Assert.Equal(3, screen.Panel.PhaseNumber);
        Assert.True(screen.EndTurn.CanExecute(null));

        screen.EndTurn.Execute(null);

        GameSnapshot after = session.Snapshot();
        Assert.Equal(TurnPhase.PlaceTile, after.Phase);
        Assert.Equal(1, after.CurrentPlayerIndex);
        Assert.Equal("Боря", screen.Panel.ActivePlayer.Name);
        Assert.Equal(1, screen.Panel.PhaseNumber);
        Assert.Equal(deckBefore - 1, screen.Panel.DeckCount);
        Assert.NotNull(screen.Field.Tile);
    }

    [Fact]
    public void TheScoreUpdatesAfterTheTurnClosesARoad()
    {
        var screen = CreateScreen(out _, SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        PlaceAt(screen, new BoardPosition(1, 0));
        screen.Field.Select(screen.Field.AvailableSegments.Single(segment => segment.FeatureId == "road"));
        screen.PlaceMeeple.Execute(null);
        screen.EndTurn.Execute(null);

        PlaceAt(screen, new BoardPosition(-1, 0));
        screen.SkipMeeple.Execute(null);
        screen.EndTurn.Execute(null);

        Assert.Equal(3, screen.Panel.Rows[0].Score);
        Assert.Equal(GameSetup.DemoMeepleSupply, screen.Panel.Rows[0].MeeplesLeft);
    }

    [Fact]
    public void ARefusalFromTheEngineIsShownInTheMessage()
    {
        var screen = CreateScreen(out GameSession session);
        BoardPosition cell = screen.Field.Cells[0];

        // Партия ушла вперёд без ведома экрана, поэтому движок откажет и объяснит причину.
        session.PlaceTile(new TilePlacement(cell, screen.Field.Rotation));
        screen.Field.Select(cell);
        screen.Field.PlaceTile.Execute(null);

        Assert.True(screen.HasMessage);
        Assert.Contains("Сейчас нельзя выкладывать плитку", screen.Message);
    }

    [Fact]
    public void FarmerOnTheLastTileCanWinTheGame()
    {
        var screen = CreateScreen(out _, SampleTiles.CityEndWithPennant);
        PlaceAt(screen, new BoardPosition(0, -1));
        screen.Field.Select(screen.Field.AvailableSegments.Single(segment => segment.FeatureId == "field"));
        screen.PlaceMeeple.Execute(null);
        screen.EndTurn.Execute(null);

        Assert.True(screen.Panel.IsFinished);
        Assert.Equal("Победитель: Аня", screen.Panel.ResultText);
        Assert.Equal(new[] { 3, 0 }, screen.Panel.Rows.Select(row => row.Score));
    }

    [Fact]
    public void TheGameStopsWhenTheDeckIsEmpty()
    {
        var screen = CreateScreen(out _, SampleTiles.RoadEnd);

        PlaceAt(screen, new BoardPosition(1, 0));
        screen.SkipMeeple.Execute(null);
        screen.EndTurn.Execute(null);

        Assert.Equal("Плитки закончились", screen.Field.PlacementText);
        Assert.True(screen.Panel.IsFinished);
        Assert.Equal("Ничья: Аня, Боря", screen.Panel.ResultText);
        Assert.Empty(screen.Field.Cells);
        Assert.False(screen.Field.PlaceTile.CanExecute(null));
        Assert.False(screen.EndTurn.CanExecute(null));
    }

    private static GameScreenViewModel CreateScreen(out GameSession session, params TileDefinition[] drawPile)
    {
        string[] names = ["Аня", "Боря"];
        session = drawPile.Length == 0
            ? DemoPosition.CreateSession(names)
            : new GameSession(GameState.Start(GameSetup.CreateDemo(names, drawPile)));

        GameRosterEntry[] roster =
        [
            .. names.Select((name, index) => new GameRosterEntry(index + 1, name, PlayerPalette.All[index]))
        ];

        return new GameScreenViewModel(roster, session, () => { }, searchInBackground: false);
    }

    // Клетку получаем поворотом: движок разрешает плитку не в любом угле.
    private static void PlaceAt(GameScreenViewModel screen, BoardPosition cell)
    {
        for (int turn = 0; turn < 4 && !screen.Field.Cells.Contains(cell); turn++)
            screen.Field.Rotate();

        Assert.Contains(cell, screen.Field.Cells);
        screen.Field.Select(cell);
        screen.Field.PlaceTile.Execute(null);
    }

    private static GameRosterEntry Entry(int number, string name, string colorKey) =>
        new(number, name, PlayerPalette.ByKey(colorKey));
}
