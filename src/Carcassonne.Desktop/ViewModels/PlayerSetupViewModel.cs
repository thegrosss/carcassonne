using System.Collections.ObjectModel;
using System.Windows.Input;
using Carcassonne.Core.Game;
using Carcassonne.Desktop.Navigation;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

public class PlayerSetupViewModel : ScreenViewModel
{
    public const int MaxNameLength = 20;

    private readonly INavigator _navigator;
    private bool _canAddPlayer;
    private bool _canStartGame;

    public PlayerSetupViewModel(INavigator navigator)
        : base("Настройка партии")
    {
        _navigator = navigator;
        AddPlayer = ReactiveCommand.Create(AddNewPlayer);
        StartGame = ReactiveCommand.Create(StartNewGame, this.WhenAnyValue(screen => screen.CanStartGame));
        Back = ReactiveCommand.Create(navigator.ShowMainMenu);

        AddNewPlayer();
        AddNewPlayer();
    }

    public ObservableCollection<PlayerDraft> Players { get; } = [];

    public ICommand AddPlayer { get; }

    public ICommand StartGame { get; }

    public ICommand Back { get; }

    public bool CanAddPlayer
    {
        get => _canAddPlayer;
        private set => this.RaiseAndSetIfChanged(ref _canAddPlayer, value);
    }

    public bool CanStartGame
    {
        get => _canStartGame;
        private set => this.RaiseAndSetIfChanged(ref _canStartGame, value);
    }

    internal void SelectColor(PlayerDraft player, PlayerColorOption color)
    {
        if (ColorIsTaken(color, player))
            return;

        player.Color = color;
        Refresh();
    }

    internal void RemovePlayer(PlayerDraft player)
    {
        if (Players.Count <= GameSetup.MinPlayers)
            return;

        Players.Remove(player);
        Refresh();
    }

    internal void Refresh()
    {
        bool canRemove = Players.Count > GameSetup.MinPlayers;
        for (int index = 0; index < Players.Count; index++)
        {
            var player = Players[index];
            player.Number = index + 1;
            player.CanRemove = canRemove;
            foreach (var choice in player.ColorChoices)
            {
                choice.IsSelected = choice.Option == player.Color;
                choice.IsAvailable = choice.IsSelected || !ColorIsTaken(choice.Option);
            }
            player.SetError(NameError(player));
        }

        CanAddPlayer = Players.Count < GameSetup.MaxPlayers;
        CanStartGame = Players.Count >= GameSetup.MinPlayers && Players.All(player => !player.HasError);
    }

    private string NameError(PlayerDraft player)
    {
        string name = player.Name.Trim();
        if (name.Length == 0)
            return "Введите имя игрока.";
        if (name.Length > MaxNameLength)
            return $"Имя не длиннее {MaxNameLength} символов.";

        return NameIsTaken(name, player) ? "Такое имя уже есть." : string.Empty;
    }

    private bool ColorIsTaken(PlayerColorOption color, PlayerDraft? except = null) =>
        Players.Any(player => player != except && player.Color == color);

    private bool NameIsTaken(string name, PlayerDraft? except = null) =>
        Players.Any(player => player != except &&
            string.Equals(player.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));

    private void AddNewPlayer()
    {
        if (Players.Count >= GameSetup.MaxPlayers)
            return;

        Players.Add(new PlayerDraft(this, Players.Count + 1, NextDefaultName(), FreeColor()));
        Refresh();
    }

    private PlayerColorOption FreeColor() =>
        PlayerPalette.All.First(option => !ColorIsTaken(option));

    private string NextDefaultName()
    {
        for (int number = 1; ; number++)
        {
            string candidate = $"Игрок {number}";
            if (!NameIsTaken(candidate))
                return candidate;
        }
    }

    private void StartNewGame()
    {
        if (!CanStartGame)
            return;

        GameRosterEntry[] roster = [.. Players.Select(player => new GameRosterEntry(player.Number, player.Name.Trim(), player.Color))];
        _navigator.ShowGame(roster);
    }
}

public sealed record GameRosterEntry(int Number, string Name, PlayerColorOption Color);
