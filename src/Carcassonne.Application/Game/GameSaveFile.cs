using System.Text.Json;
using System.Text.Json.Serialization;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Players;

namespace Carcassonne.Application.Game;

public sealed record BoardSelection(int Rotation, BoardPosition? Cell, FeatureSegmentRef? Segment);
public sealed record LoadedGame(GameSession Session, string[] Colors, BoardSelection Selection);

public sealed class GameSaveFile(string path)
{
    private const int CurrentVersion = 1;
    private readonly string _filePath = Path.GetFullPath(path);
    public bool Exists => File.Exists(_filePath);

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
        var data = new SaveData(
            Version: CurrentVersion,
            Players: [.. setup.Players],
            Colors: [.. colors],
            StartTile: SavedTile.From(setup.StartTile),
            StartPosition: setup.StartPosition,
            Deck: [.. setup.DrawPile.Select(SavedTile.From)],
            Moves: [.. game.Moves],
            Selection: selection);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        string temporary = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(data, Options));
            File.Move(temporary, _filePath, overwrite: true);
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
            string json = await File.ReadAllTextAsync(_filePath);
            var data = JsonSerializer.Deserialize<SaveData>(json, Options);
            if (data is null || data.Version != CurrentVersion)
                throw new InvalidDataException("Неизвестный формат сохранения.");

            return await Task.Run(() => Restore(data)).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException or NullReferenceException or KeyNotFoundException)
        {
            throw new InvalidDataException("Файл сохранения повреждён.", ex);
        }
    }

    private static LoadedGame Restore(SaveData data)
    {
        if (data.Colors.Length != data.Players.Length || data.Colors.Any(string.IsNullOrWhiteSpace) ||
            data.Colors.Distinct().Count() != data.Colors.Length)
            throw new InvalidDataException("В сохранении неверно указаны цвета игроков.");

        var setup = new GameSetup(data.Players, data.Deck.Select(tile => tile.ToTile()),
            data.StartTile.ToTile(), data.StartPosition);
        var session = new GameSession(setup);
        foreach (var move in data.Moves)
        {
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
