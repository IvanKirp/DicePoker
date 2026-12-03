namespace DicePoker.Shared;

public enum GamePhase
{
    Mandatory,
    Free,
    Finished
}

public enum ScoreCategory
{
    Ones, Twos, Threes, Fours, Fives, Sixes,
    Poker, FourOfAKind, FullHouse, LargeStraight, SmallStraight,
    ThreeOfAKind, TwoPairs, Pair, Chance
}

public sealed record PlayerInfo(string Id, string Name, int TotalScore, bool IsReady);

public sealed record ScoreEntry(ScoreCategory Category, string Title, int? Score, bool IsAvailable);

public sealed record PlayerBoard(
    string Id,
    string Name,
    int TotalScore,
    int MandatoryTotal,
    int FreeTotal,
    GamePhase Phase,
    bool MandatoryComplete,
    IReadOnlyList<ScoreEntry> Scores,
    bool IsReady);

public sealed record GameState(
    string RoomCode,
    string CurrentPlayerId,
    string CurrentPlayerName,
    string MyPlayerId,
    GamePhase Phase,
    int RollNumber,
    IReadOnlyList<int> Dice,
    IReadOnlyList<bool> Held,
    IReadOnlyList<PlayerBoard> Players,
    bool IsStarted,
    string? Message,
    bool IsGameOver,
    string? WinnerName,
    bool IsDraw);

public sealed record RoomInfo(string Code, IReadOnlyList<PlayerInfo> Players, bool CanStart);

public interface IDicePokerClient
{
    Task GameStateUpdated(GameState state);
    Task RoomUpdated(RoomInfo room);
    Task Error(string message);
}

public interface IDicePokerHub
{
    Task<RoomInfo> JoinRoom(string roomCode, string playerName);
    Task LeaveRoom();
    Task StartGame();
    Task Roll(IReadOnlyList<bool> held);
    Task SelectCategory(ScoreCategory category);
}
