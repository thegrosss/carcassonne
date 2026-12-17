using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Board;

public static class TilePlacementValidator
{
    // Плитка передаётся в той ориентации, в которой игрок хочет её поставить.
    public static TilePlacementResult Validate(
        IReadOnlyDictionary<BoardPosition, TileDefinition> board,
        BoardPosition position,
        TileDefinition tile)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(tile);

        if (board.ContainsKey(position))
            return new(TilePlacementError.Occupied, "Эта клетка уже занята.");

        bool hasNeighbor = false;

        foreach (TileSide side in BoardGeometry.Sides)
        {
            if (!BoardGeometry.TryGetNeighbor(position, side, out BoardPosition neighborPosition) ||
                !board.TryGetValue(neighborPosition, out TileDefinition? neighbor))
                continue;

            hasNeighbor = true;
            if (tile.GetSide(side) != neighbor.GetSide(BoardGeometry.Opposite(side)))
                return new(TilePlacementError.SideMismatch,
                    $"Сторона не совпадает с плиткой в клетке ({neighborPosition.X}, {neighborPosition.Y}).");
        }

        if (!hasNeighbor)
            return new(TilePlacementError.NoAdjacentTile, "Плитка должна касаться соседней плитки стороной.");

        return new(TilePlacementError.None, null);
    }

    public static IReadOnlyList<TilePlacement> FindLegalPlacements(
        IReadOnlyDictionary<BoardPosition, TileDefinition> board,
        TileDefinition tile)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(tile);

        var candidates = new HashSet<BoardPosition>();
        foreach (BoardPosition occupiedPosition in board.Keys)
        {
            foreach (TileSide side in BoardGeometry.Sides)
            {
                if (BoardGeometry.TryGetNeighbor(occupiedPosition, side, out BoardPosition candidate) &&
                    !board.ContainsKey(candidate))
                    candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0)
            return [];

        var placements = new List<TilePlacement>();
        TileDefinition rotatedTile = tile;
        for (int degrees = 0; degrees < 360; degrees += 90)
        {
            if (degrees > 0)
                rotatedTile = rotatedTile.RotateClockwise();

            foreach (BoardPosition candidate in candidates)
            {
                if (Validate(board, candidate, rotatedTile).IsAllowed)
                    placements.Add(new TilePlacement(candidate, degrees));
            }
        }

        return placements.AsReadOnly();
    }
}
