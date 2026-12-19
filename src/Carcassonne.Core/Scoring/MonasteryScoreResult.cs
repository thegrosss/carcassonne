using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public sealed class MonasteryScoreResult : FeatureScoreResult
{
    internal MonasteryScoreResult(
        FeatureGroup monastery,
        bool isCompleted,
        int surroundingTileCount,
        int points,
        IReadOnlyList<PlayerScore> scorers,
        IReadOnlyList<MeeplePlacement> meeplesToReturn)
        : base(monastery, isCompleted, scorers, meeplesToReturn)
    {
        SurroundingTileCount = surroundingTileCount;
        Points = points;
    }

    public FeatureGroup Monastery => Feature;

    // Сколько из восьми клеток вокруг монастыря занято плитками (0..8).
    public int SurroundingTileCount { get; }

    // Очки монастыря: 1 за плитку монастыря и по 1 за каждую занятую клетку вокруг.
    // При полном окружении — 9 очков; у незавершённого монастыря это очки конца партии.
    public int Points { get; }

    public override string ToString() =>
        $"Монастырь: занято {SurroundingTileCount} из 8 клеток, {Points} очк., получателей {Scorers.Count}";
}
