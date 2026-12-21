using System.IO;
using Carcassonne.Application.Game;
using Carcassonne.Core.Game;
using Carcassonne.Desktop.Navigation;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

public class MainWindowViewModel : ReactiveObject, INavigator
{
    private readonly Action _exit;
    private readonly GameSaveFile _saveFile;
    private ScreenViewModel _currentScreen;

    public MainWindowViewModel()
        : this(static () => System.Windows.Application.Current?.Shutdown())
    {
    }

    public MainWindowViewModel(Action exit, GameSaveFile? saveFile = null)
    {
        _exit = exit;
        _saveFile = saveFile ?? new GameSaveFile(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Carcassonne", "save.json"));
        _currentScreen = CreateMenu();
    }

    public ScreenViewModel CurrentScreen
    {
        get => _currentScreen;
        private set => this.RaiseAndSetIfChanged(ref _currentScreen, value);
    }

    public void ShowMainMenu() => CurrentScreen = CreateMenu();

    public void ShowPlayerSetup() => CurrentScreen = new PlayerSetupViewModel(this);

    public void ShowRules() => CurrentScreen = new RulesViewModel(this);

    public void ShowGame(IReadOnlyList<GameRosterEntry> players)
    {
        string[] names = [.. players.Select(entry => entry.Name)];
        var setup = GameSetup.CreateDemo(names, shuffle: true);
        var session = new GameSession(setup);
        CurrentScreen = new GameScreenViewModel(players, session, ShowMainMenu, _saveFile);
    }

    private MainMenuViewModel CreateMenu() => new(this, _exit, _saveFile.Exists ? LoadGameAsync : null);

    private async Task LoadGameAsync()
    {
        var menu = CurrentScreen;
        var saved = await _saveFile.LoadAsync();
        GameRosterEntry[] players = [.. saved.Session.State.Players.Select((player, index) =>
            new GameRosterEntry(index + 1, player.Id, PlayerPalette.ByKey(saved.Colors[index])))];

        if (ReferenceEquals(CurrentScreen, menu))
            CurrentScreen = new GameScreenViewModel(players, saved.Session, ShowMainMenu, _saveFile, saved.Selection);
    }
}
