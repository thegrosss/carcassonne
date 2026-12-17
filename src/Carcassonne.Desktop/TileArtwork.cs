using System.Windows;
using System.Windows.Media;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

internal sealed class TileArtwork(TileDefinition tile) : FrameworkElement
{
    public const double Size = 96;
    private const double CityDepth = 35;
    private static readonly Point Center = new(Size / 2, Size / 2);
    private static readonly Rect TileBounds = new(0, 0, Size, Size);
    private static readonly Geometry CityCap = Geometry.Parse("M 0,-4 H 96 V 0 L 80,16 V 28 L 72,35 H 24 L 16,28 V 16 L 0,0 Z");
    private static readonly Geometry CityBranch = Geometry.Parse("M 0,-4 H 96 V 0 L 79,16 V 29 L 66,42 V 58 H 30 V 42 L 17,29 V 16 L 0,0 Z");
    private static readonly Pen FieldBorder = MakePen(Brushes.OliveDrab, 1);
    private static readonly Pen RoadBorder = MakePen(Brushes.SaddleBrown, 14, PenLineCap.Round);
    private static readonly Pen RoadSurface = MakePen(Brushes.Wheat, 10, PenLineCap.Round);
    private static readonly Pen TownWall = MakePen(Brushes.Sienna, 2);
    private static readonly Pen RoofDetail = MakePen(Brushes.FloralWhite, 1.5);

    protected override void OnRender(DrawingContext drawing)
    {
        drawing.PushTransform(new ScaleTransform(ActualWidth / Size, ActualHeight / Size));
        drawing.PushClip(new RectangleGeometry(TileBounds));

        DrawMeadow(drawing);
        bool hasMonastery = tile.Features.Any(feature => feature.Type == TileFeatureType.Monastery);
        var roads = tile.Features.Where(feature => feature.Type == TileFeatureType.Road).ToArray();
        if (roads.Length > 1)
        {
            drawing.DrawEllipse(Brushes.Tan, TownWall, Center, 14, 14);
            drawing.DrawEllipse(Brushes.Moccasin, TownWall, Center, 5, 5);
        }

        foreach (TileFeature road in roads)
            DrawRoad(drawing, road, hasMonastery);

        foreach (TileFeature feature in tile.Features)
            if (feature.Type == TileFeatureType.City)
                DrawCity(drawing, feature);

        if (hasMonastery)
            DrawMonastery(drawing);

        drawing.Pop();
        drawing.Pop();
    }

    private static void DrawMeadow(DrawingContext drawing)
    {
        drawing.DrawRectangle(Brushes.DarkSeaGreen, null, TileBounds);
        drawing.DrawRectangle(null, FieldBorder, new Rect(0.5, 0.5, Size - 1, Size - 1));
        foreach (TileSide side in BoardGeometry.Sides)
        {
            drawing.PushTransform(Facing(side));
            drawing.DrawEllipse(Brushes.OliveDrab, null, new Point(13, 25), 5, 3);
            drawing.DrawEllipse(Brushes.DarkOliveGreen, null, new Point(12, 22), 3, 4);
            drawing.DrawEllipse(Brushes.OliveDrab, null, new Point(19, 28), 3, 2);
            drawing.DrawEllipse(Brushes.LightGreen, null, new Point(23, 12), 4, 2);
            drawing.Pop();
        }
    }

    private void DrawRoad(DrawingContext drawing, TileFeature road, bool hasMonastery)
    {
        var path = new StreamGeometry();
        using (StreamGeometryContext line = path.Open())
        {
            if (road.Exits.Count == 2)
            {
                FeatureExit start = road.Exits[0];
                FeatureExit end = road.Exits[1];
                line.BeginFigure(EdgePoint(start), false, false);
                line.BezierTo(EdgePoint(start, 32), EdgePoint(end, 32), EdgePoint(end), true, false);
            }
            else
            {
                foreach (FeatureExit exit in road.Exits)
                {
                    Point end = road.Exits.Count == 1 ? RoadEnd(exit, hasMonastery) : Center;
                    line.BeginFigure(EdgePoint(exit), false, false);
                    line.LineTo(end, true, false);
                }
            }
        }

        drawing.DrawGeometry(null, RoadBorder, path);
        drawing.DrawGeometry(null, RoadSurface, path);
    }

    private Point RoadEnd(FeatureExit exit, bool hasMonastery)
    {
        if (hasMonastery)
            return EdgePoint(exit, 36);

        if (tile.GetSide(BoardGeometry.Opposite(exit.Side)) == TileTerrain.City)
            return EdgePoint(exit, Size - CityDepth);

        return EdgePoint(exit, 32);
    }

    private static void DrawCity(DrawingContext drawing, TileFeature city)
    {
        var district = new GeometryGroup { FillRule = FillRule.Nonzero };
        foreach (FeatureExit exit in city.Exits)
        {
            Geometry section = (city.Exits.Count == 1 ? CityCap : CityBranch).Clone();
            section.Transform = Facing(exit.Side);
            district.Children.Add(section);
        }
        drawing.DrawGeometry(Brushes.BurlyWood, TownWall, district.GetOutlinedPathGeometry());

        foreach (FeatureExit exit in city.Exits)
        {
            drawing.PushTransform(Facing(exit.Side));
            drawing.DrawRoundedRectangle(Brushes.Maroon, null, new Rect(22, 10, 15, 11), 2, 2);
            drawing.DrawRoundedRectangle(Brushes.IndianRed, null, new Rect(60, 12, 13, 11), 2, 2);
            drawing.DrawLine(RoofDetail, new Point(24, 15.5), new Point(35, 15.5));
            drawing.DrawLine(RoofDetail, new Point(62, 17.5), new Point(71, 17.5));

            if (city.HasPennant && exit == city.Exits[0])
            {
                drawing.DrawGeometry(Brushes.Goldenrod, TownWall, Geometry.Parse("M 42,11 H 54 V 23 L 48,28 L 42,23 Z"));
            }
            drawing.Pop();
        }
    }

    private static void DrawMonastery(DrawingContext drawing)
    {
        drawing.DrawRoundedRectangle(Brushes.Linen, TownWall, new Rect(34, 34, 28, 28), 4, 4);
        drawing.DrawRoundedRectangle(Brushes.IndianRed, null, new Rect(39, 39, 18, 18), 3, 3);
        drawing.DrawLine(RoofDetail, new Point(48, 42), new Point(48, 54));
        drawing.DrawLine(RoofDetail, new Point(42, 48), new Point(54, 48));
    }

    private static Point EdgePoint(FeatureExit exit, double inset = 0)
    {
        double along = exit.Slot switch
        {
            EdgeSlot.BeforeCenter => Size / 4,
            EdgeSlot.AfterCenter => Size * 3 / 4,
            _ => Size / 2
        };
        return Facing(exit.Side).Transform(new Point(along, inset));
    }

    private static RotateTransform Facing(TileSide side) => new((int)side * 90, Center.X, Center.Y);

    private static Pen MakePen(Brush brush, double thickness, PenLineCap cap = PenLineCap.Flat)
    {
        var pen = new Pen(brush, thickness) { StartLineCap = cap, EndLineCap = cap, LineJoin = PenLineJoin.Round };
        pen.Freeze();
        return pen;
    }
}
