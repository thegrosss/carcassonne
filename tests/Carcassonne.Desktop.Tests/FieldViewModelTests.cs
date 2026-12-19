using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
using static Carcassonne.Desktop.Tests.TestScreen;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class FieldViewModelTests
{
    [Fact]
    public void FieldShowsTheTilesAndTheTileOfTheTurn()
    {
        GameSnapshot snapshot = DemoPosition.CreateSession(["Аня", "Боря"]).Snapshot();

        var field = new FieldViewModel(snapshot, _ => { });

        Assert.Same(snapshot.Board, field.Tiles);
        Assert.Same(snapshot.CurrentTile, field.Tile);
        Assert.All(
            BoardGeometry.Sides,
            side => Assert.Equal(
                TileRotation.Rotate(snapshot.CurrentTile!, field.Rotation).GetSide(side),
                field.RotatedTile!.GetSide(side)));
        Assert.NotEmpty(field.Placements);
        Assert.Equal(snapshot.FindLegalPlacements().Count, field.Placements.Count);
        Assert.NotEmpty(field.Cells);
    }

    [Fact]
    public void OnlyLegalCellsEnablePlacement()
    {
        var field = CreateField();

        Assert.Null(field.Selected);
        Assert.False(field.HasSelection);
        Assert.False(field.PlaceTile.CanExecute(null));
        Assert.Equal($"Поворот {field.Rotation}° — выбери клетку", field.PlacementText);

        BoardPosition cell = field.Cells[0];

        field.Select(cell);

        Assert.True(field.HasSelection);
        TilePlacement selected = field.Selected!.Value;
        Assert.Equal(cell, selected.Position);
        Assert.Equal(field.Rotation, selected.RotationDegrees);
        Assert.True(field.PlaceTile.CanExecute(null));
        Assert.Equal(
            $"Клетка ({cell.X}, {cell.Y}), поворот {selected.RotationDegrees}°",
            field.PlacementText);

        field.Select(new BoardPosition(7, 7));
        Assert.Null(field.Selected);
        Assert.False(field.PlaceTile.CanExecute(null));
        Assert.Equal($"Поворот {field.Rotation}° — выбери клетку", field.PlacementText);
    }

    [Fact]
    public void TheStraightRoadTurnsSoTheRoadGoesVertically()
    {
        // К стартовой плитке дорога встаёт только поперёк, но повернуть её к вертикали можно.
        var field = CreateField();

        Assert.Equal(90, field.Rotation);
        Assert.True(field.CanRotate);
        Assert.Equal(3, field.Cells.Count);

        field.Rotate();

        Assert.Equal(180, field.Rotation);
        Assert.Equal(TileTerrain.Road, field.RotatedTile!.GetSide(TileSide.North));
        Assert.Equal(TileTerrain.Road, field.RotatedTile.GetSide(TileSide.South));
        Assert.Empty(field.Cells);
        Assert.Equal("Поворот 180° — некуда поставить", field.PlacementText);

        field.Rotate();

        Assert.Equal(270, field.Rotation);
        Assert.Equal(3, field.Cells.Count);
    }

    [Fact]
    public void ATileThatLooksTheSameAllRoundHasNothingToRotate()
    {
        // Монастырь с полями со всех сторон как ни крути — рисунок один и тот же.
        var field = CreateField(SampleTiles.Monastery);

        Assert.False(field.CanRotate);
        Assert.False(field.RotateTile.CanExecute(null));
        Assert.Single(field.Cells);
        Assert.Equal("Выбери клетку", field.PlacementText);

        field.Rotate();

        Assert.Equal(0, field.Rotation);
    }

    [Fact]
    public void RotatingUpdatesThePreviewAndLegalCells()
    {
        var field = CreateField(SampleTiles.CurvedRoad);
        var originalCells = field.Cells.ToArray();
        Assert.NotEmpty(originalCells);
        Assert.True(field.CanRotate);

        foreach (int angle in new[] { 0, 90, 180, 270 })
        {
            Assert.Equal(angle, field.Rotation);
            var expected = TileRotation.Rotate(field.Tile!, angle);
            Assert.All(BoardGeometry.Sides, side => Assert.Equal(expected.GetSide(side), field.RotatedTile!.GetSide(side)));
            Assert.Equal(field.Placements.Where(p => p.RotationDegrees == angle).Select(p => p.Position), field.Cells);
            if (angle == 90)
            {
                Assert.NotEqual(originalCells, field.Cells.ToArray());
                Assert.Equal("Поворот 90° — выбери клетку", field.PlacementText);
            }
            field.Rotate();
        }
        Assert.Equal(0, field.Rotation);
    }

    [Fact]
    public void SelectionDropsWhenTheNewRotationDoesNotFitTheCell()
    {
        var field = CreateField(SampleTiles.CurvedRoad);
        BoardPosition cell = field.Cells[0];
        field.Select(cell);
        Assert.True(field.HasSelection);
        bool dropped = false;

        // Выбор либо остаётся на той же клетке, либо снимается: подменить клетку поворот не может.
        for (int step = 0; step < 4; step++)
        {
            field.Rotate();
            if (field.HasSelection)
                Assert.Equal(cell, field.Selected!.Value.Position);
            else
                dropped = true;
        }

        Assert.True(dropped, "ни один поворот не снял выбор");
    }

    [Fact]
    public void TheChosenRotationIsTheOneThatLandsOnTheBoard()
    {
        var screen = CreateScreen(out GameSession session, SampleTiles.CurvedRoad);
        TileDefinition tile = screen.Field.Tile!;

        screen.Field.Rotate();
        screen.Field.Select(screen.Field.Cells[0]);
        TilePlacement selected = screen.Field.Selected!.Value;
        screen.Field.PlaceTile.Execute(null);

        GameSnapshot after = session.Snapshot();
        TileDefinition expected = TileRotation.Rotate(tile, selected.RotationDegrees);
        TileDefinition placed = after.Board[selected.Position];

        Assert.Equal(90, selected.RotationDegrees);
        Assert.Equal(TurnPhase.PlaceMeeple, after.Phase);
        Assert.Equal(selected.Position, after.PlacedTilePosition);
        Assert.All(
            BoardGeometry.Sides,
            side => Assert.Equal(expected.GetSide(side), placed.GetSide(side)));
    }

    [Fact]
    public void AfterThePlacementTheScreenShowsTheMeepleStep()
    {
        var screen = CreateScreen(out GameSession session, SampleTiles.CurvedRoad);
        Assert.Empty(screen.Field.AvailableSegments);
        Assert.Null(screen.Field.SelectedSegment);
        BoardPosition cell = screen.Field.Cells[0];
        screen.Field.Select(cell);
        int refreshed = 0;
        screen.Refreshed += () => refreshed++;

        screen.Field.PlaceTile.Execute(null);

        Assert.Equal(1, refreshed);
        Assert.Equal(2, screen.Panel.PhaseNumber);
        Assert.Null(screen.Field.Tile);
        Assert.Empty(screen.Field.Placements);
        Assert.Empty(screen.Field.Cells);
        Assert.Equal(3, screen.Field.AvailableSegments.Count);
        Assert.Null(screen.Field.Selected);
        Assert.Same(session.Snapshot().Board[cell], screen.Field.RotatedTile);
        Assert.Equal("Выбери участок на плите", screen.Field.PlacementText);
    }

    [Fact]
    public void ThePlayerCanSelectAndClearAnAvailableSegment()
    {
        var screen = CreateScreen(out _, SampleTiles.CurvedRoad);
        screen.Field.Select(screen.Field.Cells[0]);
        screen.Field.PlaceTile.Execute(null);
        FieldViewModel field = screen.Field;
        FeatureSegmentRef road = field.AvailableSegments.Single(segment => segment.FeatureId == "road");

        field.Select(new FeatureSegmentRef(new BoardPosition(0, 0), "city"));
        Assert.Null(field.SelectedSegment);
        Assert.Equal("Выбери участок на плите", field.PlacementText);

        field.Select(road);

        Assert.Equal(road, field.SelectedSegment);
        Assert.True(field.HasSelectedSegment);
        Assert.Equal("Фигурка: дорога", field.PlacementText);
        field.Select(field.PlacedCell!.Value);
        Assert.Null(field.SelectedSegment);
        Assert.False(field.HasSelectedSegment);
    }

    private static FieldViewModel CreateField() =>
        new(DemoPosition.CreateSession(["Аня", "Боря"]).Snapshot(), _ => { });

    private static FieldViewModel CreateField(params TileDefinition[] drawPile) =>
        new(GameState.Start(GameSetup.CreateDemo(["Аня", "Боря"], drawPile)).CaptureSnapshot(), _ => { });
}
