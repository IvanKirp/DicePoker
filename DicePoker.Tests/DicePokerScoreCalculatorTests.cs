using DicePoker.Server;
using DicePoker.Shared;
using Xunit;

namespace DicePoker.Tests;

public sealed class DicePokerScoreCalculatorTests
{
    public static IEnumerable<object[]> MandatoryCases()
    {
        yield return [0, -9];
        yield return [1, -6];
        yield return [2, -3];
        yield return [3, 0];
        yield return [4, 3];
        yield return [5, 6];
    }

    [Theory]
    [MemberData(nameof(MandatoryCases))]
    public void Variant1_MandatoryOnes_UsesThreeTimesCountMinusNine(int count, int expected)
    {
        var dice = Enumerable.Repeat(1, count).Concat(Enumerable.Repeat(6, 5 - count)).ToArray();
        Assert.Equal(expected, DicePokerScoreCalculator.Calculate(ScoreCategory.Ones, dice, 1));
    }

    [Fact]
    public void FreeCombination_InvalidCombinationScoresZero()
    {
        Assert.Equal(0, DicePokerScoreCalculator.Calculate(ScoreCategory.FullHouse, [1, 1, 2, 3, 4], 1));
    }

    [Fact]
    public void FreeCombination_UsesRollMultiplierAndPokerBonusIsNotMultiplied()
    {
        Assert.Equal(125, DicePokerScoreCalculator.Calculate(ScoreCategory.Poker, [5, 5, 5, 5, 5], 1));
        Assert.Equal(100, DicePokerScoreCalculator.Calculate(ScoreCategory.Poker, [5, 5, 5, 5, 5], 2));
        Assert.Equal(75, DicePokerScoreCalculator.Calculate(ScoreCategory.Poker, [5, 5, 5, 5, 5], 3));
    }

    [Fact]
    public void Chance_DoesNotUseRollMultiplier()
    {
        Assert.Equal(15, DicePokerScoreCalculator.Calculate(ScoreCategory.Chance, [1, 2, 3, 4, 5], 1));
    }

    [Theory]
    [InlineData(ScoreCategory.Poker, 125, 1)]
    [InlineData(ScoreCategory.FourOfAKind, 75, 1)]
    [InlineData(ScoreCategory.FullHouse, 66, 1)]
    [InlineData(ScoreCategory.LargeStraight, 60, 1)]
    [InlineData(ScoreCategory.SmallStraight, 45, 1)]
    [InlineData(ScoreCategory.ThreeOfAKind, 63, 1)]
    [InlineData(ScoreCategory.TwoPairs, 69, 1)]
    [InlineData(ScoreCategory.Pair, 66, 1)]
    public void FreeCombinations_AreRecognized(ScoreCategory category, int expected, int roll)
    {
        var dice = category switch
        {
            ScoreCategory.Poker => new[] { 5, 5, 5, 5, 5 },
            ScoreCategory.FourOfAKind => new[] { 6, 6, 6, 6, 1 },
            ScoreCategory.FullHouse => new[] { 4, 4, 4, 5, 5 },
            ScoreCategory.LargeStraight => new[] { 2, 3, 4, 5, 6 },
            ScoreCategory.SmallStraight => new[] { 1, 2, 3, 4, 5 },
            ScoreCategory.ThreeOfAKind => new[] { 6, 6, 6, 2, 1 },
            ScoreCategory.TwoPairs => new[] { 6, 6, 5, 5, 1 },
            ScoreCategory.Pair => new[] { 6, 6, 5, 4, 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(category))
        };
        Assert.Equal(expected, DicePokerScoreCalculator.Calculate(category, dice, roll));
    }
}
