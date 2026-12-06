using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Общая часть результата подсчёта очков за объект: получатели очков и фигурки, которые
/// после подсчёта возвращаются в запасы. Если объект не завершён, очки не начисляются,
/// а фигурки остаются на поле.
/// </summary>
public abstract class FeatureScoreResult
{
    private protected FeatureScoreResult(
        FeatureGroup feature,
        bool isCompleted,
        IReadOnlyList<PlayerScore> scorers,
        IReadOnlyList<MeeplePlacement> meeplesToReturn)
    {
        Feature = feature;
        IsCompleted = isCompleted;
        Scorers = scorers;
        MeeplesToReturn = meeplesToReturn;
    }

    // Дорога, город, поле или монастырь, за который считались очки.
    public FeatureGroup Feature { get; }

    public bool IsCompleted { get; }

    // Число плиток объекта.
    public int TileCount => Feature.TileCount;

    // Игроки с наибольшим числом фигурок. Пусто, если объект не завершён или на нём нет фигурок.
    public IReadOnlyList<PlayerScore> Scorers { get; }

    // Все фигурки, стоявшие на объекте, включая фигурки игроков без большинства:
    // после подсчёта они возвращаются владельцам.
    public IReadOnlyList<MeeplePlacement> MeeplesToReturn { get; }

    public bool HasScorers => Scorers.Count > 0;
}