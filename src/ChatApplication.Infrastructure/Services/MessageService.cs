using ChatApplication.Core.DTOs;
using ChatApplication.Core.Entities;
using ChatApplication.Core.Interfaces;
using ChatApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.Infrastructure.Services;

public class MessageService : IMessageService
{
    private readonly ChatDbContext _context;

    public MessageService(ChatDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ChatRoomDto>> GetChatRoomsAsync()
    {
        var chatRooms = await _context.ChatRooms
            .Select(cr => new ChatRoomDto
            {
                Id = cr.Id,
                Name = cr.Name
            })
            .ToListAsync();

        if (!chatRooms.Any())
        {
            var defaultRoom = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = "General",
                CreatedAt = DateTime.UtcNow
            };

            _context.ChatRooms.Add(defaultRoom);
            await _context.SaveChangesAsync();

            chatRooms.Add(new ChatRoomDto
            {
                Id = defaultRoom.Id,
                Name = defaultRoom.Name
            });
        }

        return chatRooms;
    }

    public async Task<ChatRoomDto> CreateChatRoomAsync(string name, Guid userId)
    {
        var chatRoom = new ChatRoom
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTime.UtcNow
        };

        _context.ChatRooms.Add(chatRoom);
        await _context.SaveChangesAsync();

        return new ChatRoomDto
        {
            Id = chatRoom.Id,
            Name = chatRoom.Name
        };
    }

    public async Task<IEnumerable<MessageDto>> GetMessagesAsync(Guid chatRoomId)
    {
        var messages = await _context.Messages
            .Where(m => m.ChatRoomId == chatRoomId)
            .OrderByDescending(m => m.Timestamp)
            .Take(50)
            .OrderBy(m => m.Timestamp)
            .Include(m => m.User)
            .Select(m => new MessageDto
            {
                Id = m.Id,
                Content = m.Content,
                Timestamp = m.Timestamp,
                UserName = m.User.Email ?? "Unknown",
                ChatRoomId = m.ChatRoomId
            })
            .ToListAsync();

        return messages;
    }

    public async Task<MessageDto> AddMessageAsync(Guid chatRoomId, Guid userId, string content)
    {
        var message = new Message
        {
            Id = Guid.NewGuid(),
            Content = content,
            ChatRoomId = chatRoomId,
            UserId = userId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        var user = await _context.Users.FindAsync(userId);

        return new MessageDto
        {
            Id = message.Id,
            Content = message.Content,
            Timestamp = message.Timestamp,
            UserName = user?.Email ?? "Unknown",
            ChatRoomId = message.ChatRoomId
        };
    }

    public async Task<ChatRoom> GetChatRoomByIdAsync(Guid chatRoomId)
    {
        return await _context.ChatRooms.FindAsync(chatRoomId);
    }
}
