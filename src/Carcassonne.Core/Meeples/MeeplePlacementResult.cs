namespace Carcassonne.Core.Meeples;

public enum MeeplePlacementError
{
    None,
    NotOnPlacedTile,
    FeatureOccupied,
    NoMeeplesAvailable
}

public readonly record struct MeeplePlacementResult(MeeplePlacementError Error, string? Message)
{
    public bool IsAllowed => Error == MeeplePlacementError.None;
}
