using System.Text.Json;
using System.Text.Json.Serialization;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Application.Game;

public sealed record BoardSelection(int Rotation, BoardPosition? Cell, FeatureSegmentRef? Segment);
public sealed record LoadedGame(GameSession Session, string[] Colors, BoardSelection Selection);

public sealed class GameSaveFile(string path)
{
    private const int CurrentVersion = 1;
    private readonly string filePath = Path.GetFullPath(path);
    public bool Exists => File.Exists(filePath);

    private static readonly JsonSerializerOptions Options = new()
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private sealed record SaveData(int Version, Player[] Players, string[] Colors, SavedTile StartTile,
        BoardPosition StartPosition, SavedTile[] Deck, GameMove[] Moves, BoardSelection Selection);

    public async Task SaveAsync(GameState game, string[] colors, BoardSelection selection)
    {
        var setup = game.Setup;
        var data = new SaveData(CurrentVersion, setup.Players.ToArray(), colors.ToArray(), SavedTile.From(setup.StartTile),
            setup.StartPosition, setup.DrawPile.Select(SavedTile.From).ToArray(), game.Moves.ToArray(), selection);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        string temporary = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, data, Options).ConfigureAwait(false);
            }

            File.Move(temporary, filePath, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public async Task<LoadedGame> LoadAsync()
    {
        try
        {
            await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 4096, useAsync: true);
            var data = await JsonSerializer.DeserializeAsync<SaveData>(stream, Options).ConfigureAwait(false);
            if (data is null || data.Version != CurrentVersion)
                throw new InvalidDataException("Неизвестный формат сохранения.");

            return await Task.Run(() => Restore(data)).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            throw new InvalidDataException("Файл сохранения повреждён.", ex);
        }
    }

    private static LoadedGame Restore(SaveData data)
    {
        if (data.Colors.Length != data.Players.Length || data.Colors.Any(string.IsNullOrWhiteSpace) ||
            data.Colors.Distinct().Count() != data.Colors.Length)
            throw new InvalidDataException("В сохранении неверно указаны цвета игроков.");

        var setup = new GameSetup(data.Players, data.Deck.Select(SavedTile.ToTile),
            SavedTile.ToTile(data.StartTile), data.StartPosition);
        var session = new GameSession(setup);
        foreach (var move in data.Moves)
        {
            ArgumentNullException.ThrowIfNull(move);
            GameActionResult result = move.Kind switch
            {
                MoveKind.PlaceTile when move.Tile is { } tile => session.PlaceTile(tile),
                MoveKind.DiscardTile => session.DiscardTile(),
                MoveKind.PlaceMeeple when session.State.PlacedTilePosition is { } cell && move.FeatureId is { } id =>
                    session.PlaceMeeple(new FeatureSegmentRef(cell, id)),
                MoveKind.SkipMeeple => session.SkipMeeple(),
                MoveKind.PassTurn => session.PassTurn(),
                _ => throw new InvalidDataException("В сохранении есть неизвестный ход.")
            };
            if (!result.IsSuccess)
                throw new InvalidDataException($"Ход из сохранения недопустим. {result.Error}");
        }
        return new LoadedGame(session, data.Colors, data.Selection);
    }
}
