using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

public abstract class ScreenViewModel : ReactiveObject
{
    protected ScreenViewModel(string title) => Title = title;

    public string Title { get; }
}
