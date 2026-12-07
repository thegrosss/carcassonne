namespace Carcassonne.Core.Tiles;

/// <summary>
/// Поворот плитки на угол, кратный 90 градусам. Поворот идёт по часовой стрелке и не меняет
/// исходное описание: <see cref="TileDefinition.RotateClockwise"/> каждый раз возвращает новое.
/// </summary>
public static class TileRotation
{
    /// <summary>Поворачивает плитку на заданный угол по часовой стрелке.</summary>
    /// <exception cref="ArgumentNullException">Плитка не передана.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Угол не кратен 90 градусам.</exception>
    public static TileDefinition Rotate(TileDefinition tile, int rotationDegrees)
    {
        ArgumentNullException.ThrowIfNull(tile);

        if (rotationDegrees % 90 != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rotationDegrees),
                rotationDegrees,
                "Поворот задаётся числом градусов, кратным 90.");
        }

        TileDefinition rotated = tile;
        int quarterTurns = ((rotationDegrees / 90) % 4 + 4) % 4;

        for (int i = 0; i < quarterTurns; i++)
            rotated = rotated.RotateClockwise();

        return rotated;
    }
}
