using BattleShip.Wpf.ViewModels;
using Xunit;

namespace BattleShip.Wpf.Tests;

public class LeaderboardTests
{
    [Theory]
    [InlineData(1, "🥇")]
    [InlineData(3, "🥉")]
    [InlineData(4, "#4")]
    public void TopThreeGetMedals(int rank, string expected)
    {
        Assert.Equal(expected, new PlayerScore { Rank = rank }.RankDisplay);
    }

    [Fact]
    public void TheResultScreenShowsTheDifficulty()
    {
        var result = new ResultViewModel(new NavigationStore(), isWin: true, totalShots: 12, difficulty: "Hard");

        Assert.Equal("Difficulty: Hard", result.DifficultyText);
    }
}
