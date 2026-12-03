using DicePoker.Shared;

namespace DicePoker.Server;

public static class DicePokerScoreCalculator
{
    public static readonly ScoreCategory[] MandatoryCategories =
    [ ScoreCategory.Ones, ScoreCategory.Twos, ScoreCategory.Threes,
      ScoreCategory.Fours, ScoreCategory.Fives, ScoreCategory.Sixes ];

    public static readonly ScoreCategory[] FreeCategories =
    [ ScoreCategory.Poker, ScoreCategory.FourOfAKind, ScoreCategory.FullHouse,
      ScoreCategory.LargeStraight, ScoreCategory.SmallStraight, ScoreCategory.ThreeOfAKind,
      ScoreCategory.TwoPairs, ScoreCategory.Pair, ScoreCategory.Chance ];

    public static readonly ScoreCategory[] AllCategories = [ ..MandatoryCategories, ..FreeCategories ];

    public static int Calculate(ScoreCategory category, IReadOnlyList<int> dice, int rollNumber)
    {
        ArgumentNullException.ThrowIfNull(dice);
        if (dice.Count != 5) throw new ArgumentException("Для игры нужны ровно пять костей.", nameof(dice));
        if (rollNumber is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(rollNumber));

        var counts = dice.GroupBy(value => value).ToDictionary(group => group.Key, group => group.Count());
        var sum = dice.Sum();
        if (MandatoryCategories.Contains(category))
        {
            var face = (int)category + 1;
            return counts.GetValueOrDefault(face) * 3 - 9;
        }

        var valid = category switch
        {
            ScoreCategory.Poker => counts.Values.Any(count => count == 5),
            ScoreCategory.FourOfAKind => counts.Values.Any(count => count >= 4),
            ScoreCategory.FullHouse => counts.Values.Contains(3) && counts.Values.Contains(2),
            ScoreCategory.LargeStraight => dice.Order().SequenceEqual(new[] { 2, 3, 4, 5, 6 }),
            ScoreCategory.SmallStraight => dice.Order().SequenceEqual(new[] { 1, 2, 3, 4, 5 }),
            ScoreCategory.ThreeOfAKind => counts.Values.Any(count => count >= 3),
            ScoreCategory.TwoPairs => counts.Values.Count(count => count >= 2) >= 2,
            ScoreCategory.Pair => counts.Values.Any(count => count >= 2),
            ScoreCategory.Chance => true,
            _ => false
        };

        if (!valid) return 0;
        if (category == ScoreCategory.Chance) return sum;

        var multiplier = rollNumber == 1 ? 3 : rollNumber == 2 ? 2 : 1;
        var bonus = category == ScoreCategory.Poker ? 50 : 0;
        return sum * multiplier + bonus;
    }
}
