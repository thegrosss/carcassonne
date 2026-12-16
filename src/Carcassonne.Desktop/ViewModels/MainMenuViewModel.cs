using System.IO;
using System.Windows.Input;
using Carcassonne.Desktop.Navigation;
using ReactiveUI;
using ReactiveUI.Primitives.Signals;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Главное меню.</summary>
public class MainMenuViewModel : ScreenViewModel
{
    private string? _loadError;

    public MainMenuViewModel(INavigator navigator, Action exit, Func<Task>? loadGame = null)
        : base("Каркассон")
    {
        StartNewGame = ReactiveCommand.Create(navigator.ShowPlayerSetup);
        ShowRules = ReactiveCommand.Create(navigator.ShowRules);
        Exit = ReactiveCommand.Create(exit);
        ContinueGame = loadGame is null
            ? ReactiveCommand.Create(() => { }, Signal.Return(false))
            : ReactiveCommand.CreateFromTask(() => ContinueGameAsync(loadGame));
    }

    /// <summary>Начать новую партию.</summary>
    public ICommand StartNewGame { get; }

    /// <summary>Открыть правила игры.</summary>
    public ICommand ShowRules { get; }

    /// <summary>Закрыть приложение.</summary>
    public ICommand Exit { get; }

    public ICommand ContinueGame { get; }

    public string? LoadError
    {
        get => _loadError;
        private set => this.RaiseAndSetIfChanged(ref _loadError, value);
    }

    private async Task ContinueGameAsync(Func<Task> loadGame)
    {
        LoadError = null;
        try
        {
            await loadGame();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            LoadError = "Не удалось загрузить сохранение. Файл недоступен или повреждён.";
        }
    }
}
