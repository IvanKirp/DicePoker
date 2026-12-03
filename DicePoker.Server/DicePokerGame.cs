using DicePoker.Shared;

namespace DicePoker.Server;

public sealed class DicePokerGame
{
    private readonly object sync = new();
    private readonly Random random = new();
    private readonly List<Player> players = [];
    private readonly int[] dice = new int[5];
    private readonly bool[] held = new bool[5];
    private int currentPlayerIndex;
    private int rollNumber;
    private string? message;

    public DicePokerGame(string roomCode) => RoomCode = roomCode;

    public string RoomCode { get; }
    public IReadOnlyList<Player> Players => players;
    public string? CurrentPlayerId => players.Count == 0 ? null : players[currentPlayerIndex].Id;
    public bool IsStarted { get; private set; }
    public bool IsGameOver { get; private set; }
    public string? WinnerName { get; private set; }
    public bool IsDraw { get; private set; }

    public Player AddPlayer(string id, string name)
    {
        lock (sync)
        {
            if (IsStarted) throw new InvalidOperationException("Нельзя присоединиться к уже начатой игре.");
            var player = new Player(id, string.IsNullOrWhiteSpace(name) ? $"Игрок {players.Count + 1}" : name.Trim());
            players.Add(player);
            return player;
        }
    }

    public void RemovePlayer(string id)
    {
        lock (sync)
        {
            var index = players.FindIndex(player => player.Id == id);
            if (index < 0) return;
            players.RemoveAt(index);
            if (players.Count == 0) return;
            if (index < currentPlayerIndex) currentPlayerIndex--;
            currentPlayerIndex = Math.Clamp(currentPlayerIndex, 0, players.Count - 1);
        }
    }

    public void Start()
    {
        lock (sync)
        {
            if (players.Count < 2) throw new InvalidOperationException("Для начала игры нужны минимум два игрока.");
            if (IsStarted) throw new InvalidOperationException("Игра уже началась.");
            IsStarted = true;
            currentPlayerIndex = 0;
            StartTurn();
            message = $"Игра началась. Ход игрока {players[currentPlayerIndex].Name}.";
        }
    }

    public void Roll(string playerId, IReadOnlyList<bool> requestedHeld)
    {
        lock (sync)
        {
            EnsureTurn(playerId);
            if (rollNumber >= 3) throw new InvalidOperationException("За ход можно сделать не более трёх бросков.");
            for (var i = 0; i < dice.Length; i++)
            {
                held[i] = i < requestedHeld.Count && requestedHeld[i];
                if (!held[i]) dice[i] = random.Next(1, 7);
            }
            rollNumber++;
            message = $"{players[currentPlayerIndex].Name} сделал бросок {rollNumber} из 3.";
        }
    }

    public void SelectCategory(string playerId, ScoreCategory category)
    {
        lock (sync)
        {
            EnsureTurn(playerId);
            if (rollNumber == 0) throw new InvalidOperationException("Сначала сделайте бросок.");
            var player = players[currentPlayerIndex];
            if (player.Scores.ContainsKey(category)) throw new InvalidOperationException("Эта категория уже заполнена.");
            if (!IsCategoryAllowed(player, category)) throw new InvalidOperationException("Категория недоступна на текущей серии игрока.");

            player.Scores[category] = DicePokerScoreCalculator.Calculate(category, dice, rollNumber);
            message = $"{player.Name} выбрал категорию «{category.DisplayName()}» и получил {player.Scores[category]} очков.";
            if (players.All(IsComplete)) FinishGame();
            else AdvanceToNextAvailablePlayer();
        }
    }

    public GameState StateFor(string playerId)
    {
        lock (sync)
        {
            var current = players.Count == 0 ? null : players[currentPlayerIndex];
            var known = players.Any(player => player.Id == playerId);
            return new GameState(
                RoomCode,
                current?.Id ?? "",
                current?.Name ?? "",
                known ? playerId : "",
                current?.Phase ?? GamePhase.Mandatory,
                rollNumber,
                dice.ToArray(),
                held.ToArray(),
                players.Select(ToBoard).ToArray(),
                IsStarted,
                message,
                IsGameOver,
                WinnerName,
                IsDraw);
        }
    }

    private void AdvanceToNextAvailablePlayer()
    {
        if (players.Count == 0 || players.All(IsComplete))
        {
            FinishGame();
            return;
        }

        for (var offset = 1; offset <= players.Count; offset++)
        {
            var candidate = (currentPlayerIndex + offset) % players.Count;
            if (!IsComplete(players[candidate]))
            {
                currentPlayerIndex = candidate;
                StartTurn();
                message += $" Ход игрока {players[currentPlayerIndex].Name}.";
                return;
            }
        }

        FinishGame();
    }

    private void FinishGame()
    {
        IsGameOver = true;
        StartTurn();
        var highest = players.Max(player => player.TotalScore);
        var winners = players.Where(player => player.TotalScore == highest).ToArray();
        IsDraw = winners.Length > 1;
        WinnerName = IsDraw ? string.Join(", ", winners.Select(player => player.Name)) : winners[0].Name;
        message = IsDraw ? $"Игра завершена вничью: {WinnerName}." : $"Игра завершена. Победитель: {WinnerName}.";
    }

    private void StartTurn()
    {
        Array.Clear(dice);
        Array.Clear(held);
        rollNumber = 0;
    }

    private void EnsureTurn(string playerId)
    {
        if (!IsStarted) throw new InvalidOperationException("Игра ещё не началась.");
        if (IsGameOver) throw new InvalidOperationException("Игра уже завершена.");
        if (CurrentPlayerId != playerId) throw new InvalidOperationException("Сейчас ход другого игрока.");
    }

    private static bool IsComplete(Player player) => DicePokerScoreCalculator.AllCategories.All(player.Scores.ContainsKey);

    private static bool IsCategoryAllowed(Player player, ScoreCategory category) =>
        player.Scores.ContainsKey(category) == false &&
        (player.MandatoryComplete ? DicePokerScoreCalculator.FreeCategories.Contains(category) : DicePokerScoreCalculator.MandatoryCategories.Contains(category));

    private static PlayerBoard ToBoard(Player player) => new(
        player.Id,
        player.Name,
        player.TotalScore,
        player.MandatoryTotal,
        player.FreeTotal,
        player.Phase,
        player.MandatoryComplete,
        DicePokerScoreCalculator.AllCategories.Select(category => new ScoreEntry(
            category,
            category.DisplayName(),
            player.Scores.TryGetValue(category, out var value) ? value : null,
            IsCategoryAllowed(player, category))).ToArray(),
        player.Scores.Count > 0);

    public sealed class Player(string id, string name)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public Dictionary<ScoreCategory, int> Scores { get; } = [];
        public bool IsReady => Scores.Count > 0;
        public bool MandatoryComplete => DicePokerScoreCalculator.MandatoryCategories.All(Scores.ContainsKey);
        public GamePhase Phase => MandatoryComplete ? GamePhase.Free : GamePhase.Mandatory;
        public int MandatoryTotal => DicePokerScoreCalculator.MandatoryCategories.Sum(category => Scores.GetValueOrDefault(category));
        public int FreeTotal => DicePokerScoreCalculator.FreeCategories.Sum(category => Scores.GetValueOrDefault(category));
        public int TotalScore => Scores.Values.Sum();
    }
}
