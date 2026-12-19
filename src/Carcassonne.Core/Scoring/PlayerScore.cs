namespace Carcassonne.Core.Scoring;

public readonly record struct PlayerScore(string PlayerId, int Points, int Meeples)
{
    public override string ToString() => $"'{PlayerId}': {Points} очк. ({Meeples} фиг.)";
}
