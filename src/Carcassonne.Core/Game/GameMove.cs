using Carcassonne.Core.Board;

namespace Carcassonne.Core.Game;

public enum MoveKind
{
    PlaceTile,
    DiscardTile,
    PlaceMeeple,
    SkipMeeple,
    PassTurn
}

public sealed record GameMove(MoveKind Kind, TilePlacement? Tile = null, string? FeatureId = null);
