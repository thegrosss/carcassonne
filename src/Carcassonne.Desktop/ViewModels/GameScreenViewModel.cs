using System.Windows.Input;
using System.Windows.Media;
using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Game;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

// Экран партии: поле, панель хода, команды игрока и сообщение движка.
public class GameScreenViewModel : ScreenViewModel
{
    private readonly IReadOnlyList<GameRosterEntry> _players;
    private readonly GameSession _session;
    private TurnPanelViewModel _panel;
    private FieldViewModel _field;
    private ICommand _placeMeeple;
    private ICommand _skipMeeple;
    private ICommand _endTurn;
    private ICommand _discardTile;
    private string? _message;

    public GameScreenViewModel(IReadOnlyList<GameRosterEntry> players, GameSession session, Action back)
        : base("Партия")
    {
        _players = players;
        _session = session;
        PlayerColors = players.ToDictionary(entry => entry.Name, entry => entry.Color.Brush);
        _panel = new TurnPanelViewModel(players, session.Snapshot());
        _field = new FieldViewModel(session.Snapshot(), PlaceTile);
        Back = ReactiveCommand.Create(back);

        (_placeMeeple, _skipMeeple, _endTurn, _discardTile) = BuildCommands();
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
        GameSnapshot snapshot = _session.Snapshot();
        Panel = new TurnPanelViewModel(_players, snapshot);
        Field = new FieldViewModel(snapshot, PlaceTile);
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
}