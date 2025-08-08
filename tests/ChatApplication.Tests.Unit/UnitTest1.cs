using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using ChatApplication.Core.Interfaces;
using ChatApplication.Infrastructure.Services;
using ChatApplication.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using ChatApplication.Core.Entities;
using ChatApplication.Core.DTOs;

namespace ChatApplication.Tests.Unit;

public class MessageServiceTests
{
    private ChatDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ChatDbContext(options);
    }

    [Fact]
    public async Task GetChatRoomsAsync_ShouldReturnChatRooms_WhenChatRoomsExist()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);

        var chatRoom = new ChatRoom
        {
            Id = Guid.NewGuid(),
            Name = "Test Room",
            CreatedAt = DateTime.UtcNow
        };

        context.ChatRooms.Add(chatRoom);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetChatRoomsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("Test Room", result.First().Name);
    }

    [Fact]
    public async Task GetChatRoomsAsync_ShouldCreateDefaultRoom_WhenNoChatRoomsExist()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);

        // Act
        var result = await service.GetChatRoomsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("General", result.First().Name);
    }

    [Fact]
    public async Task CreateChatRoomAsync_ShouldCreateNewChatRoom()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);
        var userId = Guid.NewGuid();
        var roomName = "New Room";

        // Act
        var result = await service.CreateChatRoomAsync(roomName, userId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(roomName, result.Name);
        Assert.NotEqual(Guid.Empty, result.Id);

        // Verify it was saved to database
        var savedRoom = await context.ChatRooms.FindAsync(result.Id);
        Assert.NotNull(savedRoom);
        Assert.Equal(roomName, savedRoom.Name);
    }

    [Fact]
    public async Task AddMessageAsync_ShouldAddMessage_WhenValidInput()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            UserName = "test@example.com"
        };

        var chatRoom = new ChatRoom
        {
            Id = Guid.NewGuid(),
            Name = "Test Room",
            CreatedAt = DateTime.UtcNow
        };

        context.Users.Add(user);
        context.ChatRooms.Add(chatRoom);
        await context.SaveChangesAsync();

        var messageContent = "Test message";

        // Act
        var result = await service.AddMessageAsync(chatRoom.Id, user.Id, messageContent);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(messageContent, result.Content);
        Assert.Equal(user.Email, result.UserName);
        Assert.Equal(chatRoom.Id, result.ChatRoomId);

        // Verify it was saved to database
        var savedMessage = await context.Messages.FindAsync(result.Id);
        Assert.NotNull(savedMessage);
        Assert.Equal(messageContent, savedMessage.Content);
    }

    [Fact]
    public async Task GetMessagesAsync_ShouldReturnMessages_WhenMessagesExist()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            UserName = "test@example.com"
        };

        var chatRoom = new ChatRoom
        {
            Id = Guid.NewGuid(),
            Name = "Test Room",
            CreatedAt = DateTime.UtcNow
        };

        var message = new Message
        {
            Id = Guid.NewGuid(),
            Content = "Test message",
            ChatRoomId = chatRoom.Id,
            UserId = user.Id,
            Timestamp = DateTime.UtcNow
        };

        context.Users.Add(user);
        context.ChatRooms.Add(chatRoom);
        context.Messages.Add(message);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetMessagesAsync(chatRoom.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("Test message", result.First().Content);
        Assert.Equal(user.Email, result.First().UserName);
    }

    [Fact]
    public async Task GetMessagesAsync_ShouldReturnEmpty_WhenNoMessagesExist()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);
        var chatRoomId = Guid.NewGuid();

        // Act
        var result = await service.GetMessagesAsync(chatRoomId);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetChatRoomByIdAsync_ShouldReturnChatRoom_WhenExists()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);

        var chatRoom = new ChatRoom
        {
            Id = Guid.NewGuid(),
            Name = "Test Room",
            CreatedAt = DateTime.UtcNow
        };

        context.ChatRooms.Add(chatRoom);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetChatRoomByIdAsync(chatRoom.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(chatRoom.Id, result.Id);
        Assert.Equal(chatRoom.Name, result.Name);
    }

    [Fact]
    public async Task GetChatRoomByIdAsync_ShouldReturnNull_WhenNotExists()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var service = new MessageService(context);
        var nonExistentId = Guid.NewGuid();

        // Act
        var result = await service.GetChatRoomByIdAsync(nonExistentId);

        // Assert
        Assert.Null(result);
    }
}
