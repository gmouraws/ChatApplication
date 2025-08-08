using System.ComponentModel.DataAnnotations;

namespace ChatApplication.Core.Entities;

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    [StringLength(1000)]
    public string Content { get; set; } = string.Empty;
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public bool IsFromBot { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
    
    // Foreign keys
    public Guid UserId { get; set; }
    public Guid ChatRoomId { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual ChatRoom ChatRoom { get; set; } = null!;
}

