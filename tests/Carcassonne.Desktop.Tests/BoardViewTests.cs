using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class BoardViewTests
{
    [Fact]
    public Task MainWindowShowsFourTilesAtTheirBoardCoordinates() => RunOnStaThread(() =>
    {
        var window = new MainWindow();
        var view = Assert.IsType<BoardView>(window.Content);
        var canvas = Assert.IsType<Canvas>(view.Content);

        var tiles = canvas.Children.Cast<Grid>()
            .OrderBy(Canvas.GetLeft)
            .ThenBy(Canvas.GetTop)
            .Select(tile => (tile.Children.OfType<TextBlock>().Single().Text, Canvas.GetLeft(tile), Canvas.GetTop(tile)))
            .ToArray();

        Assert.Equal(new[]
        {
            ("(-1, 0)", 0d, 96d), ("(0, -1)", 96d, 0d), ("(0, 0)", 96d, 96d), ("(1, 0)", 192d, 96d)
        }, tiles);
        Assert.Equal(288, canvas.Width);
        Assert.Equal(192, canvas.Height);
        window.Close();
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

        var edgePoints = new Dictionary<TileSide, (int X, int Y)>
        {
            [TileSide.North] = (48, 4),
            [TileSide.East] = (92, 48),
            [TileSide.South] = (48, 92),
            [TileSide.West] = (4, 48)
        };

        foreach (var (side, point) in edgePoints)
        {
            var pixel = new byte[4];
            image.CopyPixels(new Int32Rect(point.X, point.Y, 1, 1), pixel, 4, 0);
            Color actual = Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
            Color expected = side == expectedSide ? Colors.BurlyWood : Colors.DarkOliveGreen;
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

        view.ShowTiles(new Dictionary<BoardPosition, TileDefinition>());

        var canvas = Assert.IsType<Canvas>(view.Content);
        Assert.Empty(canvas.Children);
        Assert.Equal(0, canvas.Width);
        Assert.Equal(0, canvas.Height);
    });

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
