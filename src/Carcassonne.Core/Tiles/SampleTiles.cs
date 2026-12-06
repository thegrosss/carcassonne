namespace Carcassonne.Core.Tiles;

public static class SampleTiles
{
    // Стартовая плитка базовой игры (обозначение CRFR): город занимает всю северную сторону,
    // прямая дорога проходит с запада на восток параллельно городу, поле остаётся на юге.
    // Она выкладывается в центр поля до начала партии, поэтому в колоду не входит.
    public static TileDefinition StartingTile { get; } = new(
        "sample-starting-tile",
        TileTerrain.City, TileTerrain.Road, TileTerrain.Field, TileTerrain.Road,
        new TileFeature("city", TileFeatureType.City, new FeatureExit(TileSide.North)),
        new TileFeature("road", TileFeatureType.Road,
            new FeatureExit(TileSide.West), new FeatureExit(TileSide.East)),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter)));

    public static TileDefinition StraightRoad { get; } = new(
        "sample-straight-road",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("road", TileFeatureType.Road,
            new FeatureExit(TileSide.North), new FeatureExit(TileSide.South)),
        new TileFeature("west-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)),
        new TileFeature("east-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter)));

    public static TileDefinition RoadEnd { get; } = new(
        "sample-road-end",
        TileTerrain.Field, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("road", TileFeatureType.Road, new FeatureExit(TileSide.South)),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)));

    // Дорога поворачивает: входит с севера, выходит на запад.
    public static TileDefinition CurvedRoad { get; } = new(
        "sample-curved-road",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.Field, TileTerrain.Road,
        new TileFeature("road", TileFeatureType.Road,
            new FeatureExit(TileSide.North), new FeatureExit(TileSide.West)),
        new TileFeature("north-west-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)),
        new TileFeature("outer-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter)));

    // Перекрёсток: четыре дороги сходятся в центре и считаются четырьмя разными дорогами,
    // поле разделено на четыре независимых участка.
    public static TileDefinition Crossroads { get; } = new(
        "sample-crossroads",
        TileTerrain.Road, TileTerrain.Road, TileTerrain.Road, TileTerrain.Road,
        new TileFeature("road-north", TileFeatureType.Road, new FeatureExit(TileSide.North)),
        new TileFeature("road-east", TileFeatureType.Road, new FeatureExit(TileSide.East)),
        new TileFeature("road-south", TileFeatureType.Road, new FeatureExit(TileSide.South)),
        new TileFeature("road-west", TileFeatureType.Road, new FeatureExit(TileSide.West)),
        new TileFeature("north-east-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter)),
        new TileFeature("north-west-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)),
        new TileFeature("south-west-field", TileFeatureType.Field,
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter)),
        new TileFeature("south-east-field", TileFeatureType.Field,
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter)));

    // Город занимает всю северную сторону, остальное — поле.
    public static TileDefinition CityEnd { get; } = new(
        "sample-city-end",
        TileTerrain.City, TileTerrain.Field, TileTerrain.Field, TileTerrain.Field,
        new TileFeature("city", TileFeatureType.City, new FeatureExit(TileSide.North)),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)));

    // То же, но город с гербом: при подсчёте города герб приносит дополнительные очки.
    public static TileDefinition CityEndWithPennant { get; } = new(
        "sample-city-end-with-pennant",
        TileTerrain.City, TileTerrain.Field, TileTerrain.Field, TileTerrain.Field,
        new TileFeature("city", TileFeatureType.City, true, new FeatureExit(TileSide.North)),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)));

    // Город проходит через плитку с севера на юг одним участком; поле разделено на западное и восточное.
    public static TileDefinition CityAcross { get; } = new(
        "sample-city-across",
        TileTerrain.City, TileTerrain.Field, TileTerrain.City, TileTerrain.Field,
        new TileFeature("city", TileFeatureType.City,
            new FeatureExit(TileSide.North), new FeatureExit(TileSide.South)),
        new TileFeature("west-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter)),
        new TileFeature("east-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter)));

    public static TileDefinition SplitCities { get; } = new(
        "sample-split-cities",
        TileTerrain.City, TileTerrain.Field, TileTerrain.City, TileTerrain.Field,
        new TileFeature("north-city", TileFeatureType.City, new FeatureExit(TileSide.North)),
        new TileFeature("south-city", TileFeatureType.City, new FeatureExit(TileSide.South)),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)));

    // Дорога входит с севера и упирается в город, занимающий южную сторону: такой конец
    // дороги считается закрытым, как и перекрёсток или монастырь.
    public static TileDefinition RoadEndAtCity { get; } = new(
        "sample-road-end-at-city",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.City, TileTerrain.Field,
        new TileFeature("road", TileFeatureType.Road, new FeatureExit(TileSide.North)),
        new TileFeature("city", TileFeatureType.City, new FeatureExit(TileSide.South)),
        new TileFeature("west-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)),
        new TileFeature("east-field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter)));

    // Монастырь с дорогой: дорога входит с юга и заканчивается у монастыря.
    public static TileDefinition MonasteryWithRoad { get; } = new(
        "sample-monastery-with-road",
        TileTerrain.Field, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("monastery", TileFeatureType.Monastery),
        new TileFeature("road", TileFeatureType.Road, new FeatureExit(TileSide.South)),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)));

    public static TileDefinition Monastery { get; } = new(
        "sample-monastery",
        TileTerrain.Field, TileTerrain.Field, TileTerrain.Field, TileTerrain.Field,
        new TileFeature("monastery", TileFeatureType.Monastery),
        new TileFeature("field", TileFeatureType.Field,
            new FeatureExit(TileSide.North, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.North, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.East, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.East, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.South, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.South, EdgeSlot.AfterCenter),
            new FeatureExit(TileSide.West, EdgeSlot.BeforeCenter),
            new FeatureExit(TileSide.West, EdgeSlot.AfterCenter)));
}
