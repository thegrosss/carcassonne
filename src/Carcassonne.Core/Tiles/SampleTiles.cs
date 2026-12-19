using static Carcassonne.Core.Tiles.TileSide;

namespace Carcassonne.Core.Tiles;

public static class SampleTiles
{
    private static FeatureExit Center(TileSide side) => new(side);
    private static FeatureExit Before(TileSide side) => new(side, EdgeSlot.BeforeCenter);
    private static FeatureExit After(TileSide side) => new(side, EdgeSlot.AfterCenter);

    private static TileFeature SurroundingField() => new("field", TileFeatureType.Field,
        Before(North), After(North), Before(East), After(East),
        Before(South), After(South), Before(West), After(West));

    // Стартовая плитка базовой игры (обозначение CRFR): город занимает всю северную сторону,
    // прямая дорога разделяет поле у городских стен и южное поле.
    // Она выкладывается в центр поля до начала партии, поэтому в колоду не входит.
    public static TileDefinition StartingTile { get; } = new(
        "sample-starting-tile",
        TileTerrain.City, TileTerrain.Road, TileTerrain.Field, TileTerrain.Road,
        new TileFeature("city", TileFeatureType.City, Center(North)),
        new TileFeature("road", TileFeatureType.Road,
            Center(West), Center(East)),
        TileFeature.Field("north-field", ["city"],
            Before(East), After(West)),
        new TileFeature("field", TileFeatureType.Field,
            After(East), Before(West),
            Before(South), After(South)));

    public static TileDefinition StraightRoad { get; } = new(
        "sample-straight-road",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("road", TileFeatureType.Road,
            Center(North), Center(South)),
        new TileFeature("west-field", TileFeatureType.Field,
            Before(North), After(South),
            Before(West), After(West)),
        new TileFeature("east-field", TileFeatureType.Field,
            After(North), Before(East),
            After(East), Before(South)));

    public static TileDefinition RoadEnd { get; } = new(
        "sample-road-end",
        TileTerrain.Field, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("road", TileFeatureType.Road, Center(South)),
        SurroundingField());

    // Дорога поворачивает: входит с севера, выходит на запад.
    public static TileDefinition CurvedRoad { get; } = new(
        "sample-curved-road",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.Field, TileTerrain.Road,
        new TileFeature("road", TileFeatureType.Road,
            Center(North), Center(West)),
        new TileFeature("north-west-field", TileFeatureType.Field,
            Before(North), After(West)),
        new TileFeature("outer-field", TileFeatureType.Field,
            After(North), Before(East),
            After(East), Before(South),
            After(South), Before(West)));

    // Перекрёсток: четыре дороги сходятся в центре и считаются четырьмя разными дорогами,
    // поле разделено на четыре независимых участка.
    public static TileDefinition Crossroads { get; } = new(
        "sample-crossroads",
        TileTerrain.Road, TileTerrain.Road, TileTerrain.Road, TileTerrain.Road,
        new TileFeature("road-north", TileFeatureType.Road, Center(North)),
        new TileFeature("road-east", TileFeatureType.Road, Center(East)),
        new TileFeature("road-south", TileFeatureType.Road, Center(South)),
        new TileFeature("road-west", TileFeatureType.Road, Center(West)),
        new TileFeature("north-east-field", TileFeatureType.Field,
            After(North), Before(East)),
        new TileFeature("north-west-field", TileFeatureType.Field,
            Before(North), After(West)),
        new TileFeature("south-west-field", TileFeatureType.Field,
            After(South), Before(West)),
        new TileFeature("south-east-field", TileFeatureType.Field,
            Before(South), After(East)));

    public static TileDefinition CityEnd { get; } = MakeCityEnd("sample-city-end", false);
    public static TileDefinition CityEndWithPennant { get; } = MakeCityEnd("sample-city-end-with-pennant", true);

    private static TileDefinition MakeCityEnd(string id, bool hasPennant) => new(
        id, TileTerrain.City, TileTerrain.Field, TileTerrain.Field, TileTerrain.Field,
        new TileFeature("city", TileFeatureType.City, hasPennant, Center(North)),
        TileFeature.Field("field", ["city"], Before(East), After(East),
            Before(South), After(South), Before(West), After(West)));

    // Город проходит через плитку с севера на юг одним участком; поле разделено на западное и восточное.
    public static TileDefinition CityAcross { get; } = new(
        "sample-city-across",
        TileTerrain.City, TileTerrain.Field, TileTerrain.City, TileTerrain.Field,
        new TileFeature("city", TileFeatureType.City,
            Center(North), Center(South)),
        TileFeature.Field("west-field", ["city"],
            Before(West), After(West)),
        TileFeature.Field("east-field", ["city"],
            Before(East), After(East)));

    public static TileDefinition SplitCities { get; } = new(
        "sample-split-cities",
        TileTerrain.City, TileTerrain.Field, TileTerrain.City, TileTerrain.Field,
        new TileFeature("north-city", TileFeatureType.City, Center(North)),
        new TileFeature("south-city", TileFeatureType.City, Center(South)),
        TileFeature.Field("field", ["north-city", "south-city"],
            Before(East), After(East),
            Before(West), After(West)));

    // Дорога входит с севера и упирается в город, занимающий южную сторону: такой конец
    // дороги считается закрытым, как и перекрёсток или монастырь.
    public static TileDefinition RoadEndAtCity { get; } = new(
        "sample-road-end-at-city",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.City, TileTerrain.Field,
        new TileFeature("road", TileFeatureType.Road, Center(North)),
        new TileFeature("city", TileFeatureType.City, Center(South)),
        TileFeature.Field("west-field", ["city"],
            Before(North), Before(West),
            After(West)),
        TileFeature.Field("east-field", ["city"],
            After(North), Before(East),
            After(East)));

    // Монастырь с дорогой: дорога входит с юга и заканчивается у монастыря.
    public static TileDefinition MonasteryWithRoad { get; } = new(
        "sample-monastery-with-road",
        TileTerrain.Field, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("monastery", TileFeatureType.Monastery),
        new TileFeature("road", TileFeatureType.Road, Center(South)),
        SurroundingField());

    public static TileDefinition Monastery { get; } = new(
        "sample-monastery",
        TileTerrain.Field, TileTerrain.Field, TileTerrain.Field, TileTerrain.Field,
        new TileFeature("monastery", TileFeatureType.Monastery),
        SurroundingField());
}
