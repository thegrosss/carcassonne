using Carcassonne.Core.Game;

namespace Carcassonne.Desktop.ViewModels;

// Панель хода: кто ходит, какой шаг, счёт и запас фигурок.
public class TurnPanelViewModel
{
    private const string NowhereToPlaceHint = "Плитку некуда положить — сбрось её";

    private readonly GameSnapshot _snapshot;

    public TurnPanelViewModel(IReadOnlyList<GameRosterEntry> players, GameSnapshot snapshot, FieldViewModel? field = null)
    {
        _snapshot = snapshot;
        PlayerScoreRow[] rows = [.. snapshot.Players.Select((player, index) => new PlayerScoreRow(
            index + 1, player.Id, players[index].Color, snapshot.Scores[player.Id],
            player.AvailableMeeples(snapshot.Meeples), !IsFinished && index == snapshot.CurrentPlayerIndex))];
        ActivePlayer = rows[snapshot.CurrentPlayerIndex];
        Rows = IsFinished ? [.. rows.OrderByDescending(row => row.Score)] : rows;
        if (IsFinished)
        {
            var winners = snapshot.Winners;
            ResultText = winners.Count == 1
                ? $"Победитель: {winners[0]}"
                : $"Ничья: {string.Join(", ", winners)}";
        }

        PhaseNumber = IsFinished ? 0 : (int)snapshot.Phase + 1;
        PhaseTitle = DescribePhase(snapshot.Phase);
        CanDiscardTile = field?.CanDiscardTile ?? (snapshot.CurrentTile is not null && snapshot.FindLegalPlacements().Count == 0);
        PhaseHint = CanDiscardTile ? NowhereToPlaceHint : DescribeHint(snapshot.Phase);
        if (field?.IsSearchingPlacements == true)
            PhaseHint = "Ищем места для плитки…";
        Steps = IsFinished ? [] : [.. Enumerable.Range(1, 3).Select(number => new PhaseStep(number, number <= PhaseNumber, number == PhaseNumber))];
        DeckCount = snapshot.DrawPile.Count;
    }

    public IReadOnlyList<PlayerScoreRow> Rows { get; }
    public bool IsFinished => _snapshot.Phase == TurnPhase.Finished;
    public string ResultText { get; } = string.Empty;

    public PlayerScoreRow ActivePlayer { get; }
    public int PhaseNumber { get; }
    public string PhaseTitle { get; }
    public string PhaseHint { get; }
    public IReadOnlyList<PhaseStep> Steps { get; }
    public int DeckCount { get; }
    public bool CanSkipMeeple => _snapshot.Phase == TurnPhase.PlaceMeeple;
    public bool CanEndTurn => _snapshot.Phase == TurnPhase.PassTurn;
    public bool CanDiscardTile { get; }

    private static string DescribePhase(TurnPhase phase) => phase switch
    {
        TurnPhase.PlaceTile => "Выложить плитку",
        TurnPhase.PlaceMeeple => "Поставить или пропустить фигурку",
        TurnPhase.PassTurn => "Начислить очки и передать ход",
        _ => "партия завершена"
    };

    private static string DescribeHint(TurnPhase phase) => phase switch
    {
        TurnPhase.PlaceTile => "Поверни плитку и выбери место",
        TurnPhase.PlaceMeeple => "Фигурку можно поставить или пропустить",
        TurnPhase.PassTurn => "Очки начислятся, и ход перейдёт дальше",
        _ => string.Empty
    };
}

public sealed record PhaseStep(int Number, bool IsReached, bool IsCurrent);

public sealed record PlayerScoreRow(
    int Number,
    string Name,
    PlayerColorOption Color,
    int Score,
    int MeeplesLeft,
    bool IsActive);
