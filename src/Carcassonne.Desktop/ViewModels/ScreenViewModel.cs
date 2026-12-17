using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Экран приложения.</summary>
public abstract class ScreenViewModel : ReactiveObject
{
    /// <summary>Создаёт экран с заголовком.</summary>
    protected ScreenViewModel(string title) => Title = title;

    /// <summary>Заголовок экрана.</summary>
    public string Title { get; }
}