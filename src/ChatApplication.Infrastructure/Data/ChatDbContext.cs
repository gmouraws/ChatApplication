using ChatApplication.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.Infrastructure.Data;

public class ChatDbContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
{
    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options)
    {
    }

    public DbSet<ChatRoom> ChatRooms { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<ChatRoomUser> ChatRoomUsers { get; set; }
    public DbSet<StockQuote> StockQuotes { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ChatRoomUser>()
            .HasKey(cru => new { cru.UserId, cru.ChatRoomId });

        builder.Entity<ChatRoomUser>()
            .HasOne(cru => cru.User)
            .WithMany(u => u.ChatRoomUsers)
            .HasForeignKey(cru => cru.UserId);

        builder.Entity<ChatRoomUser>()
            .HasOne(cru => cru.ChatRoom)
            .WithMany(cr => cr.ChatRoomUsers)
            .HasForeignKey(cru => cru.ChatRoomId);

        builder.Entity<Message>()
            .HasOne(m => m.User)
            .WithMany(u => u.Messages)
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
            .HasOne(m => m.ChatRoom)
            .WithMany(cr => cr.Messages)
            .HasForeignKey(m => m.ChatRoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Message>()
            .HasIndex(m => new { m.ChatRoomId, m.Timestamp })
            .HasDatabaseName("IX_Messages_ChatRoom_Timestamp");

        builder.Entity<StockQuote>()
            .HasIndex(sq => new { sq.Symbol, sq.CreatedAt })
            .HasDatabaseName("IX_StockQuotes_Symbol_CreatedAt");

        builder.Entity<StockQuote>()
            .Property(sq => sq.Price)
            .HasPrecision(18, 4);

        builder.Entity<StockQuote>()
            .Property(sq => sq.Open)
            .HasPrecision(18, 4);

        builder.Entity<StockQuote>()
            .Property(sq => sq.High)
            .HasPrecision(18, 4);

        builder.Entity<StockQuote>()
            .Property(sq => sq.Low)
            .HasPrecision(18, 4);

        builder.Entity<StockQuote>()
            .Property(sq => sq.Close)
            .HasPrecision(18, 4);

        // Seed default chat room
        var defaultChatRoomId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        builder.Entity<ChatRoom>().HasData(
            new ChatRoom
            {
                Id = defaultChatRoomId,
                Name = "General",
                Description = "General chat room for all users",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            }
        );
    }
}

