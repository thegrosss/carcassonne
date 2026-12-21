using System.Runtime.CompilerServices;
using Carcassonne.Application.Game;
using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
using ReactiveUI;
using ReactiveUI.Primitives.Concurrency;

namespace Carcassonne.Desktop.Tests;

internal static class TestScreen
{
    [ModuleInitializer]
    internal static void ConfigureScheduler() => RxSchedulers.MainThreadScheduler = ImmediateSequencer.Instance;

    internal static GameRosterEntry[] Roster =>
        [new(1, "Аня", PlayerPalette.ByKey("red")), new(2, "Боря", PlayerPalette.ByKey("blue"))];

    internal static GameScreenViewModel CreateScreen(out GameSession session, params TileDefinition[] drawPile)
    {
        var roster = Roster;
        var names = roster.Select(entry => entry.Name).ToArray();
        session = drawPile.Length == 0
            ? new GameSession(GameSetup.CreateDemo(names))
            : new GameSession(GameSetup.CreateDemo(names, drawPile));

        return new GameScreenViewModel(roster, session, () => { }, searchInBackground: false);
    }

    internal static Task RunOnStaThread(Action test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                test();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
