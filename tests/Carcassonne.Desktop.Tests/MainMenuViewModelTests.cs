using System.ComponentModel;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class MainMenuViewModelTests
{
    [Fact]
    public void RulesCoverTheTurnAndEveryScoringCase()
    {
        var rules = new RulesViewModel(new RecordingNavigator());

        Assert.Equal(
            new[]
            {
                "Состав игры",
                "Подготовка к игре",
                "Ход игрока",
                "Как выложить квадрат",
                "Как выставить подданного",
                "Несколько подданных на одном объекте",
                "Подданный в завершённом объекте",
                "Завершение дороги",
                "Завершение города",
                "Завершение монастыря",
                "Поля и крестьяне",
                "Конец игры",
                "Победа"
            },
            rules.Sections.Select(section => section.Heading));
        Assert.All(rules.Sections, section => Assert.False(string.IsNullOrWhiteSpace(section.Text)));
    }

    [Fact]
    public void ShellNavigationSwitchesScreensAndNotifies()
    {
        var shell = new MainWindowViewModel(() => { });
        var changed = new List<string?>();
        ((INotifyPropertyChanged)shell).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        shell.ShowPlayerSetup();

        Assert.IsType<PlayerSetupViewModel>(shell.CurrentScreen);
        Assert.Equal(new[] { "CurrentScreen" }, changed);
    }
}
