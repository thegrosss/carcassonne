using Carcassonne.Core.Game;
using Carcassonne.Desktop.ViewModels;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class PlayerSetupViewModelTests
{
    private readonly RecordingNavigator navigator = new();
    private readonly PlayerSetupViewModel setup;

    public PlayerSetupViewModelTests() => setup = new(navigator);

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
        Assert.Equal(GameSetup.MinPlayers, setup.Players.Count);
        Assert.Equal(new[] { 1, 2 }, setup.Players.Select(player => player.Number));
        Assert.Equal(new[] { "Игрок 1", "Игрок 2" }, setup.Players.Select(player => player.Name));
        Assert.Equal(new[] { "red", "blue" }, setup.Players.Select(player => player.Color.Key));
        Assert.True(setup.CanStartGame);
    }

    [Fact]
    public void AddingPlayersStopsAtFive()
    {
        var changed = new List<string?>();
        setup.PropertyChanged += (_, args) => changed.Add(args.PropertyName);
        for (int attempt = 0; attempt < 6; attempt++)
        {
            setup.AddPlayer.Execute(null);
        }

        Assert.Equal(GameSetup.MaxPlayers, setup.Players.Count);
        Assert.False(setup.CanAddPlayer);
        Assert.Contains(nameof(setup.CanAddPlayer), changed);
        Assert.Equal(
            GameSetup.MaxPlayers,
            setup.Players.Select(player => player.Color.Key).Distinct().Count());
    }

    [Fact]
    public void RemovingAPlayerRenumbersTheRemainingTwo()
    {
        setup.AddPlayer.Execute(null);
        setup.Players[0].Name = "Аня";
        setup.Players[1].Name = "Боря";
        setup.Players[2].Name = "Вера";

        Assert.True(setup.Players[0].CanRemove);
        setup.Players[0].Remove.Execute(null);
        setup.Players[0].Remove.Execute(null);
        Assert.Equal(GameSetup.MinPlayers, setup.Players.Count);
        Assert.All(setup.Players, player => Assert.False(player.CanRemove));

        Assert.Equal(new[] { "Боря", "Вера" }, setup.Players.Select(player => player.Name));
        Assert.Equal(new[] { 1, 2 }, setup.Players.Select(player => player.Number));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyNameBlocksTheStart(string name)
    {
        var changed = new List<string?>();
        setup.PropertyChanged += (_, args) => changed.Add(args.PropertyName);
        setup.Players[0].Name = name;
        Assert.Contains(nameof(setup.CanStartGame), changed);

        Assert.False(setup.CanStartGame);
        Assert.True(setup.Players[0].HasError);
        Assert.False(string.IsNullOrWhiteSpace(setup.Players[0].ErrorHint));
        Assert.False(setup.StartGame.CanExecute(null));
        setup.StartGame.Execute(null);
        Assert.Empty(navigator.Calls);
    }

    [Fact]
    public void TooLongNameBlocksTheStart()
    {
        setup.Players[0].Name = new string('А', PlayerSetupViewModel.MaxNameLength + 1);

        Assert.False(setup.CanStartGame);
        Assert.True(setup.Players[0].HasError);
    }

    [Theory]
    [InlineData("Игрок 1")]
    [InlineData("игрок 1")]
    public void RepeatedNameBlocksTheStart(string name)
    {
        setup.Players[1].Name = name;

        Assert.False(setup.CanStartGame);
        Assert.All(setup.Players, player => Assert.True(player.HasError));
    }

    [Fact]
    public void ColorTakenByAnotherPlayerStaysUnavailable()
    {
        ColorChoice blueForFirst = setup.Players[0].ColorChoices.Single(choice => choice.Option.Key == "blue");

        Assert.False(blueForFirst.IsAvailable);

        blueForFirst.Select.Execute(null);

        Assert.Equal("red", setup.Players[0].Color.Key);
        Assert.Equal("blue", setup.Players[1].Color.Key);
    }

    [Fact]
    public void ChoosingFreeColorKeepsColorsDistinct()
    {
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
        setup.Players[0].Name = " Аня ";
        setup.Players[1].Name = " Боря ";
        setup.AddPlayer.Execute(null);
        setup.Players[2].Name = "Вера";

        Assert.True(setup.CanStartGame);
        Assert.All(setup.Players, player => Assert.False(player.HasError));
        setup.StartGame.Execute(null);

        Assert.Equal(new[] { "ShowGame" }, navigator.Calls);
        IReadOnlyList<GameRosterEntry> roster = Assert.IsAssignableFrom<IReadOnlyList<GameRosterEntry>>(navigator.GamePlayers);
        Assert.Equal(new[] { "Аня", "Боря", "Вера" }, roster.Select(entry => entry.Name));
        Assert.Equal(new[] { 1, 2, 3 }, roster.Select(entry => entry.Number));
    }

    [Fact]
    public void BackReturnsToTheMenu()
    {
        setup.Back.Execute(null);

        Assert.Equal(new[] { "ShowMainMenu" }, navigator.Calls);
    }
}
