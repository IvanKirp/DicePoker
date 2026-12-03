namespace DicePoker.Shared;

public static class ScoreCategoryExtensions
{
    public static string DisplayName(this ScoreCategory category) => category switch
    {
        ScoreCategory.Ones => "Единицы",
        ScoreCategory.Twos => "Двойки",
        ScoreCategory.Threes => "Тройки",
        ScoreCategory.Fours => "Четвёрки",
        ScoreCategory.Fives => "Пятёрки",
        ScoreCategory.Sixes => "Шестёрки",
        ScoreCategory.Poker => "Покер",
        ScoreCategory.FourOfAKind => "Каре",
        ScoreCategory.FullHouse => "Полный дом",
        ScoreCategory.LargeStraight => "Большая улица",
        ScoreCategory.SmallStraight => "Малая улица",
        ScoreCategory.ThreeOfAKind => "Тройня",
        ScoreCategory.TwoPairs => "Две пары",
        ScoreCategory.Pair => "Пара",
        ScoreCategory.Chance => "Шанс",
        _ => category.ToString()
    };
}
