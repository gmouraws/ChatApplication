namespace ChatApplication.Core.DTOs;

public class MessageDto
{
    public Guid Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool IsFromBot { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid ChatRoomId { get; set; }
}

public class CreateMessageDto
{
    public string Content { get; set; } = string.Empty;
    public Guid ChatRoomId { get; set; }
}

public class StockRequestDto
{
    public string Symbol { get; set; } = string.Empty;
    public Guid ChatRoomId { get; set; }
    public Guid RequestId { get; set; }
}

public class StockResponseDto
{
    public string Symbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public Guid ChatRoomId { get; set; }
    public Guid RequestId { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

