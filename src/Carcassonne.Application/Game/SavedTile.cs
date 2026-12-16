using Carcassonne.Core.Tiles;

namespace Carcassonne.Application.Game;

internal sealed record SavedTile(string Id, TileTerrain North, TileTerrain East, TileTerrain South,
    TileTerrain West, SavedFeature[] Features)
{
    public static SavedTile From(TileDefinition tile) =>
        new(tile.Id, tile.GetSide(TileSide.North), tile.GetSide(TileSide.East), tile.GetSide(TileSide.South),
            tile.GetSide(TileSide.West), tile.Features.Select(feature => new SavedFeature(feature.Id,
                feature.Type, feature.HasPennant, feature.Exits.ToArray(), feature.AdjacentCityIds.ToArray())).ToArray());

    public static TileDefinition ToTile(SavedTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return new TileDefinition(tile.Id, tile.North, tile.East, tile.South, tile.West,
            tile.Features.Select(SavedFeature.ToFeature).ToArray());
    }
}

internal sealed record SavedFeature(string Id, TileFeatureType Type, bool HasPennant, FeatureExit[] Exits,
    string[] AdjacentCityIds)
{
    public static TileFeature ToFeature(SavedFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        return feature.Type == TileFeatureType.Field
            ? TileFeature.Field(feature.Id, feature.AdjacentCityIds, feature.Exits)
            : new TileFeature(feature.Id, feature.Type, feature.HasPennant, feature.Exits);
    }
}
