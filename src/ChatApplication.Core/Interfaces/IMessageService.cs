using ChatApplication.Core.DTOs;
using ChatApplication.Core.Entities;

namespace ChatApplication.Core.Interfaces;

public interface IMessageService
{
    Task<IEnumerable<ChatRoomDto>> GetChatRoomsAsync();
    Task<ChatRoomDto> CreateChatRoomAsync(string name, Guid userId);
    Task<IEnumerable<MessageDto>> GetMessagesAsync(Guid chatRoomId);
    Task<MessageDto> AddMessageAsync(Guid chatRoomId, Guid userId, string content);
    Task<ChatRoom> GetChatRoomByIdAsync(Guid chatRoomId);
}
