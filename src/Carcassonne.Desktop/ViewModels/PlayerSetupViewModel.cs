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
    private readonly ObservableCollection<PlayerDraft> _players = [];
    private bool _canAddPlayer;
    private bool _canStartGame;

    public PlayerSetupViewModel(INavigator navigator)
        : base("Настройка партии")
    {
        _navigator = navigator;
        Players = new ReadOnlyObservableCollection<PlayerDraft>(_players);

        AddPlayer = ReactiveCommand.Create(AddNewPlayer);
        StartGame = ReactiveCommand.Create(StartNewGame, this.WhenAnyValue(screen => screen.CanStartGame));
        Back = ReactiveCommand.Create(navigator.ShowMainMenu);

        AddNewPlayer();
        AddNewPlayer();
    }

    public ReadOnlyObservableCollection<PlayerDraft> Players { get; }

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
        if (_players.Any(other => !ReferenceEquals(other, player) && other.Color == color))
            return;

        player.Color = color;
        Refresh();
    }

    internal void RemovePlayer(PlayerDraft player)
    {
        if (_players.Count <= GameSetup.MinPlayers)
            return;

        _players.Remove(player);
        Refresh();
    }

    internal void Refresh()
    {
        for (int index = 0; index < _players.Count; index++)
        {
            var player = _players[index];
            player.Number = index + 1;
            player.CanRemove = _players.Count > GameSetup.MinPlayers;
            foreach (var choice in player.ColorChoices)
            {
                choice.IsSelected = ReferenceEquals(choice.Option, player.Color);
                choice.IsAvailable = choice.IsSelected || _players.All(other => other.Color.Key != choice.Option.Key);
            }
            player.SetError(NameError(player));
        }

        CanAddPlayer = _players.Count < GameSetup.MaxPlayers;
        CanStartGame = _players.Count >= GameSetup.MinPlayers && _players.All(player => !player.HasError);
    }

    private string NameError(PlayerDraft player)
    {
        string name = player.Name.Trim();
        if (name.Length == 0)
            return "Введите имя игрока.";
        if (name.Length > MaxNameLength)
            return $"Имя не длиннее {MaxNameLength} символов.";

        bool repeated = _players.Any(other => other != player &&
            string.Equals(other.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
        return repeated ? "Такое имя уже есть." : string.Empty;
    }

    private void AddNewPlayer()
    {
        if (_players.Count >= GameSetup.MaxPlayers)
            return;

        _players.Add(new PlayerDraft(this, _players.Count + 1, NextDefaultName(), FreeColor()));
        Refresh();
    }

    private PlayerColorOption FreeColor() =>
        PlayerPalette.All.FirstOrDefault(option => _players.All(player => !ReferenceEquals(player.Color, option)))
        ?? PlayerPalette.All[0];

    private string NextDefaultName()
    {
        for (int number = 1; ; number++)
        {
            string candidate = $"Игрок {number}";
            if (_players.All(player => !string.Equals(player.Name.Trim(), candidate, StringComparison.OrdinalIgnoreCase)))
                return candidate;
        }
    }

    private void StartNewGame()
    {
        if (!CanStartGame)
            return;

        var roster = _players.Select(player => new GameRosterEntry(player.Number, player.Name.Trim(), player.Color));
        _navigator.ShowGame(roster.ToArray());
    }
}
