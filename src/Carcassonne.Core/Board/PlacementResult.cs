namespace Carcassonne.Core.Board;

public enum PlacementError
{
    None, Occupied, NoAdjacentTile, SideMismatch,
    NotOnPlacedTile, FeatureOccupied, NoMeeplesAvailable
}

public readonly record struct TilePlacement(BoardPosition Position, int RotationDegrees);

public readonly record struct PlacementResult(PlacementError Error, string? Message)
{
    public bool IsAllowed => Error == PlacementError.None;
}
