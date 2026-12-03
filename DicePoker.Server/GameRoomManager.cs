using DicePoker.Shared;

namespace DicePoker.Server;

public sealed class GameRoomManager
{
    private readonly object sync = new();
    private readonly Dictionary<string, DicePokerGame> games = new(StringComparer.OrdinalIgnoreCase);

    public (DicePokerGame Game, DicePokerGame.Player Player) Join(string roomCode, string playerId, string playerName)
    {
        roomCode = Normalize(roomCode);
        lock (sync)
        {
            if (!games.TryGetValue(roomCode, out var game))
                games[roomCode] = game = new DicePokerGame(roomCode);
            if (game.Players.Count >= 5) throw new InvalidOperationException("Комната заполнена (максимум 5 игроков).");
            if (game.Players.Any(p => p.Id == playerId)) return (game, game.Players.First(p => p.Id == playerId));
            return (game, game.AddPlayer(playerId, playerName));
        }
    }

    public DicePokerGame? Find(string roomCode)
    {
        lock (sync) return games.GetValueOrDefault(Normalize(roomCode));
    }

    public void Remove(string roomCode, string playerId)
    {
        lock (sync)
        {
            if (!games.TryGetValue(Normalize(roomCode), out var game)) return;
            game.RemovePlayer(playerId);
            if (game.Players.Count == 0) games.Remove(game.RoomCode);
        }
    }

    public static RoomInfo Room(DicePokerGame game) => new(game.RoomCode,
        game.Players.Select(p => new PlayerInfo(p.Id, p.Name, p.TotalScore, p.IsReady)).ToArray(),
        !game.IsStarted && game.Players.Count >= 2);

    private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? "DEFAULT" : value.Trim().ToUpperInvariant();
}
