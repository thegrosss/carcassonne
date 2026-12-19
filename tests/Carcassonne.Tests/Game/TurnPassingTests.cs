using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Game.TestTurns;
using Xunit;

namespace Carcassonne.Tests.Game;

public class TurnPassingTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void PlayersTakeTurnsInOrderUntilTheLastTile(int playerCount)
    {
        string[] names = ["red", "blue", "green", "yellow", "black"];
        TileDefinition[] deck = [SampleTiles.RoadEnd, SampleTiles.Monastery, SampleTiles.CurvedRoad,
            SampleTiles.RoadEnd, SampleTiles.Monastery, SampleTiles.Monastery];
        BoardPosition[] cells = [South, new(1, 1), new(0, 2), new(-1, 1), new(-2, 1), new(-3, 1)];
        var players = names.Take(playerCount).Select(name => new Player(name));
        var state = GameState.Start(new GameSetup(players, deck));
        for (int turn = 0; turn < deck.Length; turn++)
        {
            int active = turn % playerCount;
            Assert.Equal(active, state.CurrentPlayerIndex);
            Assert.Equal(names[active], state.CurrentPlayer.Id);
            Assert.Same(deck[turn], state.CurrentTile);
            Assert.Equal(deck.Length - turn, state.Deck.Count);
            Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
            Assert.Null(state.PlacedTilePosition);

            Assert.True(state.PlaceTile(new(cells[turn], 0)).IsAllowed);
            Assert.Same(deck[turn], state.Board[cells[turn]]);
            Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
            state.SkipMeeple();
            Assert.Equal(TurnPhase.PassTurn, state.CurrentPhase);
            Assert.Equal(active, state.CurrentPlayerIndex);
            state.PassTurn();
        }
        Assert.Equal(TurnPhase.Finished, state.CurrentPhase);
        Assert.Equal((deck.Length - 1) % playerCount, state.CurrentPlayerIndex);
        Assert.Equal(deck.Length + 1, state.Board.Count);
        Assert.Empty(state.Deck.Remaining);
        Assert.Empty(state.Meeples);
        Assert.All(state.Scores.Values, points => Assert.Equal(0, points));
    }

    [Fact]
    public void ATurnCannotBePassedTwice()
    {
        GameState state = StartGame(SampleTiles.Monastery, SampleTiles.Monastery, SampleTiles.Monastery);
        Play(state, South, 0);

        Assert.Throws<InvalidOperationException>(() => state.PassTurn());

        // Отклонённое действие не пропустило Blue и не выдало лишнюю плитку.
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(1, state.CurrentPlayerIndex);
        Assert.Equal(2, state.Deck.Count);
        Assert.Equal(2, state.PlacedTileCount);
    }

    [Fact]
    public void RejectedActionsDoNotConsumeTheDeckNorSkipTheQueue()
    {
        GameState state = StartGame(
            SampleTiles.RoadEnd,
            SampleTiles.RoadEnd,
            SampleTiles.Monastery);

        // Два отказа подряд: клетка без соседа и несовпадение стороны.
        Assert.Equal(TilePlacementError.NoAdjacentTile, state.PlaceTile(new TilePlacement(new BoardPosition(9, 9), 0)).Error);
        Assert.Equal(TilePlacementError.SideMismatch, state.PlaceTile(new TilePlacement(West, 0)).Error);

        // После отказов первая плитка колоды всё ещё у Red.
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Equal(3, state.Deck.Count);

        Play(state, West, RoadToEast);

        // Выложена именно первая плитка, а Blue получил вторую — очередь не сбилась.
        Assert.Equal("sample-road-end", state.Board[West].Id);
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Same(SampleTiles.RoadEnd, state.CurrentTile);
        Assert.Equal(2, state.Deck.Count);
    }

    [Fact]
    public void RejectedActionsKeepTheTurnOrderListUnchanged()
    {
        GameState state = GameState.Start(GameSetup.CreateDemo(["red", "blue", "green"],
            [SampleTiles.RoadEnd, SampleTiles.Monastery, SampleTiles.Monastery]));
        string[] orderBefore = [.. state.Players.Select(player => player.Id)];

        state.PlaceTile(new TilePlacement(new BoardPosition(9, 9), 0));
        state.PlaceTile(new TilePlacement(West, 0));
        Assert.Throws<InvalidOperationException>(() => state.PassTurn());

        Assert.Equal(orderBefore, state.Players.Select(player => player.Id).ToArray());
        Assert.Equal(0, state.CurrentPlayerIndex);
        Assert.Equal("red", state.CurrentPlayer.Id);
    }

    [Fact]
    public void PassingTheTurnDoesNotChangeTheScoreOrReturnMeeples()
    {
        GameState state = StartGame(SampleTiles.Monastery, SampleTiles.Monastery, SampleTiles.Monastery);
        int[] scoresBefore = [.. state.Players.Select(player => state.GetScore(player.Id))];

        Play(state, South, 0, "monastery");

        // Монастырь ещё не окружён, поэтому ход не приносит очков и не возвращает фигурку.
        Assert.Equal(scoresBefore, state.Players.Select(player => state.GetScore(player.Id)).ToArray());
        Assert.Equal("red", Assert.Single(state.Meeples).PlayerId);
        Assert.Equal("blue", state.CurrentPlayer.Id);
        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
    }

    [Fact]
    public void MeeplesOfFinishedTurnsStayOnTheBoardAcrossPasses()
    {
        GameState state = StartGame(
            SampleTiles.RoadEnd,
            SampleTiles.Monastery,
            SampleTiles.Monastery);

        Play(state, South, 0, "road");

        Play(state, new BoardPosition(1, 1), 0);

        MeeplePlacement meeple = Assert.Single(state.Meeples);
        Assert.Equal("red", meeple.PlayerId);
        Assert.Equal(new FeatureSegmentRef(South, "road"), meeple.Segment);

        // Занятая фигурка Red по-прежнему уменьшает его запас, у Blue запас не тронут.
        Assert.Equal(
            state.Players[0].MeepleSupply - 1,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, state.Players[0]));
        Assert.Equal(
            state.Players[1].MeepleSupply,
            MeeplePlacementValidator.CountAvailableMeeples(state.Meeples, state.Players[1]));
    }
}
