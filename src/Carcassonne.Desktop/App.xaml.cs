using System.Windows;
using ReactiveUI;
using ReactiveUI.Primitives.Concurrency;

namespace Carcassonne.Desktop;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        RxSchedulers.MainThreadScheduler = DispatcherSequencer.Main;
        base.OnStartup(e);
    }
}
