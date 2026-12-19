using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
using Carcassonne.Desktop.Views;
using static Carcassonne.Desktop.Tests.TestScreen;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class ScreenNavigationTests
{
    [Fact]
    public Task MainWindowStartsInTheMainMenu() => RunOnStaThread(() =>
    {
        var window = new MainWindow();
        var shell = Assert.IsType<MainWindowViewModel>(window.DataContext);

        Assert.IsType<MainMenuViewModel>(shell.CurrentScreen);
        Assert.IsType<ContentControl>(window.Content);
        window.Close();
    });

    [Theory]
    [InlineData(typeof(MainMenuViewModel), typeof(MainMenuView))]
    [InlineData(typeof(PlayerSetupViewModel), typeof(PlayerSetupView))]
    [InlineData(typeof(RulesViewModel), typeof(RulesView))]
    [InlineData(typeof(GameScreenViewModel), typeof(GameScreenView))]
    public Task WindowResourcesMapEveryScreenToItsView(Type screen, Type view) => RunOnStaThread(() =>
    {
        var window = new MainWindow();

        var template = Assert.IsType<DataTemplate>(window.TryFindResource(new DataTemplateKey(screen)));

        Assert.IsType(view, template.LoadContent());
        window.Close();
    });

    [Fact]
    public Task ShellRendersTheScreenChosenByNavigation() => RunOnStaThread(() =>
    {
        var window = new MainWindow();
        var shell = Assert.IsType<MainWindowViewModel>(window.DataContext);
        var host = Assert.IsType<ContentControl>(window.Content);
        Arrange(host);
        Assert.Single(FindVisualChildren<MainMenuView>(host));

        shell.ShowRules();
        Arrange(host);

        Assert.Empty(FindVisualChildren<MainMenuView>(host));
        Assert.Single(FindVisualChildren<RulesView>(host));
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task BackButtonReturnsToMenuAfterSaving(bool validPath) => RunOnStaThread(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        var folder = Directory.CreateTempSubdirectory("carcassonne-test-");
        string path = validPath ? Path.Combine(folder.FullName, "save.json") : folder.FullName;
        var window = new MainWindow();
        try
        {
            var shell = new MainWindowViewModel(() => { }, new GameSaveFile(path));
            window.DataContext = shell;
            var host = Assert.IsType<ContentControl>(window.Content);
            shell.ShowGame(Roster);
            var screen = Assert.IsType<GameScreenViewModel>(shell.CurrentScreen);
            Arrange(host);
            var view = Assert.Single(FindVisualChildren<GameScreenView>(host));
            var turnArea = (Grid)view.FindName("TurnArea");
            Button back = FindVisualChildren<Button>(turnArea).Single(button => Equals(button.Content, "Назад в меню"));

            for (int i = 0; i < 6; i++)
            {
                WaitForPlacements(screen);
                if (screen.Panel.CanDiscardTile)
                    screen.DiscardTile.Execute(null);
                else
                {
                    screen.Field.Select(screen.Field.Cells[0]);
                    screen.Field.PlaceTile.Execute(null);
                    screen.SkipMeeple.Execute(null);
                    screen.EndTurn.Execute(null);
                }
                Arrange(host);
            }

            WaitForPlacements(screen);
            Assert.True(back.IsEnabled);
            var saved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            bool backWasDisabled = false;
            back.Command.CanExecuteChanged += (_, _) =>
            {
                if (!back.Command.CanExecute(null))
                    backWasDisabled = true;
                else if (backWasDisabled)
                    saved.TrySetResult();
            };
            screen.Save.Execute(null);
            WaitForTask(saved.Task);

            Assert.True(backWasDisabled);
            Assert.Equal(validPath ? "Партия сохранена" : "Не удалось сохранить партию", screen.SaveStatus);
            Assert.True(back.IsEnabled);
            Assert.True(back.Command.CanExecute(null));
            back.Command.Execute(null);
            Arrange(host);
            Assert.IsType<MainMenuViewModel>(shell.CurrentScreen);
            Assert.Single(FindVisualChildren<MainMenuView>(host));
        }
        finally
        {
            window.Close();
            folder.Delete(recursive: true);
        }
    });

    [Fact]
    public Task MenuViewBindsTheMenuCommandsAndDisablesContinueWithoutASave() => RunOnStaThread(() =>
    {
        var navigator = new RecordingNavigator();
        int exits = 0;
        var view = new MainMenuView { DataContext = new MainMenuViewModel(navigator, () => exits++) };
        Arrange(view);

        Button[] buttons = FindVisualChildren<Button>(view).ToArray();
        Assert.Equal(
            new[] { "Новая игра", "Продолжить игру", "Правила игры", "Выход" },
            buttons.Select(AutomationProperties.GetName));

        Assert.False(buttons[1].IsEnabled);
        foreach (Button button in buttons.Where(button => button.IsEnabled))
        {
            button.Command.Execute(null);
        }

        Assert.Equal(new[] { "ShowPlayerSetup", "ShowRules" }, navigator.Calls);
        Assert.Equal(1, exits);
    });

    [Fact]
    public Task BackButtonsOnBothScreensReturnToTheMenu() => RunOnStaThread(() =>
    {
        var navigator = new RecordingNavigator();
        var setup = new PlayerSetupView { DataContext = new PlayerSetupViewModel(navigator) };
        var rules = new RulesView { DataContext = new RulesViewModel(navigator) };

        Arrange(setup);
        Arrange(rules);
        Button setupBack = FindVisualChildren<Button>(setup).Single(button => Equals(button.Content, "Назад в меню"));
        Button rulesBack = FindVisualChildren<Button>(rules).Single(button => Equals(button.Content, "Назад в меню"));

        setupBack.Command.Execute(null);
        rulesBack.Command.Execute(null);

        Assert.Equal(new[] { "ShowMainMenu", "ShowMainMenu" }, navigator.Calls);
    });

    [Fact]
    public Task RulesViewRendersEverySection() => RunOnStaThread(() =>
    {
        var rules = new RulesViewModel(new RecordingNavigator());
        var view = new RulesView { DataContext = rules };
        Arrange(view);

        ItemsControl list = Assert.Single(FindVisualChildren<ItemsControl>(view));

        Assert.Equal(rules.Sections.Count, list.Items.Count);
        Assert.True(rules.Sections.Count >= 10);
    });

    [Fact]
    public Task SetupViewShowsARowPerPlayer() => RunOnStaThread(() =>
    {
        var setup = new PlayerSetupViewModel(new RecordingNavigator());
        setup.AddPlayer.Execute(null);
        var view = new PlayerSetupView { DataContext = setup };
        Arrange(view);

        ItemsControl rows = FindVisualChildren<ItemsControl>(view)
            .Single(control => ReferenceEquals(control.ItemsSource, setup.Players));

        Assert.Equal(3, rows.Items.Count);
        Assert.Equal(
            new[] { "Добавить игрока", "Начать игру", "Назад в меню" },
            FindVisualChildren<Button>(view)
                .Select(button => button.Content)
                .OfType<string>()
                .Where(content => content != "✕"));
    });

    [Fact]
    public Task SetupViewDisablesStartWhileANameIsMissing() => RunOnStaThread(() =>
    {
        var setup = new PlayerSetupViewModel(new RecordingNavigator());
        setup.Players[0].Name = string.Empty;
        var view = new PlayerSetupView { DataContext = setup };
        Arrange(view);

        Button start = FindVisualChildren<Button>(view).Single(button => Equals(button.Content, "Начать игру"));

        Assert.False(start.IsEnabled);
    });

    [Fact]
    public Task GameScreenViewShowsTheTurnPanel() => RunOnStaThread(() =>
    {
        var screen = CreateScreen(out _);
        var view = ShowScreen(screen);

        var turnArea = (Grid)view.FindName("TurnArea");
        Assert.Equal(Visibility.Visible, turnArea.Visibility);
        Assert.Equal(Visibility.Collapsed, ((Border)view.FindName("ResultsArea")).Visibility);
        ItemsControl rows = FindVisualChildren<ItemsControl>(turnArea)
            .Single(control => ReferenceEquals(control.ItemsSource, screen.Panel.Rows));
        ItemsControl steps = FindVisualChildren<ItemsControl>(view)
            .Single(control => ReferenceEquals(control.ItemsSource, screen.Panel.Steps));
        var buttons = FindVisualChildren<Button>(turnArea)
            .ToDictionary(button => button.Content as string ?? string.Empty);
        var texts = FindVisualChildren<TextBlock>(view).ToArray();
        var tileHost = (ContentControl)view.FindName("TileHost")!;

        Assert.Equal(2, rows.Items.Count);
        Assert.Equal(3, steps.Items.Count);
        string[] expectedButtons =
        [
            "Поставить плитку", "Повернуть плитку", "Поставить фигурку", "Пропустить фигурку",
            "Закончить ход", "Сохранить игру", "Назад в меню"
        ];
        Assert.Equal(expectedButtons.Order().ToArray(), buttons.Keys.Order().ToArray());
        Assert.False(buttons["Поставить плитку"].IsEnabled);
        // Прямую дорогу можно повернуть к вертикали, хотя на одном стартовом тайле ей там некуда встать.
        Assert.True(buttons["Повернуть плитку"].IsEnabled);
        Assert.False(buttons["Поставить фигурку"].IsEnabled);
        Assert.False(buttons["Пропустить фигурку"].IsEnabled);
        Assert.False(buttons["Закончить ход"].IsEnabled);
        Assert.Contains(texts, text => text.Text == screen.Panel.PhaseTitle);
        Assert.Contains(texts, text => text.Text == screen.Panel.PhaseHint);
        Assert.Contains(texts, text => text.Text == screen.Panel.ActivePlayer.Name);
        Assert.NotNull(tileHost.Content);
        Assert.Single(FindVisualChildren<BoardView>(view));

        screen.Field.Select(screen.Field.Cells[0]);
        Arrange(view);

        Assert.True(buttons["Поставить плитку"].IsEnabled);
        Assert.Contains(texts, text => text.Text == screen.Field.PlacementText);

        // Фигурку выбирают кликом по участку на плите, и только после постановки плитки.
        screen.Field.PlaceTile.Execute(null);
        Arrange(view);

        Assert.False(buttons["Поставить фигурку"].IsEnabled);
        Assert.True(buttons["Пропустить фигурку"].IsEnabled);
        Assert.False(buttons["Закончить ход"].IsEnabled);
        Assert.Contains(texts, text => text.Text == screen.Field.PlacementText);

        screen.Field.Select(screen.Field.AvailableSegments[0]);
        Arrange(view);

        Assert.True(buttons["Поставить фигурку"].IsEnabled);
    });

    [Fact]
    public Task LastTurnShowsTheWinnerAndFinalStandings() => RunOnStaThread(() =>
    {
        var session = new GameSession(GameSetup.CreateDemo(
            ["Аня", "Боря"], [SampleTiles.Monastery, SampleTiles.Monastery]));
        var navigator = new RecordingNavigator();
        var screen = new GameScreenViewModel(Roster, session, navigator.ShowMainMenu, searchInBackground: false);
        var view = ShowScreen(screen);

        screen.Field.Select(new BoardPosition(0, 1));
        screen.Field.PlaceTile.Execute(null);
        screen.SkipMeeple.Execute(null);
        screen.EndTurn.Execute(null);
        screen.Field.Select(new BoardPosition(1, 1));
        screen.Field.PlaceTile.Execute(null);
        screen.Field.Select(screen.Field.AvailableSegments.Single(segment => segment.FeatureId == "monastery"));
        screen.PlaceMeeple.Execute(null);
        screen.EndTurn.Execute(null);
        Arrange(view);

        var results = (Border)view.FindName("ResultsArea");
        Assert.Equal(Visibility.Visible, results.Visibility);
        Assert.Equal(Visibility.Collapsed, ((Grid)view.FindName("TurnArea")).Visibility);
        Assert.Contains(FindVisualChildren<TextBlock>(results), text => text.Text == "Победитель: Боря");
        var table = Assert.Single(FindVisualChildren<ItemsControl>(results));
        var rows = table.Items.Cast<PlayerScoreRow>().ToArray();
        Assert.Equal(new[] { "Боря", "Аня" }, rows.Select(row => row.Name));
        Assert.Equal(new[] { 3, 0 }, rows.Select(row => row.Score));
        Assert.Single(FindVisualChildren<Button>(results)).Command.Execute(null);
        Assert.Equal(new[] { "ShowMainMenu" }, navigator.Calls);
    });

    [Fact]
    public Task ClickingAMarkerSelectsAndHighlightsItsSegment() => RunOnStaThread(() =>
    {
        GameScreenViewModel screen = ScreenWithAPlacedTile();
        var view = ShowScreen(screen);
        BoardView board = Assert.Single(FindVisualChildren<BoardView>(view));

        FeatureSegmentRef chosen = screen.Field.AvailableSegments[0];
        Assert.Equal(1, Marker(board, chosen).BorderThickness.Left);

        board.SelectCellAt(Marker(board, chosen).TranslatePoint(new Point(12, 12), board));
        Arrange(view);

        Assert.Equal(chosen, screen.Field.SelectedSegment);
        Assert.StartsWith("Фигурка: ", screen.Field.PlacementText);
        Assert.Contains(FindVisualChildren<TextBlock>(view), text => text.Text == screen.Field.PlacementText);
        Border highlighted = Marker(board, chosen);
        Assert.True(highlighted.BorderThickness.Left > 1);
        Assert.NotEqual(Brushes.FloralWhite, highlighted.Background);
        foreach (FeatureSegmentRef other in screen.Field.AvailableSegments.Skip(1))
            Assert.Equal(1, Marker(board, other).BorderThickness.Left);
    });

    [Theory]
    [InlineData("Поставить фигурку")]
    [InlineData("Пропустить фигурку")]
    public Task TurnCommandButtonsGoOutWithTheEndOfThePhase(string action) => RunOnStaThread(() =>
    {
        GameScreenViewModel screen = ScreenWithAPlacedTile();
        var view = ShowScreen(screen);
        BoardView board = Assert.Single(FindVisualChildren<BoardView>(view));
        Border marker = Marker(board, screen.Field.AvailableSegments[0]);
        board.SelectCellAt(marker.TranslatePoint(new Point(12, 12), board));
        Arrange(view);

        Press(view, action);
        Arrange(view);

        Assert.False(FindButton(view, action).IsEnabled);
        Assert.True(FindButton(view, "Закончить ход").IsEnabled);

        Press(view, "Закончить ход");
        Arrange(view);

        // Второй игрок начинает ход с начала.
        Assert.False(FindButton(view, "Поставить фигурку").IsEnabled);
        Assert.False(FindButton(view, "Пропустить фигурку").IsEnabled);
        Assert.False(FindButton(view, "Закончить ход").IsEnabled);
    });

    [Fact]
    public Task PlateButtonsThatCannotBePressedLookDimmed() => RunOnStaThread(() =>
    {
        var view = ShowScreen(CreateScreen(out _));

        Button live = FindButton(view, "Повернуть плитку");
        Button blocked = FindButton(view, "Закончить ход");

        Assert.True(live.IsEnabled);
        Assert.False(blocked.IsEnabled);
        Assert.Null(Veil(live).Background);
        Assert.True(((SolidColorBrush)Veil(blocked).Background!).Color.A > 0xC0);
    });

    [Fact]
    public Task ThePlateOfAnUnplaceableTileDiscardsIt() => RunOnStaThread(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        GameScreenViewModel screen = StuckScreen();
        var view = ShowScreen(screen);
        if (screen.Field.IsSearchingPlacements)
            Assert.False(FindButton(view, "Поставить плитку").IsEnabled);
        WaitForPlacements(screen);
        Arrange(view);

        // В тупике живая только плашка сброса.
        Assert.DoesNotContain(FindVisualChildren<Button>(view), button => Equals(button.Content, "Поставить плитку"));
        Button discard = FindButton(view, "Сбросить плитку");
        Assert.True(discard.IsEnabled);
        Assert.False(FindButton(view, "Повернуть плитку").IsEnabled);
        Assert.False(FindButton(view, "Закончить ход").IsEnabled);
        Assert.Contains(FindVisualChildren<TextBlock>(view), text => text.Text == "Плитку некуда положить — сбрось её");
        Assert.Equal(2, screen.Panel.DeckCount);

        discard.Command.Execute(discard.CommandParameter);
        WaitForPlacements(screen);
        Arrange(view);

        // Перекрёсток убран, в руке пригодная плитка.
        Assert.False(screen.Panel.CanDiscardTile);
        Assert.Same(SampleTiles.StraightRoad, screen.Field.Tile);
        Assert.Equal(1, screen.Panel.DeckCount);
        Assert.False(FindButton(view, "Поставить плитку").IsEnabled);
        Assert.DoesNotContain(FindVisualChildren<Button>(view), button => Equals(button.Content, "Сбросить плитку"));
    });

    private static Border Veil(Button button) =>
        Assert.IsType<Border>(button.Template.FindName("Veil", button));

    private static Border Marker(BoardView board, FeatureSegmentRef segment) =>
        Assert.Single(FindVisualChildren<Border>(board), border => Equals(border.Tag, segment));

    private static Button FindButton(GameScreenView view, string caption) =>
        FindVisualChildren<Button>(view).Single(button => Equals(button.Content, caption));

    private static void Press(GameScreenView view, string caption)
    {
        Button button = FindButton(view, caption);
        Assert.True(button.IsEnabled, $"кнопка «{caption}» должна быть доступна");
        button.Command.Execute(button.CommandParameter);
    }

    private static GameScreenView ShowScreen(GameScreenViewModel screen)
    {
        var view = new GameScreenView { DataContext = screen };
        Arrange(view);
        return view;
    }

    private static GameScreenViewModel ScreenWithAPlacedTile()
    {
        var screen = CreateScreen(out _);
        screen.Field.Select(screen.Field.Cells[0]);
        screen.Field.PlaceTile.Execute(null);
        return screen;
    }

    // Стартовая плитка — монастырь: вытянутому перекрёстку некуда лечь.
    private static GameScreenViewModel StuckScreen()
    {
        GameState state = GameState.Start(new GameSetup(
            [new Player("Аня"), new Player("Боря")],
            [SampleTiles.Crossroads, SampleTiles.StraightRoad],
            SampleTiles.Monastery));

        return new GameScreenViewModel(Roster, new GameSession(state), () => { });
    }

    private static void WaitForPlacements(GameScreenViewModel screen) => WaitForTask(screen.PlacementSearch);

    private static void WaitForTask(Task task)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        Task completion = task.WaitAsync(TimeSpan.FromSeconds(5));
        _ = completion.ContinueWith(_ => dispatcher.InvokeAsync(() => frame.Continue = false), TaskScheduler.Default);
        Dispatcher.PushFrame(frame);
        completion.GetAwaiter().GetResult();
    }

    private static void Arrange(FrameworkElement element)
    {
        element.Measure(new Size(960, 640));
        element.Arrange(new Rect(0, 0, 960, 640));
        element.UpdateLayout();
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                yield return match;
            }

            foreach (T descendant in FindVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
