using DicePoker.Server;
using DicePoker.Shared;
using Xunit;

namespace DicePoker.Tests;

public sealed class DicePokerGameTests
{
    [Fact]
    public void PlayersMoveToFreeSeriesIndependently()
    {
        var game = new DicePokerGame("TEST");
        game.AddPlayer("a", "А");
        game.AddPlayer("b", "Б");
        game.Start();

        while (!game.Players.Single(player => player.Id == "a").MandatoryComplete)
        {
            var playerId = game.CurrentPlayerId!;
            var state = game.StateFor(playerId);
            game.Roll(playerId, new bool[5]);
            var board = game.StateFor(playerId).Players.Single(player => player.Id == playerId);
            game.SelectCategory(playerId, board.Scores.First(entry => entry.IsAvailable).Category);
        }

        var first = game.StateFor("a").Players.Single(player => player.Id == "a");
        var second = game.StateFor("a").Players.Single(player => player.Id == "b");
        Assert.Equal(GamePhase.Free, first.Phase);
        Assert.Equal(GamePhase.Mandatory, second.Phase);
    }

    [Fact]
    public void ReusingCategoryIsRejected()
    {
        var game = new DicePokerGame("TEST");
        game.AddPlayer("a", "А");
        game.AddPlayer("b", "Б");
        game.Start();
        game.Roll("a", new bool[5]);
        var category = game.StateFor("a").Players.Single(player => player.Id == "a").Scores.First(entry => entry.IsAvailable).Category;
        game.SelectCategory("a", category);
        game.Roll("b", new bool[5]);
        game.SelectCategory("b", game.StateFor("b").Players.Single(player => player.Id == "b").Scores.First(entry => entry.IsAvailable).Category);
        game.Roll("a", new bool[5]);
        Assert.Throws<InvalidOperationException>(() => game.SelectCategory("a", category));
    }
}
