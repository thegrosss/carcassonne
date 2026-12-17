using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Tiles;

// Подблок 3.4: общий поворот плиток, которым пользуются партия и снимок партии.
public class TileRotationTests
{
    [Theory]
    [InlineData(0, TileSide.South)]
    [InlineData(90, TileSide.West)]
    [InlineData(180, TileSide.North)]
    [InlineData(270, TileSide.East)]
    public void RotationMovesTheRoadToTheExpectedSide(int rotationDegrees, TileSide expectedSide)
    {
        TileDefinition rotated = TileRotation.Rotate(SampleTiles.RoadEnd, rotationDegrees);

        TileFeature road = Assert.Single(rotated.Features, feature => feature.Type == TileFeatureType.Road);
        Assert.Equal(new FeatureExit(expectedSide), Assert.Single(road.Exits));
    }

    [Theory]
    [InlineData(-270)]
    [InlineData(450)]
    [InlineData(810)]
    public void RotationIsNormalisedIntoFourRightAngles(int rotationDegrees)
    {
        TileDefinition rotated = TileRotation.Rotate(SampleTiles.RoadEnd, rotationDegrees);

        // Все эти углы равноценны 90°: дорога уходит на запад.
        TileFeature road = Assert.Single(rotated.Features, feature => feature.Type == TileFeatureType.Road);
        Assert.Equal(new FeatureExit(TileSide.West), Assert.Single(road.Exits));
    }

    [Fact]
    public void RotationTurnsEverySideOneStepClockwise()
    {
        // CRFR: город на севере, дорога на востоке и западе, поле на юге.
        TileDefinition rotated = TileRotation.Rotate(SampleTiles.StartingTile, 90);

        Assert.Equal(TileTerrain.Road, rotated.GetSide(TileSide.North));
        Assert.Equal(TileTerrain.City, rotated.GetSide(TileSide.East));
        Assert.Equal(TileTerrain.Road, rotated.GetSide(TileSide.South));
        Assert.Equal(TileTerrain.Field, rotated.GetSide(TileSide.West));
    }

    [Fact]
    public void FourRightAnglesRestoreTheOriginalTile()
    {
        TileDefinition rotated = TileRotation.Rotate(SampleTiles.StartingTile, 360);

        Assert.Equal(SampleTiles.StartingTile.Id, rotated.Id);
        foreach (TileSide side in Enum.GetValues<TileSide>())
            Assert.Equal(SampleTiles.StartingTile.GetSide(side), rotated.GetSide(side));
    }

    [Theory]
    [InlineData(45)]
    [InlineData(1)]
    [InlineData(-45)]
    public void RotationRejectsAnAngleThatIsNotARightAngle(int rotationDegrees)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TileRotation.Rotate(SampleTiles.Monastery, rotationDegrees));
    }

    [Fact]
    public void RotationRejectsANullTile()
    {
        Assert.Throws<ArgumentNullException>(() => TileRotation.Rotate(null!, 0));
    }
}
