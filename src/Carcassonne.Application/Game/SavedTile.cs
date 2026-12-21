using Carcassonne.Core.Tiles;

namespace Carcassonne.Application.Game;

internal sealed record SavedTile(string Id, TileTerrain North, TileTerrain East, TileTerrain South,
    TileTerrain West, SavedFeature[] Features)
{
    public static SavedTile From(TileDefinition tile)
    {
        SavedFeature[] features = [.. tile.Features.Select(feature => new SavedFeature(
            feature.Id, feature.Type, feature.HasPennant, [.. feature.Exits], [.. feature.AdjacentCityIds]))];
        return new SavedTile(tile.Id,
            tile.GetSide(TileSide.North), tile.GetSide(TileSide.East),
            tile.GetSide(TileSide.South), tile.GetSide(TileSide.West), features);
    }

    public TileDefinition ToTile() =>
        new(Id, North, East, South, West, [.. Features.Select(feature => feature.ToFeature())]);
}

internal sealed record SavedFeature(string Id, TileFeatureType Type, bool HasPennant, FeatureExit[] Exits,
    string[] AdjacentCityIds)
{
    public TileFeature ToFeature() => Type == TileFeatureType.Field
        ? TileFeature.Field(Id, AdjacentCityIds, Exits)
        : new TileFeature(Id, Type, HasPennant, Exits);
}
