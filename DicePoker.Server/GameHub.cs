using DicePoker.Shared;
using Microsoft.AspNetCore.SignalR;

namespace DicePoker.Server;

public sealed class GameHub(GameRoomManager rooms) : Hub<IDicePokerClient>, IDicePokerHub
{
    private static readonly Dictionary<string, string> Connections = [];
    private static readonly object ConnectionSync = new();

    public async Task<RoomInfo> JoinRoom(string roomCode, string playerName)
    {
        var result = rooms.Join(roomCode, Context.ConnectionId, playerName);
        lock (ConnectionSync) Connections[Context.ConnectionId] = result.Game.RoomCode;
        await Groups.AddToGroupAsync(Context.ConnectionId, result.Game.RoomCode);
        await BroadcastState(result.Game);
        return GameRoomManager.Room(result.Game);
    }

    public async Task LeaveRoom()
    {
        var game = GetGame();
        if (game is null) return;
        rooms.Remove(game.RoomCode, Context.ConnectionId);
        lock (ConnectionSync) Connections.Remove(Context.ConnectionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, game.RoomCode);
        if (game.Players.Count > 0) await BroadcastState(game);
    }

    public async Task StartGame()
    {
        var game = RequireGame();
        try { game.Start(); }
        catch (InvalidOperationException ex) { await Clients.Caller.Error(ex.Message); return; }
        await BroadcastState(game);
    }

    public async Task Roll(IReadOnlyList<bool> held)
    {
        var game = RequireGame();
        try { game.Roll(Context.ConnectionId, held); }
        catch (InvalidOperationException ex) { await Clients.Caller.Error(ex.Message); return; }
        await BroadcastState(game);
    }

    public async Task SelectCategory(ScoreCategory category)
    {
        var game = RequireGame();
        try { game.SelectCategory(Context.ConnectionId, category); }
        catch (InvalidOperationException ex) { await Clients.Caller.Error(ex.Message); return; }
        await BroadcastState(game);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var game = GetGame();
        if (game is not null)
        {
            rooms.Remove(game.RoomCode, Context.ConnectionId);
            if (game.Players.Count > 0) await BroadcastState(game);
        }
        lock (ConnectionSync) Connections.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    private DicePokerGame? GetGame()
    {
        lock (ConnectionSync)
            return Connections.TryGetValue(Context.ConnectionId, out var room) ? rooms.Find(room) : null;
    }

    private DicePokerGame RequireGame() => GetGame() ?? throw new HubException("Сначала подключитесь к комнате.");

    private async Task BroadcastState(DicePokerGame game)
    {
        foreach (var player in game.Players)
        {
            var connection = player.Id;
            await Clients.Client(connection).GameStateUpdated(game.StateFor(connection));
        }
        await Clients.Group(game.RoomCode).RoomUpdated(GameRoomManager.Room(game));
    }
}
