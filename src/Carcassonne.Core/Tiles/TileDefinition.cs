namespace Carcassonne.Core.Tiles;

public sealed class TileDefinition
{
    private readonly TileTerrain[] _sides;
    public string Id { get; }
    public IReadOnlyList<TileFeature> Features { get; }

    public TileDefinition(string id, TileTerrain north, TileTerrain east, TileTerrain south, TileTerrain west,
        params TileFeature[] features)
    {
        Id = id;
        _sides = [north, east, south, west];
        Features = [.. features];

        // Сохранённая плитка должна однозначно задавать каждый участок и выход.
        if (features.Select(feature => feature.Id).Distinct().Count() != features.Length ||
            features.SelectMany(feature => feature.Exits).GroupBy(exit => exit).Any(group => group.Count() > 1))
            throw new ArgumentException("Повторяющийся участок или выход плитки.");
        foreach (var feature in features)
        {
            if (feature.AdjacentCityIds.Any(id => !features.Any(city => city.Id == id && city.Type == TileFeatureType.City)))
                throw new ArgumentException("У поля указан неизвестный город.");
        }
    }

    public TileTerrain GetSide(TileSide side) => _sides[(int)side];

    public bool CanRotate()
    {
        var rotated = RotateClockwise();
        if (Enum.GetValues<TileSide>().Any(side => GetSide(side) != rotated.GetSide(side)))
            return true;

        foreach (var feature in Features)
        {
            if (!rotated.Features.Any(other => other.Type == feature.Type && other.HasPennant == feature.HasPennant &&
                other.Exits.Count == feature.Exits.Count && feature.Exits.All(other.Exits.Contains)))
                return true;
        }
        return false;
    }

    public TileDefinition Rotate(int angle)
    {
        if (angle % 90 != 0)
            throw new ArgumentException("Поворот плитки задаётся углом, кратным 90 градусам.");

        var tile = this;
        int turns = ((angle / 90) % 4 + 4) % 4;
        for (int i = 0; i < turns; i++)
            tile = tile.RotateClockwise();
        return tile;
    }

    public TileDefinition RotateClockwise() => new(Id,
        GetSide(TileSide.West), GetSide(TileSide.North), GetSide(TileSide.East), GetSide(TileSide.South),
        [.. Features.Select(feature => feature.RotateClockwise())]);
}
