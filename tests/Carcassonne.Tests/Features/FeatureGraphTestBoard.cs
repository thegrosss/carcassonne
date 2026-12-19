using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Players;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;
using Carcassonne.Core.Scoring;
using Xunit;

namespace Carcassonne.Tests.Features;

// Вспомогательные данные для тестов связности участков.
internal static class FeatureGraphTestBoard
{
    internal static FeatureScoreResult AssertScore<T>(FeatureScoreResult result) where T : FeatureGroup
    {
        Assert.IsType<T>(result.Feature);
        return result;
    }

    internal static readonly Player First = new("first");
    internal static readonly Player Second = new("second");
    internal static FeatureSegmentRef Road(BoardPosition position, string featureId = "road") => new(position, featureId);
    internal static FeatureSegmentRef City(BoardPosition position, string featureId = "city") => new(position, featureId);
    internal static MeeplePlacement Meeple(Player player, FeatureSegmentRef segment) => new(player.Id, segment);

    internal static GameBoard Graph(params (BoardPosition Position, TileDefinition Tile)[] tiles) =>
        new GameBoard(Create(tiles));

    public static Dictionary<BoardPosition, TileDefinition> Create(params (BoardPosition Position, TileDefinition Tile)[] tiles) =>
        tiles.ToDictionary(entry => entry.Position, entry => entry.Tile);

    public static TileDefinition Rotated(TileDefinition tile, int quarterTurns) =>
        tile.Rotate((quarterTurns % 4) * 90);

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
