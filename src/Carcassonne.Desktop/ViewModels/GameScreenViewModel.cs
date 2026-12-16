using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Game;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace Carcassonne.Desktop.ViewModels;

// Экран партии: поле, панель хода, команды игрока и сообщение движка.
public class GameScreenViewModel : ScreenViewModel
{
    private readonly IReadOnlyList<GameRosterEntry> _players;
    private readonly GameSession _session;
    private readonly bool _searchInBackground;
    private TurnPanelViewModel _panel;
    private FieldViewModel _field;
    private ICommand _placeMeeple;
    private ICommand _skipMeeple;
    private ICommand _endTurn;
    private ICommand _discardTile;
    private string? _message;
    private string? _saveStatus;

    public GameScreenViewModel(IReadOnlyList<GameRosterEntry> players, GameSession session, Action back,
        GameSaveFile? saveFile = null, BoardSelection? selection = null, bool searchInBackground = true)
        : base("Партия")
    {
        _players = players;
        _session = session;
        _searchInBackground = searchInBackground;
        PlayerColors = players.ToDictionary(entry => entry.Name, entry => entry.Color.Brush);
        var snapshot = session.Snapshot();
        _field = PrepareField(snapshot, selection);
        _panel = new TurnPanelViewModel(players, snapshot, _field);
        var save = saveFile is null
            ? ReactiveCommand.Create(() => { }, Signal.Return(false))
            : ReactiveCommand.CreateFromTask(() => SaveGameAsync(saveFile));
        Save = save;
        Back = ReactiveCommand.Create(back, save.IsExecuting.Select(saving => !saving));

        (_placeMeeple, _skipMeeple, _endTurn, _discardTile) = BuildCommands();
        PlacementSearch = CompletePlacementSearchAsync(snapshot, selection);
    }

    public event Action? Refreshed;

    // Цвета игроков по их именам: по ним поле рисует фигурки.
    public IReadOnlyDictionary<string, Brush> PlayerColors { get; }

    public TurnPanelViewModel Panel
    {
        get => _panel;
        private set => this.RaiseAndSetIfChanged(ref _panel, value);
    }

    public FieldViewModel Field
    {
        get => _field;
        private set => this.RaiseAndSetIfChanged(ref _field, value);
    }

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

    public string? SaveStatus
    {
        get => _saveStatus;
        private set => this.RaiseAndSetIfChanged(ref _saveStatus, value);
    }

    public ICommand PlaceMeeple
    {
        get => _placeMeeple;
        private set => this.RaiseAndSetIfChanged(ref _placeMeeple, value);
    }

    public ICommand SkipMeeple
    {
        get => _skipMeeple;
        private set => this.RaiseAndSetIfChanged(ref _skipMeeple, value);
    }

    public ICommand EndTurn
    {
        get => _endTurn;
        private set => this.RaiseAndSetIfChanged(ref _endTurn, value);
    }

    public ICommand DiscardTile
    {
        get => _discardTile;
        private set => this.RaiseAndSetIfChanged(ref _discardTile, value);
    }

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
            return new FieldViewModel(snapshot, PlaceTile, selection, placements: null);

        return new FieldViewModel(snapshot, PlaceTile, selection);
    }

    private async Task CompletePlacementSearchAsync(GameSnapshot snapshot, BoardSelection? selection = null)
    {
        var pendingField = Field;
        if (!pendingField.IsSearchingPlacements)
            return;

        var placements = await _session.FindLegalPlacementsAsync();
        if (ReferenceEquals(Field, pendingField))
            ShowTurn(snapshot, new FieldViewModel(snapshot, PlaceTile, selection, placements));
    }

    private void ShowTurn(GameSnapshot snapshot, FieldViewModel field)
    {
        Panel = new TurnPanelViewModel(_players, snapshot, field);
        Field = field;
        (PlaceMeeple, SkipMeeple, EndTurn, DiscardTile) = BuildCommands();
        Refreshed?.Invoke();
    }

    private (ICommand Place, ICommand Skip, ICommand End, ICommand Discard) BuildCommands() => (
        ReactiveCommand.Create(PlaceSelectedMeeple, this.WhenAnyValue(
            screen => screen.Panel.CanPlaceMeeple,
            screen => screen.Field.HasSelectedSegment,
            (canPlace, chosen) => canPlace && chosen)),
        ReactiveCommand.Create(SkipMeepleStep, this.WhenAnyValue(screen => screen.Panel.CanSkipMeeple)),
        ReactiveCommand.Create(EndTurnStep, this.WhenAnyValue(screen => screen.Panel.CanEndTurn)),
        ReactiveCommand.Create(DiscardTileStep, this.WhenAnyValue(screen => screen.Panel.CanDiscardTile)));

    private void PlaceTile(TilePlacement placement) => Apply(_session.PlaceTile(placement));

    private void PlaceSelectedMeeple()
    {
        if (Field.SelectedSegment is { } segment)
            Apply(_session.PlaceMeeple(segment));
    }

    private void SkipMeepleStep() => Apply(_session.SkipMeeple());

    private void EndTurnStep() => Apply(_session.PassTurn());

    private void DiscardTileStep() => Apply(_session.DiscardTile());

    private async Task SaveGameAsync(GameSaveFile saveFile)
    {
        try
        {
            SaveStatus = "Сохраняем…";
            await PlacementSearch;
            var selection = new BoardSelection(Field.Rotation, Field.Selected?.Position, Field.SelectedSegment);
            await saveFile.SaveAsync(_session.State, _players.Select(player => player.Color.Key).ToArray(), selection);
            SaveStatus = "Партия сохранена";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveStatus = "Не удалось сохранить партию";
        }
    }
}
