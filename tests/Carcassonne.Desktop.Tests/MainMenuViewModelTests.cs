using System.ComponentModel;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class MainMenuViewModelTests
{
    [Fact]
    public void MenuOffersThreeEnabledCommands()
    {
        var menu = CreateMenu(out _);

        Assert.True(menu.StartNewGame.CanExecute(null));
        Assert.True(menu.ShowRules.CanExecute(null));
        Assert.True(menu.Exit.CanExecute(null));
    }

    [Fact]
    public void MenuKeepsTheGameTitle() => Assert.Equal("Каркассон", CreateMenu(out _).Title);

    [Fact]
    public void ShellOpensTheMenuFirst() =>
        Assert.IsType<MainMenuViewModel>(new MainWindowViewModel(() => { }).CurrentScreen);

    [Fact]
    public void StartNewGameOpensPlayerSetup()
    {
        var menu = CreateMenu(out RecordingNavigator navigator);

        menu.StartNewGame.Execute(null);

        Assert.Equal(new[] { "ShowPlayerSetup" }, navigator.Calls);
    }

    [Fact]
    public void ShowRulesOpensTheRulesScreen()
    {
        var menu = CreateMenu(out RecordingNavigator navigator);

        menu.ShowRules.Execute(null);

        Assert.Equal(new[] { "ShowRules" }, navigator.Calls);
    }

    [Fact]
    public void ExitRunsTheExitActionOnce()
    {
        int exits = 0;
        var menu = new MainMenuViewModel(new RecordingNavigator(), () => exits++);

        menu.Exit.Execute(null);

        Assert.Equal(1, exits);
    }

    [Fact]
    public void PlayerSetupBackReturnsToTheMenu()
    {
        var navigator = new RecordingNavigator();
        var setup = new PlayerSetupViewModel(navigator);

        setup.Back.Execute(null);

        Assert.Equal(new[] { "ShowMainMenu" }, navigator.Calls);
        Assert.Equal("Настройка партии", setup.Title);
    }

    [Fact]
    public void RulesBackReturnsToTheMenu()
    {
        var navigator = new RecordingNavigator();
        var rules = new RulesViewModel(navigator);

        rules.Back.Execute(null);

        Assert.Equal(new[] { "ShowMainMenu" }, navigator.Calls);
        Assert.Equal("Правила игры", rules.Title);
    }

    [Fact]
    public void RulesCoverTheTurnAndEveryScoringCase()
    {
        var rules = new RulesViewModel(new RecordingNavigator());

        Assert.Equal(
            new[]
            {
                "Состав игры",
                "Подготовка к игре",
                "Ход игрока",
                "Как выложить квадрат",
                "Как выставить подданного",
                "Несколько подданных на одном объекте",
                "Подданный в завершённом объекте",
                "Завершение дороги",
                "Завершение города",
                "Завершение монастыря",
                "Поля и крестьяне",
                "Конец игры",
                "Победа"
            },
            rules.Sections.Select(section => section.Heading));
        Assert.All(rules.Sections, section => Assert.False(string.IsNullOrWhiteSpace(section.Text)));
    }

    [Fact]
    public void ShellNavigationSwitchesScreensAndNotifies()
    {
        var shell = new MainWindowViewModel(() => { });
        var changed = new List<string?>();
        ((INotifyPropertyChanged)shell).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        shell.ShowPlayerSetup();

        Assert.IsType<PlayerSetupViewModel>(shell.CurrentScreen);
        Assert.Equal(new[] { "CurrentScreen" }, changed);
    }

    [Fact]
    public void ShellRulesNavigationUpdatesTheCurrentScreen()
    {
        var shell = new MainWindowViewModel(() => { });

        shell.ShowRules();

        Assert.IsType<RulesViewModel>(shell.CurrentScreen);
    }

    [Fact]
    public void ShellBackNavigationReturnsToTheMenu()
    {
        var shell = new MainWindowViewModel(() => { });
        shell.ShowPlayerSetup();

        shell.ShowMainMenu();

        Assert.IsType<MainMenuViewModel>(shell.CurrentScreen);
    }

    private static MainMenuViewModel CreateMenu(out RecordingNavigator navigator)
    {
        navigator = new RecordingNavigator();
        return new MainMenuViewModel(navigator, () => { });
    }
}
