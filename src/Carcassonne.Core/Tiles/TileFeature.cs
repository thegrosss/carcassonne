namespace Carcassonne.Core.Tiles;

public enum TileFeatureType
{
    Field, Road, City, Monastery
}

public sealed class TileFeature
{
    public string Id { get; }
    public TileFeatureType Type { get; }
    public IReadOnlyList<FeatureExit> Exits { get; }
    public IReadOnlyList<string> AdjacentCityIds { get; private init; } = [];
    public bool HasPennant { get; }

    public TileFeature(string id, TileFeatureType type, params FeatureExit[] exits)
        : this(id, type, false, exits) { }

    public TileFeature(string id, TileFeatureType type, bool hasPennant, params FeatureExit[] exits)
    {
        if (hasPennant && type != TileFeatureType.City)
            throw new ArgumentException("Герб допустим только у городского участка.");
        Id = id;
        Type = type;
        HasPennant = hasPennant;
        Exits = [.. exits];
    }

    public static TileFeature Field(string id, string[] adjacentCityIds, params FeatureExit[] exits) =>
        new(id, TileFeatureType.Field, exits) { AdjacentCityIds = [.. adjacentCityIds] };

    public TileFeature RotateClockwise()
    {
        FeatureExit[] rotatedExits = [.. Exits.Select(exit => exit with
        {
            Side = (TileSide)(((int)exit.Side + 1) % 4)
        })];
        return new TileFeature(Id, Type, HasPennant, rotatedExits) { AdjacentCityIds = AdjacentCityIds };
    }
}
