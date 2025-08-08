namespace ChatApplication.Core.Entities;

public class ChatRoomUser
{
    public Guid UserId { get; set; }
    public Guid ChatRoomId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual ChatRoom ChatRoom { get; set; } = null!;
}

