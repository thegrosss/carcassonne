using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class SaveAndContinueTests
{
    [Fact]
    public async Task GameResumesDuringMeepleSelectionAndCanBeSavedAgain()
    {
        var folder = Directory.CreateTempSubdirectory("carcassonne-test-");
        try
        {
            var file = new GameSaveFile(Path.Combine(folder.FullName, "save.json"));
            var players = new[]
            {
                new GameRosterEntry(1, "Аня", PlayerPalette.ByKey("green")),
                new GameRosterEntry(2, "Боря", PlayerPalette.ByKey("yellow"))
            };
            var session = new GameSession(GameSetup.CreateDemo(
                ["Аня", "Боря"], [SampleTiles.CityEndWithPennant, SampleTiles.Monastery, SampleTiles.RoadEnd]));
            Assert.True(session.PlaceTile(new TilePlacement(new BoardPosition(0, -1), 180)).IsSuccess);
            Assert.True(session.PlaceMeeple(new(new(0, -1), "city")).IsSuccess);
            Assert.True(session.PassTurn().IsSuccess);

            var screen = new GameScreenViewModel(players, session, () => { }, file);
            screen.Field.Select(new BoardPosition(0, 1));
            screen.Field.PlaceTile.Execute(null);
            var monastery = screen.Field.AvailableSegments.Single(segment => segment.FeatureId == "monastery");
            screen.Field.Select(monastery);
            await ExecuteAndWaitAsync(screen.Save, screen, () => screen.SaveStatus == "Партия сохранена");

            var restarted = new MainWindowViewModel(() => { }, file);
            var menu = Assert.IsType<MainMenuViewModel>(restarted.CurrentScreen);
            await ExecuteAndWaitAsync(menu.ContinueGame, restarted, () => restarted.CurrentScreen != menu);
            var resumed = Assert.IsType<GameScreenViewModel>(restarted.CurrentScreen);

            Assert.Equal(2, resumed.Panel.PhaseNumber);
            Assert.Equal("Боря", resumed.Panel.ActivePlayer.Name);
            Assert.Equal("yellow", resumed.Panel.ActivePlayer.Color.Key);
            Assert.Equal(6, resumed.Panel.Rows[0].Score);
            Assert.Equal(1, resumed.Panel.DeckCount);
            Assert.Equal(TileTerrain.City, resumed.Field.Tiles[new(0, -1)].GetSide(TileSide.South));
            Assert.Equal(monastery, resumed.Field.SelectedSegment);
            Assert.True(resumed.PlaceMeeple.CanExecute(null));

            resumed.PlaceMeeple.Execute(null);
            await ExecuteAndWaitAsync(resumed.Save, resumed, () => resumed.SaveStatus == "Партия сохранена");
            var savedAgain = (await file.LoadAsync()).Session.Snapshot();
            Assert.Equal(TurnPhase.PassTurn, savedAgain.Phase);
            Assert.Equal(monastery, Assert.Single(savedAgain.Meeples).Segment);
            Assert.Equal(SampleTiles.RoadEnd.Id, Assert.Single(savedAgain.DrawPile).Id);
            Assert.Equal(6, savedAgain.Scores["Аня"]);

            resumed.EndTurn.Execute(null);
            resumed.Field.Rotate();
            int angle = resumed.Field.Rotation;
            await ExecuteAndWaitAsync(resumed.Save, resumed, () => resumed.SaveStatus == "Партия сохранена");
            var nextTurn = await file.LoadAsync();
            Assert.Equal(TurnPhase.PlaceTile, nextTurn.Session.Snapshot().Phase);
            Assert.Equal("Аня", nextTurn.Session.State.CurrentPlayer.Id);
            Assert.Equal(angle, nextTurn.Selection.Rotation);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ACorruptSaveLeavesTheUserInTheMenu()
    {
        var folder = Directory.CreateTempSubdirectory("carcassonne-test-");
        try
        {
            string path = Path.Combine(folder.FullName, "save.json");
            await File.WriteAllTextAsync(path, "{");
            var shell = new MainWindowViewModel(() => { }, new GameSaveFile(path));
            var menu = Assert.IsType<MainMenuViewModel>(shell.CurrentScreen);

            await ExecuteAndWaitAsync(menu.ContinueGame, menu, () => menu.LoadError is not null);

            Assert.Same(menu, shell.CurrentScreen);
            Assert.Contains("Не удалось загрузить сохранение", menu.LoadError);
            Assert.True(menu.StartNewGame.CanExecute(null));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static async Task ExecuteAndWaitAsync(ICommand command, INotifyPropertyChanged source, Func<bool> finished)
    {
        Assert.True(command.CanExecute(null));
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Check(object? sender, PropertyChangedEventArgs args)
        {
            if (finished())
                completed.TrySetResult();
        }

        source.PropertyChanged += Check;
        try
        {
            command.Execute(null);
            await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            source.PropertyChanged -= Check;
        }
    }
}
