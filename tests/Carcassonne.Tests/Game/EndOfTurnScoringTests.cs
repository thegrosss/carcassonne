using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Подблок 3.5: третье действие хода — очки за завершённые объекты, обновление счёта
// и возврат фигурок владельцам (правила, п. 3–5).
public class EndOfTurnScoringTests
{
    private static readonly BoardPosition South = new(0, 1);
    private static readonly BoardPosition North = new(0, -1);
    private static readonly BoardPosition West = new(-1, 0);
    private static readonly BoardPosition East = new(1, 0);

    private const int RoadToEast = 270;
    private const int RoadToWest = 90;

    private static GameState Game(params TileDefinition[] drawPile) =>
        GameState.Start(new GameSetup([new Player("red"), new Player("blue")], drawPile));

    // Ход без фигурки: выложить плитку, пропустить установку, завершить ход.
    private static void Play(GameState state, TilePlacement placement)
    {
        Assert.True(state.PlaceTile(placement).IsAllowed);
        state.SkipMeeple();
        state.PassTurn();
    }

    [Fact]
    public void PointsAreAwardedOnlyAtTheEndOfTheTurn()
    {
        GameState state = Game(SampleTiles.CityEnd);

        // Город на северной стороне стартовой плитки закрывается одной плиткой.
        Assert.True(state.PlaceTile(new TilePlacement(North, 180)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(North, "city")).IsAllowed);

        // После выкладывания плитки и установки фигурки счёт ещё не менялся.
        Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
        Assert.Equal(0, state.GetScore("red"));
        Assert.Empty(state.LastScoringResults);

        state.PassTurn();

        // Город из двух плиток: 2 плитки × 2 очка.
        Assert.Equal(4, state.GetScore("red"));
        Assert.Equal(0, state.GetScore("blue"));

        CityScoreResult scored = Assert.IsType<CityScoreResult>(Assert.Single(state.LastScoringResults));
        Assert.Equal(2, scored.TileCount);
        Assert.Equal(4, Assert.Single(scored.Scorers).Points);
    }

    [Fact]
    public void ACompletedRoadIsScoredAndTheRobberReturnsToItsOwner()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        // Red замыкает западный конец дороги стартовой плитки.
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        // Дорога ещё открыта с восточного конца: очков нет, фигурка остаётся.
        Assert.Equal(0, state.GetScore("red"));
        Assert.Single(state.Meeples);
        Assert.Empty(state.LastScoringResults);

        // Blue закрывает восточный конец — дорога завершена, очки получает владелец фигурки.
        Play(state, new TilePlacement(East, RoadToWest));

