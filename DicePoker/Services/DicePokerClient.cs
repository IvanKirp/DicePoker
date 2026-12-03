using DicePoker.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace DicePoker.Services;

public sealed class DicePokerClient : IAsyncDisposable
{
    private readonly NavigationManager navigation;
    private HubConnection? connection;
    private string? roomCode;

    public GameState? State { get; private set; }
    public RoomInfo? Room { get; private set; }
    public string? ErrorMessage { get; private set; }
    public event Action? Changed;

    public DicePokerClient(NavigationManager navigation) => this.navigation = navigation;

    public async Task JoinAsync(string room, string name)
    {
        await EnsureConnection();
        roomCode = room.Trim().ToUpperInvariant();
        Room = await connection!.InvokeAsync<RoomInfo>(nameof(IDicePokerHub.JoinRoom), roomCode, name);
        ErrorMessage = null;
        Changed?.Invoke();
    }

    public Task StartAsync() => connection!.InvokeAsync(nameof(IDicePokerHub.StartGame));

    public Task RollAsync(IReadOnlyList<bool> held) => connection!.InvokeAsync(nameof(IDicePokerHub.Roll), held);

    public Task SelectCategoryAsync(ScoreCategory category) => connection!.InvokeAsync(nameof(IDicePokerHub.SelectCategory), category);

    public async Task LeaveAsync()
    {
        if (connection is not null) await connection.InvokeAsync(nameof(IDicePokerHub.LeaveRoom));
        State = null;
        Room = null;
        Changed?.Invoke();
    }

    private async Task EnsureConnection()
    {
        if (connection is not null) return;
        connection = new HubConnectionBuilder()
            .WithUrl(navigation.ToAbsoluteUri("gamehub"))
            .WithAutomaticReconnect()
            .Build();
        connection.On<GameState>(nameof(IDicePokerClient.GameStateUpdated), state =>
        {
            State = state;
            ErrorMessage = null;
            Changed?.Invoke();
        });
        connection.On<RoomInfo>(nameof(IDicePokerClient.RoomUpdated), room =>
        {
            Room = room;
            Changed?.Invoke();
        });
        connection.On<string>(nameof(IDicePokerClient.Error), error =>
        {
            ErrorMessage = error;
            Changed?.Invoke();
        });
        await connection.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (connection is not null) await connection.DisposeAsync();
    }
}
