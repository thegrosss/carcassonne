using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Tests.Features;

// Вспомогательные данные для тестов связности участков.
internal static class FeatureGraphTestBoard
{
    public static Dictionary<BoardPosition, TileDefinition> Create(
        params (BoardPosition Position, TileDefinition Tile)[] tiles)
    {
        var board = new Dictionary<BoardPosition, TileDefinition>(tiles.Length);
        foreach (var (position, tile) in tiles)
            board.Add(position, tile);

        return board;
    }

    public static TileDefinition Rotated(TileDefinition tile, int quarterTurns)
    {
        TileDefinition rotated = tile;
        int turns = ((quarterTurns % 4) + 4) % 4;

        for (int i = 0; i < turns; i++)
            rotated = rotated.RotateClockwise();

        return rotated;
    }

    // Синтетическая плитка с двумя дорожными тупиками: схема их не соединяет,
    // поэтому участки должны остаться разными объектами.
    public static TileDefinition TwoRoadEnds { get; } = new(
        "test-two-road-ends",
        TileTerrain.Road, TileTerrain.Field, TileTerrain.Road, TileTerrain.Field,
        new TileFeature("road-north", TileFeatureType.Road, new FeatureExit(TileSide.North)),
        new TileFeature("road-south", TileFeatureType.Road, new FeatureExit(TileSide.South)),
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
