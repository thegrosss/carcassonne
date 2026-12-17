using Carcassonne.Desktop.Navigation;
using Carcassonne.Desktop.ViewModels;

namespace Carcassonne.Desktop.Tests;

/// <summary>Навигатор, запоминающий запрошенные экраны.</summary>
internal sealed class RecordingNavigator : INavigator
{
    /// <summary>Запрошенные экраны в порядке запросов.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Состав партии, переданный при открытии экрана партии.</summary>
    public IReadOnlyList<GameRosterEntry>? GamePlayers { get; private set; }

    /// <inheritdoc />
    public void ShowMainMenu() => Calls.Add(nameof(ShowMainMenu));

    /// <inheritdoc />
    public void ShowPlayerSetup() => Calls.Add(nameof(ShowPlayerSetup));

    /// <inheritdoc />
    public void ShowRules() => Calls.Add(nameof(ShowRules));

    /// <inheritdoc />
    public void ShowGame(IReadOnlyList<GameRosterEntry> players)
    {
        Calls.Add(nameof(ShowGame));
        GamePlayers = players;
    }
}