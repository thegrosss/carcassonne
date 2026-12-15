using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Application;

// Подблок 3.5: интерфейс получает итоги начисления очков вместе с обновлённым состоянием.
public class GameSessionScoringTests
{
    private static readonly BoardPosition South = new(0, 1);
    private static readonly BoardPosition North = new(0, -1);
    private static readonly BoardPosition West = new(-1, 0);
    private static readonly BoardPosition East = new(1, 0);

    private const int RoadToEast = 270;
    private const int RoadToWest = 90;

    private static GameSession Session(params TileDefinition[] drawPile) =>
        new(new GameSetup([new Player("red"), new Player("blue")], drawPile));

    [Fact]
    public void PassTurnReturnsTheScoringResultsAndUpdatesTheScore()
    {
        GameSession session = Session(SampleTiles.CityEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(North, 180)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(North, "city")).IsSuccess);

        GameActionResult result = session.PassTurn();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Same(session.State, result.State);
        Assert.Equal(4, session.State.GetScore("red"));
        Assert.Empty(session.State.Meeples);

        CityScoreResult scored = Assert.IsType<CityScoreResult>(Assert.Single(result.Scoring));
        Assert.Equal(2, scored.TileCount);
        Assert.Equal(4, Assert.Single(scored.Scorers).Points);
    }

    [Fact]
    public void ActionsBeforeTheEndOfTheTurnDoNotAwardPoints()
    {
        GameSession session = Session(SampleTiles.CityEnd, SampleTiles.Monastery);

        GameActionResult placement = session.PlaceTile(new TilePlacement(North, 180));
        GameActionResult meeple = session.PlaceMeeple(new FeatureSegmentRef(North, "city"));

        Assert.True(placement.IsSuccess);
        Assert.True(meeple.IsSuccess);
        Assert.Empty(placement.Scoring);
        Assert.Empty(meeple.Scoring);
        Assert.Equal(0, session.State.GetScore("red"));
        Assert.Single(session.State.Meeples);
    }

    [Fact]
    public void ARefusedPassTurnDoesNotAwardPoints()
    {
        GameSession session = Session(SampleTiles.CityEnd, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(North, 180)).IsSuccess);

        // Ход ещё не завершён: передать его нельзя, счёт не меняется.
        GameActionResult refused = session.PassTurn();

        Assert.False(refused.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(refused.Error));
        Assert.Empty(refused.Scoring);
        Assert.Equal(0, session.State.GetScore("red"));

        GameActionResult skipped = session.SkipMeeple();
        Assert.True(skipped.IsSuccess);
        Assert.Empty(skipped.Scoring);

        GameActionResult passed = session.PassTurn();
        Assert.True(passed.IsSuccess);

        // Город завершён, но фигурок на нём не было — очков никто не получает.
        Assert.Single(passed.Scoring);
        Assert.Equal(0, session.State.GetScore("red"));
    }

    [Fact]
    public void PassTurnWithoutCompletedFeaturesReturnsEmptyScoring()
    {
        GameSession session = Session(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);

        GameActionResult result = session.PassTurn();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Scoring);
        Assert.Equal(0, session.State.GetScore("red"));
        Assert.Equal("blue", session.State.CurrentPlayer.Id);
    }

    [Fact]
    public void DiscardingTheLastTileScoresTheUnfinishedMonasteryOnce()
    {
        var session = new GameSession(GameSetup.CreateDemo(
            ["red", "blue"], [SampleTiles.Monastery, SampleTiles.Crossroads], SampleTiles.Monastery));
        Assert.True(session.PlaceTile(new TilePlacement(South, 0)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(South, "monastery")).IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);
        Assert.Equal(0, session.State.GetScore("red"));

        var result = session.DiscardTile();

        Assert.True(result.IsSuccess);
        Assert.Equal(TurnPhase.Finished, session.Snapshot().Phase);
        Assert.IsType<MonasteryScoreResult>(Assert.Single(result.Scoring));
        Assert.Equal("red", Assert.Single(session.Snapshot().Winners));
        Assert.False(session.DiscardTile().IsSuccess);
        Assert.False(session.PassTurn().IsSuccess);
        Assert.Equal(2, session.State.GetScore("red"));
    }

    [Fact]
    public void ReturnedMeeplesAreAvailableAgainInTheSession()
    {
        GameSession session = Session(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        Assert.True(session.PlaceTile(new TilePlacement(West, RoadToEast)).IsSuccess);
        Assert.True(session.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsSuccess);
        Assert.True(session.PassTurn().IsSuccess);

        Assert.True(session.PlaceTile(new TilePlacement(East, RoadToWest)).IsSuccess);
        Assert.True(session.SkipMeeple().IsSuccess);

        GameActionResult result = session.PassTurn();

        Assert.Equal(3, session.State.GetScore("red"));
        Assert.Equal(0, session.State.GetScore("blue"));
        Assert.Empty(session.State.Meeples);
        Assert.Equal(
            session.State.Players[0].MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(session.State.Meeples, session.State.Players[0]));

        RoadScoreResult scored = Assert.IsType<RoadScoreResult>(Assert.Single(result.Scoring));
        Assert.Equal(3, scored.TileCount);
        Assert.Equal("red", Assert.Single(scored.Scorers).PlayerId);
    }
}
