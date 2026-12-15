using System.Windows;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

// Точки маркеров участков: где на плите рисовать кружок для выбора участка.
public static class FeatureAnchors
{
    // Отступ от края плитки, дальше которого маркер уже не влезает.
    private const double Inset = 0.24;

    // Минимальный разнос маркеров.
    private const double Gap = 0.27;

    private const double Margin = 0.12;

    public static IReadOnlyDictionary<FeatureSegmentRef, Point> For(BoardPosition cell, TileDefinition tile)
    {
        var anchors = new Dictionary<FeatureSegmentRef, Point>();
        foreach (TileFeature feature in tile.Features)
            anchors[new FeatureSegmentRef(cell, feature.Id)] = Place(feature);

        Spread(anchors);
        return anchors;
    }

    // Точка участка — среднее его выходов, у монастыря — центр плитки.
    private static Point Place(TileFeature feature)
    {
        if (feature.Exits.Count == 0)
            return new Point(0.5, 0.5);

        // В узкой полосе между дорогой и городом у края больше места для фигурки.
        if (feature.AdjacentCityIds.Count > 0 && feature.Exits.Count == 2 &&
            BoardGeometry.Opposite(feature.Exits[0].Side) == feature.Exits[1].Side)
            return Edge(feature.Exits[0], Margin);

        double x = 0;
        double y = 0;
        foreach (FeatureExit exit in feature.Exits)
        {
            Point point = Edge(exit);
            x += point.X;
            y += point.Y;
        }

        return new Point(x / feature.Exits.Count, y / feature.Exits.Count);
    }

    // Середина стороны, сдвинутая внутрь плитки; слот задаёт положение вдоль стороны.
    private static Point Edge(FeatureExit exit, double inset = Inset)
    {
        double along = exit.Slot switch
        {
            EdgeSlot.BeforeCenter => 0.25,
            EdgeSlot.AfterCenter => 0.75,
            _ => 0.5
        };

        return exit.Side switch
        {
            TileSide.North => new Point(along, inset),
            TileSide.East => new Point(1 - inset, along),
            TileSide.South => new Point(1 - along, 1 - inset),
            _ => new Point(inset, 1 - along)
        };
    }

    // Участки, попавшие в одну точку, разводим: на месте остаётся описанный в плите раньше.
    private static void Spread(Dictionary<FeatureSegmentRef, Point> anchors)
    {
        FeatureSegmentRef[] keys = [.. anchors.Keys];

        for (int round = 0; round < 6; round++)
        {
            bool moved = false;
            for (int first = 0; first < keys.Length; first++)
            {
                for (int second = first + 1; second < keys.Length; second++)
                {
                    Point left = anchors[keys[first]];
                    Point right = anchors[keys[second]];
                    var delta = new Vector(right.X - left.X, right.Y - left.Y);
                    double distance = delta.Length;
                    if (distance >= Gap)
                        continue;

                    moved = true;
                    Vector direction = distance < 0.001 ? new Vector(0, -1) : delta / distance;
                    anchors[keys[second]] = Clamp(right + (direction * (Gap - distance)));
                }
            }

            if (!moved)
                return;
        }
    }

    private static Point Clamp(Point point) =>
        new(Math.Clamp(point.X, Margin, 1 - Margin), Math.Clamp(point.Y, Margin, 1 - Margin));
}
