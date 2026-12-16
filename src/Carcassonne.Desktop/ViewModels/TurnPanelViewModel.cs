using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

// Панель хода: кто ходит, какой шаг, счёт и запас фигурок.
public class TurnPanelViewModel : ReactiveObject
{
    private const string NowhereToPlaceHint = "Плитку некуда положить — сбрось её";

    private readonly GameSnapshot _snapshot;

    public TurnPanelViewModel(IReadOnlyList<GameRosterEntry> players, GameSnapshot snapshot, FieldViewModel? field = null)
    {
        _snapshot = snapshot;
        var rows = BuildRows(players, snapshot);
        ActivePlayer = rows[snapshot.CurrentPlayerIndex];
        Rows = IsFinished ? rows.OrderByDescending(row => row.Score).ToArray() : rows;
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
        CanPlaceMeeple = snapshot.Phase == TurnPhase.PlaceMeeple && ActivePlayer.MeeplesLeft > 0 &&
            (field?.AvailableSegments ?? snapshot.FindAvailableMeeplePlacements()).Count > 0;
        PhaseHint = CanDiscardTile ? NowhereToPlaceHint : DescribeHint(snapshot.Phase);
        if (field?.IsSearchingPlacements == true)
            PhaseHint = "Ищем места для плитки…";
        Steps = IsFinished ? [] : BuildSteps(PhaseNumber);
        FreeMeeples = ActivePlayer.MeeplesLeft;
        Tile = snapshot.CurrentTile ?? PlacedTile(snapshot);
        DeckCount = snapshot.DrawPile.Count;
    }

    public IReadOnlyList<PlayerScoreRow> Rows { get; }

    public bool IsFinished => _snapshot.Phase == TurnPhase.Finished;

    public string ResultText { get; } = string.Empty;

    public PlayerScoreRow ActivePlayer { get; }

    public int PhaseNumber { get; }

    public int PhaseCount => 3;

    public string PhaseTitle { get; }

    public string PhaseHint { get; }

    public IReadOnlyList<PhaseStep> Steps { get; }

    public int FreeMeeples { get; }

    public TileDefinition? Tile { get; }

    public int DeckCount { get; }

    public bool CanPlaceMeeple { get; }

    public bool CanSkipMeeple => _snapshot.Phase == TurnPhase.PlaceMeeple;

    public bool CanEndTurn => _snapshot.Phase == TurnPhase.PassTurn;

    public bool CanDiscardTile { get; }

    private static string DescribePhase(TurnPhase phase) => phase switch
    {
        TurnPhase.PlaceTile => "Выложить плитку",
        TurnPhase.PlaceMeeple => "Поставить или пропустить фигурку",
        TurnPhase.PassTurn => "Начислить очки и передать ход",
        _ => TurnPhaseDescription.Describe(phase)
    };

    private static string DescribeHint(TurnPhase phase) => phase switch
    {
        TurnPhase.PlaceTile => "Поверни плитку и выбери место",
        TurnPhase.PlaceMeeple => "Фигурку можно поставить или пропустить",
        TurnPhase.PassTurn => "Очки начислятся, и ход перейдёт дальше",
        _ => string.Empty
    };

    private static IReadOnlyList<PhaseStep> BuildSteps(int phaseNumber)
    {
        var steps = new List<PhaseStep>(3);

        for (int number = 1; number <= 3; number++)
            steps.Add(new PhaseStep(number, IsReached: number <= phaseNumber, IsCurrent: number == phaseNumber));

        return steps.AsReadOnly();
    }

    private static TileDefinition? PlacedTile(GameSnapshot snapshot) =>
        snapshot.PlacedTilePosition is { } position && snapshot.Board.TryGetValue(position, out TileDefinition? tile)
            ? tile
            : null;

    private static IReadOnlyList<PlayerScoreRow> BuildRows(
        IReadOnlyList<GameRosterEntry> players,
        GameSnapshot snapshot)
    {
        var rows = new List<PlayerScoreRow>(snapshot.Players.Count);

        for (int index = 0; index < snapshot.Players.Count; index++)
        {
            Player player = snapshot.Players[index];
            GameRosterEntry? entry = players.FirstOrDefault(item => item.Name == player.Id);
            int onBoard = snapshot.Meeples.Count(meeple => meeple.PlayerId == player.Id);

            rows.Add(new PlayerScoreRow(
                Number: index + 1,
                Name: player.Id,
                Color: entry?.Color ?? PlayerPalette.All[0],
                Score: snapshot.Scores.TryGetValue(player.Id, out int score) ? score : 0,
                MeeplesLeft: Math.Max(0, player.MeepleSupply - onBoard),
                IsActive: snapshot.Phase != TurnPhase.Finished && index == snapshot.CurrentPlayerIndex));
        }

        return rows.AsReadOnly();
    }
}
