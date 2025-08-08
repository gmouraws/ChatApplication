using System.ComponentModel.DataAnnotations;

namespace ChatApplication.Core.Entities;

public class StockQuote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    [StringLength(20)]
    public string Symbol { get; set; } = string.Empty;
    
    public decimal Price { get; set; }
    public DateTime Date { get; set; }
    public TimeSpan Time { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public long Volume { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

