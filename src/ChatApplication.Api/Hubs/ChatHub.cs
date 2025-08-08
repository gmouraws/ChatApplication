using ChatApplication.Core.DTOs;
using System.Security.Claims;
using ChatApplication.Core.Interfaces;
using ChatApplication.Infrastructure.Services;
using Microsoft.AspNetCore.SignalR;

namespace ChatApplication.Api.Hubs;

public class ChatHub : Hub
{
    private readonly ILogger<ChatHub> _logger;
    private readonly IStockRequestPublisher _stockPublisher;
    private readonly IMessageService _messageService;

    public ChatHub(ILogger<ChatHub> logger, IStockRequestPublisher stockPublisher, IMessageService messageService)
    {
        _logger = logger;
        _stockPublisher = stockPublisher;
        _messageService = messageService;
    }

    public async Task JoinRoom(string roomId)
    {
        _logger.LogInformation("JoinRoom called with roomId: {RoomId}", roomId);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"ChatRoom_{roomId}");
        await Clients.Group($"ChatRoom_{roomId}").SendAsync("UserJoined", "User");
    }

    public async Task LeaveRoom(string roomId)
    {
        _logger.LogInformation("LeaveRoom called with roomId: {RoomId}", roomId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ChatRoom_{roomId}");
        await Clients.Group($"ChatRoom_{roomId}").SendAsync("UserLeft", "User");
    }

    public async Task SendMessage(string roomId, string message)
    {
        if (!Guid.TryParse(roomId, out var chatRoomId))
        {
            _logger.LogWarning("Invalid roomId: {RoomId}", roomId);
            return;
        }

        var userIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            _logger.LogWarning("User ID not found in claims.");
            return;
        }

        var messageDto = await _messageService.AddMessageAsync(chatRoomId, userId, message);

        await Clients.Group($"ChatRoom_{roomId}")
            .SendAsync("ReceiveMessage", messageDto.UserName, messageDto.Content, messageDto.Timestamp);
    }

    public async Task SendStockRequest(string roomId, string symbol)
    {
        _logger.LogInformation("SendStockRequest called: {Symbol}", symbol);

        if (!Guid.TryParse(roomId, out var roomGuid))
        {
            _logger.LogWarning("Invalid roomId: {RoomId}", roomId);
            return;
        }

        await _stockPublisher.PublishStockRequestAsync(roomGuid, symbol);
    }
}
