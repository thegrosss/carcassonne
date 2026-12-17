using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class BoardViewTests
{
    [Fact]
    public Task SampleBoardShowsFourTilesAtTheirBoardCoordinates() => RunOnStaThread(() =>
    {
        var view = CreateSampleBoard();
        var canvas = Assert.IsType<Canvas>(view.Content);

        var tiles = canvas.Children.OfType<Grid>()
            .OrderBy(Canvas.GetLeft)
            .ThenBy(Canvas.GetTop)
            .Select(tile => (Canvas.GetLeft(tile), Canvas.GetTop(tile)))
            .ToArray();

        Assert.Equal(new[]
        {
            (0d, 96d), (96d, 0d), (96d, 96d), (192d, 96d)
        }, tiles);
        // Клетки не подписаны: место плитки видно по самому полю, а не по тексту.
        Assert.All(canvas.Children.OfType<Grid>(), tile => Assert.Empty(tile.Children.OfType<TextBlock>()));
        Assert.Equal(288, canvas.Width);
        Assert.Equal(192, canvas.Height);
    });

    [Theory]
    [InlineData(0, TileSide.South)]
    [InlineData(90, TileSide.West)]
    [InlineData(180, TileSide.North)]
    [InlineData(270, TileSide.East)]
    public Task DrawsTheRoadOnTheRotatedSide(int angle, TileSide expectedSide) => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = TileRotation.Rotate(SampleTiles.RoadEnd, angle)
        });
        view.Measure(new Size(96, 96));
        view.Arrange(new Rect(0, 0, 96, 96));
        view.UpdateLayout();

        var image = new RenderTargetBitmap(96, 96, 96, 96, PixelFormats.Pbgra32);
        image.Render(view);

        foreach (TileSide side in BoardGeometry.Sides)
        {
            Color actual = ReadPixel(image, EdgeSample(side));
            Color expected = side == expectedSide ? Colors.Wheat : Colors.DarkSeaGreen;
            Assert.Equal(expected, actual);
        }
    });

    [Fact]
    public Task ShowingAnEmptyBoardClearsThePreviousTiles() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile
        });
        view.ShowPlacements(TileRotation.Rotate(SampleTiles.RoadEnd, 270), [new(-1, 0)]);
        Canvas canvas = ArrangeBoard(view);
        view.PreviewPlacementAt(canvas.TranslatePoint(new Point(-48, 48), view));

        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>());
        view.PreviewPlacementAt(canvas.TranslatePoint(new Point(-48, 48), view));

        Assert.Empty(canvas.Children);
        Assert.Equal(0, canvas.Width);
        Assert.Equal(0, canvas.Height);
    });

    [Theory]
    [InlineData(48, 48, -1, -1)]
    [InlineData(-1, 142, -2, 0)]
    [InlineData(143, -1, 0, -2)]
    [InlineData(240, 240, 1, 1)]
    public Task SelectsTheCellAfterZoomAndPan(int localX, int localY, int expectedX, int expectedY) => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(-1, -1)] = SampleTiles.StartingTile,
            [new(1, 1)] = SampleTiles.StraightRoad
        });
        Canvas canvas = ArrangeBoard(view);
        Point local = new(localX, localY);
        Point before = canvas.TranslatePoint(local, view);
        Point cursor = new(330, 200);
        Vector pan = new(155, -86);
        BoardPosition? selected = null;
        view.CellSelected += position => selected = position;

        view.ZoomAt(cursor, 120);
        view.Pan(pan);
        Point click = cursor + (before - cursor) * 1.2 + pan;
        view.SelectCellAt(click);

        Point after = canvas.TranslatePoint(local, view);
        Assert.Equal(click.X, after.X, 7);
        Assert.Equal(click.Y, after.Y, 7);
        Assert.Equal(new BoardPosition(expectedX, expectedY), selected);
    });

    [Theory]
    [InlineData(120, 1.2)]
    [InlineData(-120, 0.8333333333333334)]
    [InlineData(2400, 3)]
    [InlineData(-2400, 0.5)]
    public Task ZoomKeepsThePointUnderTheCursorFixed(int wheelDelta, double expectedScale) => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile
        });
        Canvas canvas = ArrangeBoard(view);
        view.Pan(new Vector(-39, 68));
        Point cursor = new(323, 289);
        Point before = view.TranslatePoint(cursor, canvas);

        view.ZoomAt(cursor, wheelDelta);

        Point after = view.TranslatePoint(cursor, canvas);
        Point left = canvas.TranslatePoint(new Point(0, 0), view);
        Point right = canvas.TranslatePoint(new Point(96, 0), view);
        Assert.Equal(expectedScale * 96, right.X - left.X, 7);
        Assert.Equal(before.X, after.X, 7);
        Assert.Equal(before.Y, after.Y, 7);
    });

    [Fact]
    public Task LeftClickAfterMouseWheelSelectsTheCellUnderTheCursor() => RunOnStaThread(() =>
    {
        var (window, view) = CreateSampleWindow();
        Canvas canvas = ArrangeBoard(view);
        Point tileCenter = canvas.TranslatePoint(new Point(48, 144), view);
        view.Pan(Mouse.GetPosition(view) - tileCenter);
        BoardPosition? selected = null;
        view.CellSelected += position => selected = position;

        var wheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = Mouse.MouseWheelEvent };
        var click = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent };
        view.RaiseEvent(wheel);
        view.RaiseEvent(click);

        Assert.True(wheel.Handled);
        Assert.True(click.Handled);
        Assert.Equal(new BoardPosition(-1, 0), selected);
        window.Close();
    });

    [Fact]
    public Task SampleBoardHighlightsOnlyTheSuppliedCells() => RunOnStaThread(() =>
    {
        var view = CreateSampleBoard();
        Canvas canvas = ArrangeBoard(view);
        RenderTargetBitmap image = RenderBoard(view);

        var highlights = canvas.Children.OfType<Border>().OrderBy(Canvas.GetLeft).ToArray();
        Assert.Equal(new[] { (-96d, 96d), (96d, -96d), (192d, 192d), (288d, 96d) },
            highlights.Select(highlight => (Canvas.GetLeft(highlight), Canvas.GetTop(highlight))));

        foreach (Border highlight in highlights)
        {
            Point center = highlight.TranslatePoint(new Point(48, 48), view);
            Assert.Equal(Colors.LightCyan, ReadPixel(image, center));
            Assert.Null(highlight.Child);
        }

        var background = Assert.IsType<SolidColorBrush>(view.Background);
        Assert.Equal(background.Color, ReadPixel(image, canvas.TranslatePoint(new Point(-48, 48), view)));
    });

    [Theory]
    [InlineData(0, TileSide.South)]
    [InlineData(90, TileSide.West)]
    [InlineData(180, TileSide.North)]
    [InlineData(270, TileSide.East)]
    public Task PreviewsTheSuppliedRotationAfterZoomAndPan(int angle, TileSide expectedSide) => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [new(0, 0)] = SampleTiles.StartingTile });
        view.ShowPlacements(TileRotation.Rotate(SampleTiles.RoadEnd, angle), [new(-1, 0), new(0, 1)]);
        Canvas canvas = ArrangeBoard(view);
        view.ZoomAt(new Point(330, 200), 120);
        view.Pan(new Vector(61, -32));

        view.PreviewPlacementAt(canvas.TranslatePoint(new Point(-48, 48), view));

        var highlights = canvas.Children.OfType<Border>().OrderBy(Canvas.GetLeft).ToArray();
        Assert.Equal(2, highlights.Length);
        var preview = Assert.IsType<Grid>(highlights[0].Child);
        Assert.Equal((-96d, 0d), (Canvas.GetLeft(highlights[0]), Canvas.GetTop(highlights[0])));
        Assert.Null(highlights[1].Child);

        RenderTargetBitmap image = RenderBoard(view);
        Color roadPixel = ReadPixel(image, preview.TranslatePoint(EdgeSample(expectedSide, preview.ActualWidth), view));
        Assert.InRange(roadPixel.R, 234, 245);
        foreach (TileSide side in BoardGeometry.Sides.Where(side => side != expectedSide))
        {
            Color pixel = ReadPixel(image, preview.TranslatePoint(EdgeSample(side, preview.ActualWidth), view));
            Assert.True(roadPixel.R > pixel.R + 25);
        }

        view.PreviewPlacementAt(canvas.TranslatePoint(new Point(48, 144), view));
        Assert.Null(highlights[0].Child);
        Assert.IsType<Grid>(highlights[1].Child);

        view.PreviewPlacementAt(canvas.TranslatePoint(new Point(48, 48), view));
        Assert.Null(highlights[1].Child);
    });

    [Fact]
    public Task MouseMoveShowsThePreviewAndMouseLeaveHidesIt() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [new(0, 0)] = SampleTiles.StartingTile });
        view.ShowPlacements(TileRotation.Rotate(SampleTiles.RoadEnd, 270), [new(-1, 0)]);
        Canvas canvas = ArrangeBoard(view);
        var highlight = Assert.Single(canvas.Children.OfType<Border>());
        view.Pan(Mouse.GetPosition(view) - canvas.TranslatePoint(new Point(-48, 48), view));

        view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseMoveEvent });
        Assert.IsType<Grid>(highlight.Child);

        view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
        Assert.Null(highlight.Child);

        view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseMoveEvent });
        view.ShowPlacements(null, []);
        Assert.Empty(canvas.Children.OfType<Border>());
        Assert.Null(highlight.Child);
    });

    [Fact]
    public Task ARotationWithNoCellsLeavesTheBoardWithoutHighlights() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [new(0, 0)] = SampleTiles.StartingTile });
        view.ShowPlacements(TileRotation.Rotate(SampleTiles.RoadEnd, 270), [new(-1, 0)]);
        Canvas canvas = ArrangeBoard(view);
        Assert.Single(canvas.Children.OfType<Border>());

        // Поворот, в котором плитке некуда встать: подсветки нет, и курсор ничего не добавляет.
        view.ShowPlacements(TileRotation.Rotate(SampleTiles.RoadEnd, 0), []);
        view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseMoveEvent });

        Assert.Empty(canvas.Children.OfType<Border>());
    });

    [Fact]
    public Task SampleBoardDrawsFiguresInTheirPlayerColors() => RunOnStaThread(() =>
    {
        var view = CreateSampleBoard();
        Canvas canvas = ArrangeBoard(view);
        RenderTargetBitmap image = RenderBoard(view);

        Border city = FindFeatureMarker(canvas, new(new(0, 0), "city"));
        Border road = FindFeatureMarker(canvas, new(new(-1, 0), "road"));
        Border field = FindFeatureMarker(canvas, new(new(0, 0), "field"));

        Assert.Equal(Colors.Firebrick, ReadPixel(image, city.TranslatePoint(new Point(12, 16), view)));
        Assert.Equal(Colors.RoyalBlue, ReadPixel(image, road.TranslatePoint(new Point(12, 16), view)));
        Assert.Null(field.Child);
    });

    [Theory]
    [InlineData(0, 0, "city")]
    [InlineData(0, 0, "road")]
    [InlineData(0, 0, "field")]
    [InlineData(-1, 0, "road")]
    public Task SelectsTheFeatureAtItsMarkerAfterZoomAndPan(int x, int y, string featureId) => RunOnStaThread(() =>
    {
        var view = CreateSampleBoard();
        Canvas canvas = ArrangeBoard(view);
        var expected = new FeatureSegmentRef(new(x, y), featureId);
        Border marker = FindFeatureMarker(canvas, expected);
        BoardPosition? selectedCell = null;
        FeatureSegmentRef? selectedFeature = null;
        view.CellSelected += position => selectedCell = position;
        view.FeatureSelected += feature => selectedFeature = feature;
        view.ZoomAt(new Point(330, 200), 120);
        view.Pan(new Vector(61, -32));

        view.SelectCellAt(marker.TranslatePoint(new Point(12, 12), view));

        Assert.Equal(expected.Position, selectedCell);
        Assert.Equal(expected, selectedFeature);
    });

    [Fact]
    public Task LeftClickOnAFeatureMarkerSelectsThatFeature() => RunOnStaThread(() =>
    {
        var (window, view) = CreateSampleWindow();
        Canvas canvas = ArrangeBoard(view);
        Border marker = FindFeatureMarker(canvas, new(new(-1, 0), "road"));
        view.Pan(Mouse.GetPosition(view) - marker.TranslatePoint(new Point(12, 12), view));
        FeatureSegmentRef? selected = null;
        view.FeatureSelected += feature => selected = feature;
        var click = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent };

        view.RaiseEvent(click);

        Assert.True(click.Handled);
        Assert.Equal(new FeatureSegmentRef(new(-1, 0), "road"), selected);
        window.Close();
    });

    [Fact]
    public Task ShowingUpdatedFiguresClearsThePreviousOnes() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        var position = new BoardPosition(0, 0);
        var city = new FeatureSegmentRef(position, "city");
        var anchors = new Dictionary<FeatureSegmentRef, Point> { [city] = new(0.5, 0.22) };
        var colors = new Dictionary<string, Brush> { ["red"] = Brushes.Firebrick };
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [position] = SampleTiles.StartingTile });
        view.ShowFeatures(anchors, [new("red", city)], colors);
        Canvas canvas = ArrangeBoard(view);
        Assert.IsType<Grid>(FindFeatureMarker(canvas, city).Child);

        view.ShowFeatures(anchors, [], colors);

        Assert.Null(FindFeatureMarker(canvas, city).Child);
    });

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    public Task ArtworkEdgesMatchTheRotatedModel(int angle) => RunOnStaThread(() =>
    {
        TileDefinition[] samples =
        [
            SampleTiles.StartingTile, SampleTiles.StraightRoad, SampleTiles.RoadEnd, SampleTiles.CurvedRoad,
            SampleTiles.Crossroads, SampleTiles.CityEnd, SampleTiles.CityEndWithPennant, SampleTiles.CityAcross,
            SampleTiles.SplitCities, SampleTiles.RoadEndAtCity, SampleTiles.MonasteryWithRoad, SampleTiles.Monastery
        ];
        var view = new BoardView();
        foreach (TileDefinition sample in samples)
        {
            TileDefinition tile = TileRotation.Rotate(sample, angle);
            view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [new(0, 0)] = tile });
            Canvas canvas = ArrangeBoard(view);
            RenderTargetBitmap image = RenderBoard(view);

            foreach (TileSide side in BoardGeometry.Sides)
            {
                Color expected = tile.GetSide(side) switch
                {
                    TileTerrain.Road => Colors.Wheat,
                    TileTerrain.City => Colors.BurlyWood,
                    _ => Colors.DarkSeaGreen
                };
                Color actual = ReadPixel(image, canvas.TranslatePoint(EdgeSample(side), view));
                Assert.True(expected == actual, $"{tile.Id}, {angle}°, {side}: expected {expected}, got {actual}");
            }
        }
    });

    [Fact]
    public Task ConnectedRoadsAndCitiesMeetAtTileSeams() => RunOnStaThread(() =>
    {
        var board = new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile,
            [new(1, 0)] = TileRotation.Rotate(SampleTiles.CurvedRoad, 270),
            [new(0, -1)] = TileRotation.Rotate(SampleTiles.CityEnd, 180)
        };
        BoardFeatureGraph graph = BoardFeatureGraph.Build(board);
        Assert.True(graph.GetGroup(new BoardPosition(0, 0), "road").Contains(new(new(1, 0), "road")));
        Assert.True(graph.GetGroup(new BoardPosition(0, 0), "city").Contains(new(new(0, -1), "city")));

        var view = new BoardView();
        view.ShowTiles(board);
        Canvas canvas = ArrangeBoard(view);
        RenderTargetBitmap image = RenderBoard(view);

        Assert.Equal(Colors.Wheat, Pixel(95, 144));
        Assert.Equal(Colors.Wheat, Pixel(96, 144));
        Assert.Equal(Colors.Wheat, Pixel(132, 156));
        Assert.Equal(Colors.BurlyWood, Pixel(48, 95));
        Assert.Equal(Colors.BurlyWood, Pixel(48, 96));

        Color Pixel(int x, int y) => ReadPixel(image, canvas.TranslatePoint(new Point(x, y), view));
    });

    [Fact]
    public Task ArtworkKeepsUnconnectedRoadsAndCitiesApart() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.Crossroads,
            [new(1, 0)] = TileRotation.Rotate(SampleTiles.CityAcross, 90),
            [new(2, 0)] = TileRotation.Rotate(SampleTiles.SplitCities, 90)
        });
        Canvas canvas = ArrangeBoard(view);
        RenderTargetBitmap image = RenderBoard(view);

        Assert.Equal(Colors.Wheat, Pixel(48, 32));
        Assert.Equal(Colors.Moccasin, Pixel(48, 48));
        Assert.Equal(Colors.BurlyWood, Pixel(144, 48));
        Assert.Equal(Colors.DarkSeaGreen, Pixel(240, 48));

        Color Pixel(int x, int y) => ReadPixel(image, canvas.TranslatePoint(new Point(x, y), view));
    });

    [Fact]
    public Task ArtworkShowsTheRotatedPennantAndTheMonastery() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.CityEnd,
            [new(1, 0)] = TileRotation.Rotate(SampleTiles.CityEndWithPennant, 90),
            [new(2, 0)] = TileRotation.Rotate(SampleTiles.MonasteryWithRoad, 180)
        });
        Canvas canvas = ArrangeBoard(view);
        RenderTargetBitmap image = RenderBoard(view);

        Assert.Equal(Colors.BurlyWood, Pixel(48, 18));
        Assert.Equal(Colors.Goldenrod, Pixel(174, 48));
        Assert.Equal(Colors.Wheat, Pixel(240, 32));
        Assert.Equal(Colors.IndianRed, Pixel(235, 43));

        Color Pixel(int x, int y) => ReadPixel(image, canvas.TranslatePoint(new Point(x, y), view));
    });

    [Fact]
    public Task PendingPlacementStaysInItsCellUntilItIsCleared() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [new(0, 0)] = SampleTiles.StartingTile });
        Canvas canvas = ArrangeBoard(view);

        view.ShowPendingPlacement(new(1, 0), SampleTiles.RoadEnd);

        Grid pending = Assert.Single(canvas.Children.OfType<Grid>(), tile => tile.Opacity < 1);
        Assert.Equal((96d, 0d), (Canvas.GetLeft(pending), Canvas.GetTop(pending)));
        // Плитка занимает клетку целиком, как выложенная, поэтому рисунок и рамка не съезжают.
        Assert.Equal((96d, 96d), (pending.Width, pending.Height));
        Border frame = Assert.Single(pending.Children.OfType<Border>());
        Assert.Equal(Brushes.Goldenrod, frame.BorderBrush);
        Assert.Equal(new Thickness(2), frame.BorderThickness);

        // Дальний угол клетки закрашен плиткой, а не пустым полем: рисунок не съехал влево вверх.
        var background = Assert.IsType<SolidColorBrush>(view.Background);
        RenderTargetBitmap image = RenderBoard(view);
        Color corner = ReadPixel(image, canvas.TranslatePoint(new Point(190, 94), view));
        Assert.NotEqual(background.Color, corner);

        // подсветка клеток и уход мыши закреплённую плитку не трогают
        view.ShowPlacements(SampleTiles.RoadEnd, [new(1, 0)]);
        view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
        Assert.Same(pending, Assert.Single(canvas.Children.OfType<Grid>(), tile => tile.Opacity < 1));

        view.ClearPendingPlacement();
        Assert.DoesNotContain(canvas.Children.OfType<Grid>(), tile => tile.Opacity < 1);
    });

    [Fact]
    public Task CenteringMovesTheCellToTheMiddleOfTheView() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile,
            [new(4, 3)] = SampleTiles.StraightRoad
        });
        Canvas canvas = ArrangeBoard(view);
        view.ZoomAt(new Point(140, 120), 240);

        view.CenterOn(new(4, 3));

        Point center = canvas.TranslatePoint(new Point(4 * 96 + 48, 3 * 96 + 48), view);
        Assert.Equal(view.ActualWidth / 2, center.X, 6);
        Assert.Equal(view.ActualHeight / 2, center.Y, 6);
    });

    [Fact]
    public Task CenteringKeepsTheCellInTheMiddleWhenTheBoardJustGrew() => RunOnStaThread(() =>
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition> { [new(0, 0)] = SampleTiles.StartingTile });
        ArrangeBoard(view);

        // плитка подтверждена: поле стало шире, а разметка об этом ещё не знает
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile,
            [new(1, 0)] = SampleTiles.StraightRoad
        });
        view.CenterOn(new(1, 0));

        Canvas canvas = ArrangeBoard(view);
        Point center = canvas.TranslatePoint(new Point(96 + 48, 48), view);
        Assert.Equal(view.ActualWidth / 2, center.X, 1);
        Assert.Equal(view.ActualHeight / 2, center.Y, 1);
    });

    private static BoardView CreateSampleBoard()
    {
        var view = new BoardView();
        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile,
            [new(-1, 0)] = TileRotation.Rotate(SampleTiles.StraightRoad, 90),
            [new(0, -1)] = TileRotation.Rotate(SampleTiles.CityEnd, 180),
            [new(1, 0)] = TileRotation.Rotate(SampleTiles.CurvedRoad, 270)
        });

        view.ShowPlacements(TileRotation.Rotate(SampleTiles.RoadEnd, 270),
        [
            new(-2, 0),
            new(0, -2),
            new(1, 1),
            new(2, 0)
        ]);

        var city = new FeatureSegmentRef(new(0, 0), "city");
        var road = new FeatureSegmentRef(new(-1, 0), "road");
        view.ShowFeatures(
            new Dictionary<FeatureSegmentRef, Point>
            {
                [city] = new(0.5, 0.22),
                [road] = new(0.84, 0.5),
                [new(new(0, 0), "road")] = new(0.84, 0.5),
                [new(new(0, 0), "field")] = new(0.5, 0.78)
            },
            [new("red", city), new("blue", road)],
            new Dictionary<string, Brush> { ["red"] = Brushes.Firebrick, ["blue"] = Brushes.RoyalBlue });

        return view;
    }

    private static (Window Window, BoardView View) CreateSampleWindow()
    {
        var view = CreateSampleBoard();
        return (new Window { Content = view, Width = 960, Height = 640 }, view);
    }

    private static Point EdgeSample(TileSide side, double size = 96) => side switch
    {
        TileSide.North => new Point(size / 2, 4),
        TileSide.East => new Point(size - 4, size / 2),
        TileSide.South => new Point(size / 2, size - 4),
        _ => new Point(4, size / 2)
    };

    private static Border FindFeatureMarker(Canvas canvas, FeatureSegmentRef segment)
    {
        var markers = canvas.Children.OfType<Grid>()
            .SelectMany(tile => tile.Children.OfType<Canvas>())
            .SelectMany(layer => layer.Children.OfType<Border>());
        return Assert.Single(markers, marker => marker.Tag is FeatureSegmentRef reference && reference == segment);
    }

    private static RenderTargetBitmap RenderBoard(BoardView view)
    {
        view.UpdateLayout();
        var image = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(view);
        return image;
    }

    private static Color ReadPixel(BitmapSource image, Point point)
    {
        var pixel = new byte[4];
        image.CopyPixels(new Int32Rect((int)point.X, (int)point.Y, 1, 1), pixel, 4, 0);
        return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    private static Canvas ArrangeBoard(BoardView view)
    {
        var viewport = new Size(720, 540);
        view.Measure(viewport);
        view.Arrange(new Rect(viewport));
        view.UpdateLayout();
        return Assert.IsType<Canvas>(view.Content);
    }

    private static Task RunOnStaThread(Action test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                test();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
