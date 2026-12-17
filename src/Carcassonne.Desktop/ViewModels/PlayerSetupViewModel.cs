using System.Collections.ObjectModel;
using System.Windows.Input;
using Carcassonne.Core.Game;
using Carcassonne.Desktop.Navigation;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Экран настройки партии: игроки, их имена и цвета.</summary>
public class PlayerSetupViewModel : ScreenViewModel
{
    /// <summary>Предельная длина имени игрока.</summary>
    public const int MaxNameLength = 20;

    private readonly INavigator _navigator;
    private readonly ObservableCollection<PlayerDraft> _players = [];
    private readonly ReadOnlyObservableCollection<PlayerDraft> _playersView;
    private bool _canAddPlayer;
    private bool _canStartGame;

    /// <summary>Создаёт экран с двумя игроками по умолчанию.</summary>
    public PlayerSetupViewModel(INavigator navigator)
        : base("Настройка партии")
    {
        _navigator = navigator;
        _playersView = new ReadOnlyObservableCollection<PlayerDraft>(_players);

        AddPlayer = ReactiveCommand.Create(AddNewPlayer);
        StartGame = ReactiveCommand.Create(StartNewGame, this.WhenAnyValue(screen => screen.CanStartGame));
        Back = ReactiveCommand.Create(navigator.ShowMainMenu);

        AddNewPlayer();
        AddNewPlayer();
    }

    /// <summary>Игроки в порядке хода.</summary>
    public ReadOnlyObservableCollection<PlayerDraft> Players => _playersView;

    /// <summary>Добавить игрока.</summary>
    public ICommand AddPlayer { get; }

    /// <summary>Начать партию с текущим составом.</summary>
    public ICommand StartGame { get; }

    /// <summary>Возврат в главное меню.</summary>
    public ICommand Back { get; }

    /// <summary>Можно добавить ещё одного игрока.</summary>
    public bool CanAddPlayer
    {
        get => _canAddPlayer;
        private set => this.RaiseAndSetIfChanged(ref _canAddPlayer, value);
    }

    /// <summary>Состав заполнен и партию можно начать.</summary>
    public bool CanStartGame
    {
        get => _canStartGame;
        private set => this.RaiseAndSetIfChanged(ref _canStartGame, value);
    }

    internal void SelectColor(PlayerDraft player, PlayerColorOption color)
    {
        if (_players.Any(other => !ReferenceEquals(other, player) && other.Color == color))
            return;

        player.ApplyColor(color);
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
            _players[index].SetNumber(index + 1);

        var usedColors = new HashSet<string>(_players.Select(player => player.Color.Key), StringComparer.Ordinal);
        foreach (PlayerDraft player in _players)
        {
            foreach (ColorChoice choice in player.ColorChoices)
            {
                choice.IsSelected = ReferenceEquals(choice.Option, player.Color);
                choice.IsAvailable = choice.IsSelected || !usedColors.Contains(choice.Option.Key);
            }
        }

        string[] names = [.. _players.Select(player => player.Name.Trim())];
        var repeatedNames = names
            .Where(name => name.Length > 0)
            .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        bool namesAreValid = true;
        for (int index = 0; index < _players.Count; index++)
        {
            string name = names[index];
            string hint = name.Length switch
            {
                0 => "Введите имя игрока.",
                _ when name.Length > MaxNameLength => $"Имя не длиннее {MaxNameLength} символов.",
                _ when repeatedNames.Contains(name) => "Такое имя уже есть.",
                _ => string.Empty
            };

            _players[index].SetError(hint.Length > 0, hint);
            namesAreValid &= hint.Length == 0;
        }

        foreach (PlayerDraft player in _players)
            player.SetCanRemove(_players.Count > GameSetup.MinPlayers);

        CanAddPlayer = _players.Count < GameSetup.MaxPlayers;
        CanStartGame = namesAreValid && _players.Count >= GameSetup.MinPlayers;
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

        GameRosterEntry[] roster =
        [
            .. _players.Select((player, index) => new GameRosterEntry(index + 1, player.Name.Trim(), player.Color))
        ];

        _navigator.ShowGame(roster);
    }
}