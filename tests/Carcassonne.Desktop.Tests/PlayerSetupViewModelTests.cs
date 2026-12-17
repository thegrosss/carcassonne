using System.ComponentModel;
using Carcassonne.Core.Game;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class PlayerSetupViewModelTests
{
    [Fact]
    public void PaletteCoversEveryPlayerColor()
    {
        Assert.Equal(GameSetup.MaxPlayers, PlayerPalette.All.Count);
        Assert.Equal(GameSetup.MaxPlayers, PlayerPalette.All.Select(color => color.Key).Distinct().Count());
        Assert.Equal(GameSetup.MaxPlayers, PlayerPalette.All.Select(color => color.IconPath).Distinct().Count());
        Assert.All(PlayerPalette.All, color => Assert.EndsWith(".png", color.IconPath));
        Assert.All(PlayerPalette.All, color => Assert.False(string.IsNullOrWhiteSpace(color.Title)));
    }

    [Fact]
    public void SetupStartsWithTwoPlayers()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);

        Assert.Equal(GameSetup.MinPlayers, setup.Players.Count);
        Assert.Equal(new[] { 1, 2 }, setup.Players.Select(player => player.Number));
        Assert.Equal(new[] { "Игрок 1", "Игрок 2" }, setup.Players.Select(player => player.Name));
        Assert.Equal(new[] { "red", "blue" }, setup.Players.Select(player => player.Color.Key));
        Assert.True(setup.CanStartGame);
    }

    [Fact]
    public void AddingPlayersStopsAtFive()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);

        for (int attempt = 0; attempt < 6; attempt++)
        {
            setup.AddPlayer.Execute(null);
        }

        Assert.Equal(GameSetup.MaxPlayers, setup.Players.Count);
        Assert.False(setup.CanAddPlayer);
        Assert.Equal(
            GameSetup.MaxPlayers,
            setup.Players.Select(player => player.Color.Key).Distinct().Count());
    }

    [Fact]
    public void RemovingPlayersStopsAtTwo()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        setup.AddPlayer.Execute(null);

        Assert.True(setup.Players[0].CanRemove);

        setup.Players[0].Remove.Execute(null);
        setup.Players[0].Remove.Execute(null);

        Assert.Equal(GameSetup.MinPlayers, setup.Players.Count);
        Assert.All(setup.Players, player => Assert.False(player.CanRemove));
    }

    [Fact]
    public void NumbersStaySequentialAfterRemoval()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        setup.AddPlayer.Execute(null);
        setup.Players[0].Name = "Аня";
        setup.Players[1].Name = "Боря";
        setup.Players[2].Name = "Вера";

        setup.Players[0].Remove.Execute(null);

        Assert.Equal(new[] { "Боря", "Вера" }, setup.Players.Select(player => player.Name));
        Assert.Equal(new[] { 1, 2 }, setup.Players.Select(player => player.Number));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyNameBlocksTheStart(string name)
    {
        PlayerSetupViewModel setup = CreateSetup(out _);

        setup.Players[0].Name = name;

        Assert.False(setup.CanStartGame);
        Assert.True(setup.Players[0].HasError);
        Assert.False(string.IsNullOrWhiteSpace(setup.Players[0].ErrorHint));
        Assert.False(setup.StartGame.CanExecute(null));
    }

    [Fact]
    public void TooLongNameBlocksTheStart()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);

        setup.Players[0].Name = new string('А', PlayerSetupViewModel.MaxNameLength + 1);

        Assert.False(setup.CanStartGame);
        Assert.True(setup.Players[0].HasError);
    }

    [Fact]
    public void RepeatedNameBlocksTheStart()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);

        setup.Players[1].Name = "Игрок 1";

        Assert.False(setup.CanStartGame);
        Assert.All(setup.Players, player => Assert.True(player.HasError));
    }

    [Fact]
    public void RepeatedNameIsRecognisedRegardlessOfCase()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        setup.Players[0].Name = "Аня";
        setup.Players[1].Name = "аня";

        Assert.False(setup.CanStartGame);
    }

    [Fact]
    public void TrimmedNamesAllowTheStart()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);

        setup.Players[0].Name = "  Аня  ";
        setup.Players[1].Name = " Боря ";

        Assert.True(setup.CanStartGame);
        Assert.All(setup.Players, player => Assert.False(player.HasError));
    }

    [Fact]
    public void ColorTakenByAnotherPlayerStaysUnavailable()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        ColorChoice blueForFirst = setup.Players[0].ColorChoices.Single(choice => choice.Option.Key == "blue");

        Assert.False(blueForFirst.IsAvailable);

        blueForFirst.Select.Execute(null);

        Assert.Equal("red", setup.Players[0].Color.Key);
        Assert.Equal("blue", setup.Players[1].Color.Key);
    }

    [Fact]
    public void ChoosingFreeColorKeepsColorsDistinct()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        ColorChoice greenForFirst = setup.Players[0].ColorChoices.Single(choice => choice.Option.Key == "green");

        Assert.True(greenForFirst.IsAvailable);

        greenForFirst.Select.Execute(null);

        Assert.Equal("green", setup.Players[0].Color.Key);
        Assert.True(greenForFirst.IsSelected);
        Assert.Equal(2, setup.Players.Select(player => player.Color.Key).Distinct().Count());
        Assert.True(setup.Players[1].ColorChoices.Single(choice => choice.Option.Key == "red").IsAvailable);
    }

    [Fact]
    public void StartPassesTheRosterToNavigation()
    {
        PlayerSetupViewModel setup = CreateSetup(out RecordingNavigator navigator);
        setup.Players[0].Name = " Аня ";
        setup.Players[1].Name = "Боря";
        setup.AddPlayer.Execute(null);
        setup.Players[2].Name = "Вера";

        setup.StartGame.Execute(null);

        Assert.Equal(new[] { "ShowGame" }, navigator.Calls);
        IReadOnlyList<GameRosterEntry> roster = Assert.IsAssignableFrom<IReadOnlyList<GameRosterEntry>>(navigator.GamePlayers);
        Assert.Equal(new[] { "Аня", "Боря", "Вера" }, roster.Select(entry => entry.Name));
        Assert.Equal(new[] { 1, 2, 3 }, roster.Select(entry => entry.Number));
    }

    [Fact]
    public void StartDoesNothingWhileTheRosterIsInvalid()
    {
        PlayerSetupViewModel setup = CreateSetup(out RecordingNavigator navigator);

        setup.Players[0].Name = "";

        setup.StartGame.Execute(null);

        Assert.Empty(navigator.Calls);
    }

    [Fact]
    public void SetupNotifiesWhenTheRosterBecomesInvalid()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        var changed = new List<string?>();
        ((INotifyPropertyChanged)setup).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        setup.Players[0].Name = "";

        Assert.Contains(nameof(PlayerSetupViewModel.CanStartGame), changed);
    }

    [Fact]
    public void SetupNotifiesWhenTheRosterIsFull()
    {
        PlayerSetupViewModel setup = CreateSetup(out _);
        setup.AddPlayer.Execute(null);
        setup.AddPlayer.Execute(null);
        var changed = new List<string?>();
        ((INotifyPropertyChanged)setup).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        setup.AddPlayer.Execute(null);

        Assert.False(setup.CanAddPlayer);
        Assert.Contains(nameof(PlayerSetupViewModel.CanAddPlayer), changed);
    }

    [Fact]
    public void BackReturnsToTheMenu()
    {
        PlayerSetupViewModel setup = CreateSetup(out RecordingNavigator navigator);

        setup.Back.Execute(null);

        Assert.Equal(new[] { "ShowMainMenu" }, navigator.Calls);
    }

    private static PlayerSetupViewModel CreateSetup(out RecordingNavigator navigator)
    {
        navigator = new RecordingNavigator();
        return new PlayerSetupViewModel(navigator);
    }
}