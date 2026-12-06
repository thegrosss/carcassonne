namespace Carcassonne.Core.Tiles;

public enum TileFeatureType
{
    Field,
    Road,
    City,
    Monastery
}

public sealed class TileFeature
{
    // Идентификатор участка уникален в пределах одной плитки.
    public string Id { get; }
    public TileFeatureType Type { get; }
    public IReadOnlyList<FeatureExit> Exits { get; }

    // Герб (щит) приносит городу дополнительные очки; у других участков его не бывает.
    public bool HasPennant { get; }

    public TileFeature(string id, TileFeatureType type, params FeatureExit[] exits)
        : this(id, type, false, exits)
    {
    }

    public TileFeature(string id, TileFeatureType type, bool hasPennant, params FeatureExit[] exits)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(exits);

        if (hasPennant && type != TileFeatureType.City)
            throw new ArgumentException("Герб допустим только у городского участка.", nameof(hasPennant));

        Id = id;
        Type = type;
        HasPennant = hasPennant;
        Exits = Array.AsReadOnly(exits.ToArray());
    }
}