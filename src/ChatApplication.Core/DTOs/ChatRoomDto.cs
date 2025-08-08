using System.ComponentModel.DataAnnotations;

namespace ChatApplication.Core.DTOs;

public class ChatRoomDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UserCount { get; set; }
    public bool IsUserJoined { get; set; }
}

public class CreateChatRoomDto
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Description { get; set; }
}

public class JoinChatRoomDto
{
    public Guid ChatRoomId { get; set; }
}

