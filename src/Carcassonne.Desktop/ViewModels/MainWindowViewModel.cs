using System.IO;
using Carcassonne.Application.Game;
using Carcassonne.Desktop.Navigation;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Главное окно: хранит текущий экран и переключает их.</summary>
public class MainWindowViewModel : ReactiveObject, INavigator
{
    private readonly Action _exit;
    private readonly GameSaveFile _saveFile;
    private ScreenViewModel _currentScreen;

    /// <summary>Создаёт окно, в котором «Выход» закрывает приложение.</summary>
    public MainWindowViewModel()
        : this(static () => System.Windows.Application.Current?.Shutdown())
    {
    }

    /// <summary>Создаёт окно с заданным действием выхода.</summary>
    public MainWindowViewModel(Action exit, GameSaveFile? saveFile = null)
    {
        _exit = exit;
        _saveFile = saveFile ?? new GameSaveFile(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Carcassonne", "save.json"));
        _currentScreen = CreateMenu();
    }

    /// <summary>Текущий экран.</summary>
    public ScreenViewModel CurrentScreen
    {
        get => _currentScreen;
        private set => this.RaiseAndSetIfChanged(ref _currentScreen, value);
    }

    /// <inheritdoc />
    public void ShowMainMenu() => CurrentScreen = CreateMenu();

    /// <inheritdoc />
    public void ShowPlayerSetup() => CurrentScreen = new PlayerSetupViewModel(this);

    /// <inheritdoc />
    public void ShowRules() => CurrentScreen = new RulesViewModel(this);

    /// <inheritdoc />
    public void ShowGame(IReadOnlyList<GameRosterEntry> players)
    {
        string[] names = [.. players.Select(entry => entry.Name)];
        CurrentScreen = new GameScreenViewModel(players, DemoPosition.CreateShuffledSession(names), ShowMainMenu, _saveFile);
    }

    private MainMenuViewModel CreateMenu() => new(this, _exit, _saveFile.Exists ? LoadGameAsync : null);

    private async Task LoadGameAsync()
    {
        var menu = CurrentScreen;
        var saved = await _saveFile.LoadAsync();
        var players = saved.Session.State.Players.Select((player, index) =>
            new GameRosterEntry(index + 1, player.Id, PlayerPalette.ByKey(saved.Colors[index]))).ToArray();

        if (ReferenceEquals(CurrentScreen, menu))
            CurrentScreen = new GameScreenViewModel(players, saved.Session, ShowMainMenu, _saveFile, saved.Selection);
    }
}
