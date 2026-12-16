using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;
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
    public void NothingIsSelectedUntilThePlayerPicksACell()
    {
        var field = CreateField();

        Assert.Null(field.Selected);
        Assert.False(field.HasSelection);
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
    public void RotatingTheTileMovesTheCellsItFits()
    {
        var field = CreateField(SampleTiles.CurvedRoad);
        BoardPosition[] before = [.. field.Cells];
        Assert.NotEmpty(before);

        field.Rotate();

        Assert.True(field.CanRotate);
        Assert.Equal(90, field.Rotation);
        Assert.NotEqual(before, field.Cells.ToArray());
        Assert.All(field.Cells, cell => Assert.Contains(field.Placements, placement =>
            placement.Position == cell && placement.RotationDegrees == field.Rotation));
    }

    [Fact]
    public void RotationTurnsTheTileByNinetyDegrees()
    {
        var field = CreateField(SampleTiles.CurvedRoad);
        var angles = new List<int> { field.Rotation };

        for (int step = 0; step < 3; step++)
        {
            field.Rotate();
            angles.Add(field.Rotation);
        }

        Assert.Equal(new[] { 0, 90, 180, 270 }, angles);

        field.Rotate();
        Assert.Equal(0, field.Rotation);
    }

    [Fact]
    public void TheRotatedTileIsShownBeforeThePlacement()
    {
        var field = CreateField(SampleTiles.CurvedRoad);
        TileDefinition tile = field.Tile!;
        Assert.Equal(0, field.Rotation);

        field.Rotate();

        Assert.Equal("Поворот 90° — выбери клетку", field.PlacementText);
        Assert.All(
            BoardGeometry.Sides,
            side => Assert.Equal(
                TileRotation.Rotate(tile, 90).GetSide(side),
                field.RotatedTile!.GetSide(side)));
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
    public void SelectingALegalCellOffersThePlacement()
    {
        var field = CreateField();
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
    }

    [Fact]
    public void SelectingACellThatDoesNotFitClearsTheChoice()
    {
        var field = CreateField();
        field.Select(field.Cells[0]);

        field.Select(new BoardPosition(7, 7));

        Assert.Null(field.Selected);
        Assert.False(field.PlaceTile.CanExecute(null));
        Assert.Equal($"Поворот {field.Rotation}° — выбери клетку", field.PlacementText);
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
        Assert.Null(screen.Field.Selected);
        Assert.Same(session.Snapshot().Board[cell], screen.Field.RotatedTile);
        Assert.Equal("Выбери участок на плите", screen.Field.PlacementText);
    }

    [Fact]
    public void AfterThePlacementTheFieldOffersTheSegmentsForTheMeeple()
    {
        FieldViewModel field = FieldAfterPlacement(SampleTiles.CurvedRoad);

        Assert.Equal(3, field.AvailableSegments.Count);
        Assert.Empty(field.Cells);
        Assert.Equal("Выбери участок на плите", field.PlacementText);
    }

    [Fact]
    public void BeforeThePlacementThereIsNothingToPutAMeepleOn()
    {
        var field = CreateField(SampleTiles.CurvedRoad);

        Assert.Empty(field.AvailableSegments);
        Assert.Null(field.SelectedSegment);
    }

    [Fact]
    public void ChoosingASegmentShowsWhereTheMeepleGoes()
    {
        FieldViewModel field = FieldAfterPlacement(SampleTiles.CurvedRoad);
        FeatureSegmentRef road = field.AvailableSegments.Single(segment => segment.FeatureId == "road");

        field.Select(road);

        Assert.Equal(road, field.SelectedSegment);
        Assert.True(field.HasSelectedSegment);
        Assert.Equal("Фигурка: дорога", field.PlacementText);
    }

    [Fact]
    public void SelectingACellDropsTheChosenSegment()
    {
        FieldViewModel field = FieldAfterPlacement(SampleTiles.CurvedRoad);
        field.Select(field.AvailableSegments[0]);

        field.Select(field.PlacedCell!.Value);

        Assert.Null(field.SelectedSegment);
        Assert.False(field.HasSelectedSegment);
    }

    [Fact]
    public void SegmentsThatCannotTakeAMeepleAreNotSelectable()
    {
        FieldViewModel field = FieldAfterPlacement(SampleTiles.CurvedRoad);

        field.Select(new FeatureSegmentRef(new BoardPosition(0, 0), "city"));

        Assert.Null(field.SelectedSegment);
        Assert.Equal("Выбери участок на плите", field.PlacementText);
    }

    private static FieldViewModel FieldAfterPlacement(params TileDefinition[] drawPile)
    {
        var screen = CreateScreen(out _, drawPile);
        screen.Field.Select(screen.Field.Cells[0]);
        screen.Field.PlaceTile.Execute(null);
        return screen.Field;
    }

    private static FieldViewModel CreateField() =>
        new(DemoPosition.CreateSession(["Аня", "Боря"]).Snapshot(), _ => { });

    private static FieldViewModel CreateField(params TileDefinition[] drawPile) =>
        new(GameState.Start(GameSetup.CreateDemo(["Аня", "Боря"], drawPile)).CaptureSnapshot(), _ => { });

    private static GameScreenViewModel CreateScreen(out GameSession session, params TileDefinition[] drawPile)
    {
        string[] names = ["Аня", "Боря"];
        session = drawPile.Length == 0
            ? DemoPosition.CreateSession(names)
            : new GameSession(GameState.Start(GameSetup.CreateDemo(names, drawPile)));
        GameRosterEntry[] roster =
        [
            .. names.Select((name, index) => new GameRosterEntry(index + 1, name, PlayerPalette.All[index]))
        ];

        return new GameScreenViewModel(roster, session, () => { }, searchInBackground: false);
    }
}
