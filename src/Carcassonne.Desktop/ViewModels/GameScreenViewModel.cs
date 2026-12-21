using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Game;
using ReactiveUI;
using ReactiveUI.Primitives.Signals;

namespace Carcassonne.Desktop.ViewModels;

// Экран партии: поле, панель хода, команды игрока и сообщение движка.
public class GameScreenViewModel : ScreenViewModel
{
    private readonly IReadOnlyList<GameRosterEntry> _players;
    private readonly GameSession _session;
    private readonly bool _searchInBackground;
    private string? _message;
    private string? _saveStatus;
    private bool _canGoBack = true;

    public GameScreenViewModel(IReadOnlyList<GameRosterEntry> players, GameSession session, Action back,
        GameSaveFile? saveFile = null, BoardSelection? selection = null, bool searchInBackground = true)
        : base("Партия")
    {
        _players = players;
        _session = session;
        _searchInBackground = searchInBackground;
        PlayerColors = players.ToDictionary(entry => entry.Name, entry => entry.Color.Brush);
        var snapshot = session.Snapshot();
        Field = PrepareField(snapshot, selection);
        Panel = new TurnPanelViewModel(players, snapshot, Field);
        Field.Redraw += OnSelectionChanged;
        Save = ReactiveCommand.CreateFromTask(
            () => saveFile is null ? Task.CompletedTask : SaveGameAsync(saveFile),
            Signal.Return(saveFile is not null));
        Back = ReactiveCommand.Create(back, this.WhenAnyValue(screen => screen.CanGoBack));

        PlaceMeeple = ReactiveCommand.Create(PlaceSelectedMeeple, this.WhenAnyValue(screen => screen.CanPlaceMeeple));
        SkipMeeple = ReactiveCommand.Create(() => Apply(_session.SkipMeeple()), this.WhenAnyValue(screen => screen.CanSkipMeeple));
        EndTurn = ReactiveCommand.Create(() => Apply(_session.PassTurn()), this.WhenAnyValue(screen => screen.CanEndTurn));
        DiscardTile = ReactiveCommand.Create(() => Apply(_session.DiscardTile()), this.WhenAnyValue(screen => screen.CanDiscardTile));
        PlacementSearch = CompletePlacementSearchAsync(snapshot, selection);
    }

    public event Action? Refreshed;

    // Цвета игроков по их именам: по ним поле рисует фигурки.
    public IReadOnlyDictionary<string, Brush> PlayerColors { get; }

    public TurnPanelViewModel Panel { get; private set; }
    public FieldViewModel Field { get; private set; }

    // Причина отказа движка; null, когда всё прошло.
    public string? Message
    {
        get => _message;
        private set
        {
            this.RaiseAndSetIfChanged(ref _message, value);
            this.RaisePropertyChanged(nameof(HasMessage));
        }
    }

    public bool HasMessage => _message is not null;
    public ICommand Back { get; }
    public ICommand Save { get; }
    public Task PlacementSearch { get; private set; }

    public bool CanGoBack
    {
        get => _canGoBack;
        private set => this.RaiseAndSetIfChanged(ref _canGoBack, value);
    }

    public string? SaveStatus
    {
        get => _saveStatus;
        private set => this.RaiseAndSetIfChanged(ref _saveStatus, value);
    }

    public ICommand PlaceMeeple { get; }
    public ICommand SkipMeeple { get; }
    public ICommand EndTurn { get; }
    public ICommand DiscardTile { get; }

    public bool CanPlaceMeeple => Field.HasSelectedSegment;
    public bool CanSkipMeeple => Panel.CanSkipMeeple;
    public bool CanEndTurn => Panel.CanEndTurn;
    public bool CanDiscardTile => Panel.CanDiscardTile;

    // Применяет результат действия: обновляет партию или показывает причину отказа.
    private void Apply(GameActionResult result)
    {
        if (!result.IsSuccess)
        {
            Message = result.Error;
            return;
        }

        Message = null;
        SaveStatus = null;
        GameSnapshot snapshot = _session.Snapshot();
        ShowTurn(snapshot, PrepareField(snapshot));
        PlacementSearch = CompletePlacementSearchAsync(snapshot);
    }

    private FieldViewModel PrepareField(GameSnapshot snapshot, BoardSelection? selection = null)
    {
        if (_searchInBackground && snapshot.CurrentTile is not null)
            return new FieldViewModel(snapshot, PlaceSelectedTile, selection, placements: null);

        return new FieldViewModel(snapshot, PlaceSelectedTile, selection);
    }

    private async Task CompletePlacementSearchAsync(GameSnapshot snapshot, BoardSelection? selection = null)
    {
        var pendingField = Field;
        if (!pendingField.IsSearchingPlacements)
            return;

        var placements = await _session.FindLegalPlacementsAsync();
        if (ReferenceEquals(Field, pendingField))
            ShowTurn(snapshot, new FieldViewModel(snapshot, PlaceSelectedTile, selection, placements));
    }

    private void ShowTurn(GameSnapshot snapshot, FieldViewModel field)
    {
        Field.Redraw -= OnSelectionChanged;
        Panel = new TurnPanelViewModel(_players, snapshot, field);
        Field = field;
        Field.Redraw += OnSelectionChanged;

        this.RaisePropertyChanged(nameof(Panel));
        this.RaisePropertyChanged(nameof(Field));
        this.RaisePropertyChanged(nameof(CanSkipMeeple));
        this.RaisePropertyChanged(nameof(CanEndTurn));
        this.RaisePropertyChanged(nameof(CanDiscardTile));
        OnSelectionChanged();
    }

    private void OnSelectionChanged()
    {
        this.RaisePropertyChanged(nameof(CanPlaceMeeple));
        Refreshed?.Invoke();
    }

    private void PlaceSelectedTile(TilePlacement placement) => Apply(_session.PlaceTile(placement));

    private void PlaceSelectedMeeple()
    {
        if (Field.SelectedSegment is { } segment)
            Apply(_session.PlaceMeeple(segment));
    }

    private async Task SaveGameAsync(GameSaveFile saveFile)
    {
        CanGoBack = false;
        try
        {
            SaveStatus = "Сохраняем…";
            await PlacementSearch;
            var selection = new BoardSelection(Field.Rotation, Field.Selected?.Position, Field.SelectedSegment);
            await saveFile.SaveAsync(_session.State, [.. _players.Select(player => player.Color.Key)], selection);
            SaveStatus = "Партия сохранена";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveStatus = "Не удалось сохранить партию";
        }
        finally
        {
            CanGoBack = true;
        }
    }
}
