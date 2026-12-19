using Carcassonne.Desktop.ViewModels;

namespace Carcassonne.Desktop.Navigation;

public interface INavigator
{
    void ShowMainMenu();
    void ShowPlayerSetup();
    void ShowRules();
    void ShowGame(IReadOnlyList<GameRosterEntry> players);
}
