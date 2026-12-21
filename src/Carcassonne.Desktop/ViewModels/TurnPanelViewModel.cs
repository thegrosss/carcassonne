using Carcassonne.Core.Game;

namespace Carcassonne.Desktop.ViewModels;

// Панель хода: кто ходит, какой шаг, счёт и запас фигурок.
public class TurnPanelViewModel
{
    private readonly TurnPhase _phase;

    public TurnPanelViewModel(IReadOnlyList<GameRosterEntry> players, GameSnapshot snapshot, FieldViewModel? field = null)
    {
        _phase = snapshot.Phase;
        var rows = new PlayerScoreRow[snapshot.Players.Count];
        for (int index = 0; index < rows.Length; index++)
        {
            var player = snapshot.Players[index];
            bool isActive = !IsFinished && index == snapshot.CurrentPlayerIndex;
            rows[index] = new PlayerScoreRow(index + 1, player.Id, players[index].Color,
                snapshot.Scores[player.Id], player.AvailableMeeples(snapshot.Meeples), isActive);
        }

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
        (PhaseTitle, PhaseHint) = snapshot.Phase switch
        {
            TurnPhase.PlaceTile => ("Выложить плитку", "Поверни плитку и выбери место"),
            TurnPhase.PlaceMeeple => ("Поставить или пропустить фигурку", "Фигурку можно поставить или пропустить"),
            TurnPhase.PassTurn => ("Начислить очки и передать ход", "Очки начислятся, и ход перейдёт дальше"),
            _ => ("партия завершена", string.Empty)
        };
        CanDiscardTile = field is null
            ? snapshot.CurrentTile is not null && snapshot.FindLegalPlacements().Count == 0
            : field.CanDiscardTile;
        if (field?.IsSearchingPlacements == true)
            PhaseHint = "Ищем места для плитки…";
        else if (CanDiscardTile)
            PhaseHint = "Плитку некуда положить — сбрось её";
        Steps = IsFinished ? [] : [.. Enumerable.Range(1, 3).Select(number => new PhaseStep(number, number <= PhaseNumber, number == PhaseNumber))];
        DeckCount = snapshot.DrawPile.Count;
    }

    public IReadOnlyList<PlayerScoreRow> Rows { get; }
    public bool IsFinished => _phase == TurnPhase.Finished;
    public string ResultText { get; } = string.Empty;

    public PlayerScoreRow ActivePlayer { get; }
    public int PhaseNumber { get; }
    public string PhaseTitle { get; }
    public string PhaseHint { get; }
    public IReadOnlyList<PhaseStep> Steps { get; }
    public int DeckCount { get; }
    public bool CanSkipMeeple => _phase == TurnPhase.PlaceMeeple;
    public bool CanEndTurn => _phase == TurnPhase.PassTurn;
    public bool CanDiscardTile { get; }
}

public sealed record PhaseStep(int Number, bool IsReached, bool IsCurrent);

public sealed record PlayerScoreRow(
    int Number,
    string Name,
    PlayerColorOption Color,
    int Score,
    int MeeplesLeft,
    bool IsActive);