        Assert.Equal(3, state.GetScore("red"));
        Assert.Equal(0, state.GetScore("blue"));
        Assert.Empty(state.Meeples);
        Assert.Equal(
            state.Players[0].MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, state.Players[0]));

        RoadScoreResult scored = Assert.IsType<RoadScoreResult>(Assert.Single(state.LastScoringResults));
        Assert.Equal(3, scored.TileCount);
        Assert.Equal("red", Assert.Single(scored.Scorers).PlayerId);
    }

    [Fact]
    public void TheMeeplePlacedOnTheCompletingTileScoresInTheSameTurn()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        Play(state, new TilePlacement(West, RoadToEast));

        // Blue выкладывает завершающую плитку и сразу ставит на неё фигурку.
        Assert.True(state.PlaceTile(new TilePlacement(East, RoadToWest)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(East, "road")).IsAllowed);
        state.PassTurn();

        Assert.Equal(0, state.GetScore("red"));
        Assert.Equal(3, state.GetScore("blue"));
        Assert.Empty(state.Meeples);
    }

    [Fact]
    public void TiedPlayersOnAMergedRoadEachGetFullPoints()
    {
        GameState state = Game(
            SampleTiles.RoadEnd,      // 1: Red строит отдельную дорогу-тупик
            SampleTiles.CurvedRoad,   // 2: Blue пристраивается к дороге стартовой плитки
            SampleTiles.RoadEnd,      // 3: Red закрывает западный конец
            SampleTiles.CurvedRoad,   // 4: Blue ведёт свою дорогу на восток
            SampleTiles.StraightRoad, // 5: Red ведёт дорогу стартовой плитки на юг
            SampleTiles.CurvedRoad);  // 6: Blue соединяет обе дороги

        var separateRoad = new BoardPosition(0, 1);
        Assert.True(state.PlaceTile(new TilePlacement(separateRoad, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(separateRoad, "road")).IsAllowed);
        state.PassTurn();

        var startRoad = new BoardPosition(1, 0);
        Assert.True(state.PlaceTile(new TilePlacement(startRoad, 270)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(startRoad, "road")).IsAllowed);
        state.PassTurn();

        Play(state, new TilePlacement(new BoardPosition(-1, 0), 270));
        Play(state, new TilePlacement(new BoardPosition(0, 2), 90));
        Play(state, new TilePlacement(new BoardPosition(1, 1), 0));

        // Дороги ещё разные, поэтому каждая со своим владельцем и без очков.
        Assert.Equal(0, state.GetScore("red"));
        Assert.Equal(0, state.GetScore("blue"));
        Assert.Equal(2, state.Meeples.Count);

        // Соединяющая плитка замыкает одну дорогу из семи плиток с двумя фигурками.
        Play(state, new TilePlacement(new BoardPosition(1, 2), 0));

        Assert.Equal(7, state.GetScore("red"));
        Assert.Equal(7, state.GetScore("blue"));
        Assert.Empty(state.Meeples);

        RoadScoreResult scored = Assert.IsType<RoadScoreResult>(Assert.Single(state.LastScoringResults));
        Assert.Equal(7, scored.TileCount);
        Assert.Equal(2, scored.Scorers.Count);
        Assert.All(scored.Scorers, scorer => Assert.Equal(7, scorer.Points));
    }

    [Fact]
    public void ACityIsScoredForTilesAndPennants()
    {
        GameState state = Game(SampleTiles.CityAcross, SampleTiles.CityEndWithPennant);

        // Red занимает город, который ещё не закрыт.
        Assert.True(state.PlaceTile(new TilePlacement(North, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(North, "city")).IsAllowed);
        state.PassTurn();
        Assert.Equal(0, state.GetScore("red"));

        // Blue закрывает город плиткой с гербом: очки получает владелец рыцаря.
        Play(state, new TilePlacement(new BoardPosition(0, -2), 180));

        Assert.Equal(8, state.GetScore("red"));   // 3 плитки × 2 + 1 герб × 2
        Assert.Equal(0, state.GetScore("blue"));
        Assert.Empty(state.Meeples);

        CityScoreResult scored = Assert.IsType<CityScoreResult>(Assert.Single(state.LastScoringResults));
        Assert.Equal(3, scored.TileCount);
        Assert.Equal(1, scored.PennantCount);
        Assert.Equal("red", Assert.Single(scored.Scorers).PlayerId);
    }

    [Fact]
    public void AMonasteryScoresNinePointsWhenItsLastNeighbourIsPlaced()
    {
        GameState state = Game(
            SampleTiles.Monastery,      // 1: монастырь Red с монахом
            SampleTiles.StraightRoad,   // 2
            SampleTiles.StraightRoad,   // 3
            SampleTiles.CityEnd,        // 4
            SampleTiles.Monastery,      // 5
            SampleTiles.Monastery,      // 6
            SampleTiles.Monastery,      // 7
            SampleTiles.Monastery,      // 8
            SampleTiles.Monastery);     // 9: последний из восьми соседей

        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "monastery")).IsAllowed);
        state.PassTurn();

        Play(state, new TilePlacement(new BoardPosition(1, 0), 90));
        Play(state, new TilePlacement(new BoardPosition(-1, 0), 90));
        Play(state, new TilePlacement(North, 180));
        Play(state, new TilePlacement(new BoardPosition(-1, 1), 0));
        Play(state, new TilePlacement(new BoardPosition(-1, 2), 0));
        Play(state, new TilePlacement(new BoardPosition(0, 2), 0));
        Play(state, new TilePlacement(new BoardPosition(1, 2), 0));

        // Восьмой сосед ещё не выложен: монастырь не завершён.
        Assert.Equal(0, state.GetScore("red"));
        Assert.Single(state.Meeples);

        Play(state, new TilePlacement(new BoardPosition(1, 1), 0));

        Assert.Equal(9, state.GetScore("red"));
        Assert.Equal(0, state.GetScore("blue"));
        Assert.Empty(state.Meeples);

        MonasteryScoreResult scored = Assert.IsType<MonasteryScoreResult>(Assert.Single(state.LastScoringResults));
        Assert.Equal(8, scored.SurroundingTileCount);
        Assert.Equal("red", Assert.Single(scored.Scorers).PlayerId);
    }

    [Fact]
    public void FinalRoadAndCityScoresCanGiveTwoPlayersFirstPlace()
    {
        var state = GameState.Start(new GameSetup(
            [new Player("red"), new Player("blue"), new Player("green")],
            [SampleTiles.CityEndWithPennant, SampleTiles.RoadEnd]));

        Assert.True(state.PlaceTile(new TilePlacement(South, 180)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "city")).IsAllowed);
        state.PassTurn();
        Assert.Equal(0, state.GetScore("red"));

        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        Assert.Empty(state.CaptureSnapshot().Winners);
        state.PassTurn();

        Assert.Equal(TurnPhase.Finished, state.CurrentPhase);
        Assert.Equal(2, state.GetScore("red"));  // Одна плитка города и один герб.
        Assert.Equal(2, state.GetScore("blue")); // Две плитки дороги.
        Assert.Equal(0, state.GetScore("green"));
        Assert.Equal(new[] { "red", "blue" }, state.CaptureSnapshot().Winners);
        Assert.Empty(state.Meeples);
        Assert.Throws<InvalidOperationException>(state.PassTurn);
        Assert.Equal(2, state.GetScore("red"));
        Assert.Equal(2, state.GetScore("blue"));
    }

    [Fact]
    public void AnUnfinishedFeatureIsNotScoredAndKeepsTheMeeple()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        Assert.Equal(0, state.GetScore("red"));
        Assert.Single(state.Meeples);
        Assert.Empty(state.LastScoringResults);
    }

    [Fact]
    public void ACompletedFeatureWithoutMeeplesAwardsNoPoints()
    {
        GameState state = Game(SampleTiles.CityEnd);

        Assert.True(state.PlaceTile(new TilePlacement(North, 180)).IsAllowed);
        state.SkipMeeple();
        state.PassTurn();

        Assert.Equal(0, state.GetScore("red"));
        Assert.Equal(0, state.GetScore("blue"));
        Assert.Empty(state.Meeples);

        FeatureScoreResult scored = Assert.Single(state.LastScoringResults);
        Assert.True(scored.IsCompleted);
        Assert.False(scored.HasScorers);
    }

    [Fact]
    public void AMeepleOnAFieldIsNotScoredDuringTheGame()
    {
        GameState state = Game(SampleTiles.Monastery, SampleTiles.Monastery);
        var tile = new BoardPosition(0, 1);

        Assert.True(state.PlaceTile(new TilePlacement(tile, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(tile, "field")).IsAllowed);
        state.PassTurn();

        Assert.Equal(0, state.GetScore("red"));
        Assert.Single(state.Meeples);
        Assert.Empty(state.LastScoringResults);
    }

    [Theory]
    [InlineData("west-field", 3)]
    [InlineData("east-field", 0)]
    public void FarmerScoresOnlyOnTheCitySideOfTheStartingRoad(string fieldId, int expectedPoints)
    {
        GameState state = Game(SampleTiles.StraightRoad, SampleTiles.CityEnd, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(East, 90)).IsAllowed);
        var segment = new FeatureSegmentRef(East, fieldId);
        Assert.True(state.PlaceMeeple(segment).IsAllowed);
        state.PassTurn();

        Play(state, new TilePlacement(North, 180));
        Assert.Equal(0, state.GetScore("red"));
        Assert.Equal(segment, Assert.Single(state.Meeples).Segment);

        Play(state, new TilePlacement(South, 0));
        Assert.Equal(TurnPhase.Finished, state.CurrentPhase);
        Assert.Equal(expectedPoints, state.GetScore("red"));
        Assert.Equal(segment, Assert.Single(state.Meeples).Segment);
    }

    [Fact]
    public void ScoresAccumulateOverTheTurns()
    {
        GameState state = Game(SampleTiles.CityEnd, SampleTiles.RoadEnd, SampleTiles.RoadEnd);

        // Red завершает город стартовой плитки и получает 4 очка.
        Assert.True(state.PlaceTile(new TilePlacement(North, 180)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(North, "city")).IsAllowed);
        state.PassTurn();
        Assert.Equal(4, state.GetScore("red"));

        // Blue занимает дорогу, Red закрывает её — 3 очка владельцу фигурки.
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        Play(state, new TilePlacement(East, RoadToWest));

        Assert.Equal(4, state.GetScore("red"));
        Assert.Equal(3, state.GetScore("blue"));
        Assert.Empty(state.Meeples);
    }

    [Fact]
    public void ReturnedMeeplesCanBePlacedAgain()
    {
        GameState state = Game(SampleTiles.RoadEnd, SampleTiles.RoadEnd, SampleTiles.Monastery);

        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(West, "road")).IsAllowed);
        state.PassTurn();

        Play(state, new TilePlacement(East, RoadToWest));

        Assert.Equal(3, state.GetScore("red"));
        Assert.Empty(state.Meeples);
        Assert.Equal(
            state.Players[0].MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, state.Players[0]));

        // На следующем ходу Red снова может поставить фигурку: запас вернулся.
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(South, "monastery")).IsAllowed);
        Assert.Single(state.Meeples);
    }

    [Fact]
    public void ScoringResultsBelongToTheTurnThatJustEnded()
    {
        GameState state = Game(SampleTiles.CityEnd, SampleTiles.Monastery);

        Assert.True(state.PlaceTile(new TilePlacement(North, 180)).IsAllowed);
        Assert.True(state.PlaceMeeple(new FeatureSegmentRef(North, "city")).IsAllowed);
        state.PassTurn();
        Assert.Single(state.LastScoringResults);

        // В следующем ходу ничего не завершается: итоги прошлого хода больше не показываются.
        Play(state, new TilePlacement(South, 0));

        Assert.Empty(state.LastScoringResults);
        Assert.Equal(4, state.GetScore("red"));
    }
}
