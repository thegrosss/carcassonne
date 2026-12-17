namespace Carcassonne.Core.Scoring;

/// <summary>
/// Очки, которые получает игрок за объект, и число его фигурок, участвовавших в подсчёте.
/// </summary>
public readonly record struct PlayerScore(string PlayerId, int Points, int Meeples)
{
    public override string ToString() => $"'{PlayerId}': {Points} очк. ({Meeples} фиг.)";
}