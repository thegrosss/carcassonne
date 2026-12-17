namespace Carcassonne.Core.Game;

/// <summary>Названия этапов хода для сообщений об ошибках и подписей в интерфейсе.</summary>
public static class TurnPhaseDescription
{
    public static string Describe(TurnPhase phase) => phase switch
    {
        TurnPhase.PlaceTile => "выложить плитку",
        TurnPhase.PlaceMeeple => "поставить или пропустить фигурку",
        TurnPhase.PassTurn => "передать ход",
        TurnPhase.Finished => "партия завершена",
        _ => phase.ToString()
    };
}
