using Carcassonne.Desktop.ViewModels;

namespace Carcassonne.Desktop.Navigation;

/// <summary>Переключение экранов приложения.</summary>
public interface INavigator
{
    /// <summary>Показывает главное меню.</summary>
    void ShowMainMenu();

    /// <summary>Показывает экран настройки партии.</summary>
    void ShowPlayerSetup();

    /// <summary>Показывает правила игры.</summary>
    void ShowRules();

    /// <summary>Открывает экран партии с заданным составом игроков.</summary>
    void ShowGame(IReadOnlyList<GameRosterEntry> players);
}