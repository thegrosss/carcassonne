using Carcassonne.Core.Players;
using Xunit;

namespace Carcassonne.Tests.Players;

public class PlayerTests
{
    [Fact]
    public void PlayerUsesTheStandardSupplyByDefault()
    {
        Assert.Equal(7, new Player("player").MeepleSupply);
    }

    [Fact]
    public void PlayerKeepsTheRequestedSupply()
    {
        Assert.Equal(3, new Player("player", 3).MeepleSupply);
    }

    [Fact]
    public void PlayerAllowsAZeroSupply()
    {
        Assert.Equal(0, new Player("player", 0).MeepleSupply);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void PlayerRequiresANonEmptyId(string id)
    {
        Assert.Throws<ArgumentException>(() => new Player(id));
    }

    [Fact]
    public void PlayerRejectsANullId()
    {
        Assert.Throws<ArgumentNullException>(() => new Player(null!));
    }

    [Fact]
    public void PlayerRejectsANegativeSupply()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Player("player", -1));
    }
}
