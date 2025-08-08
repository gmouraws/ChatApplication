using ChatApplication.Core.DTOs;
using ChatApplication.Core.Entities;
using ChatApplication.Core.Interfaces;
using ChatApplication.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ChatApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatRoomsController : ControllerBase
{
    private readonly ChatDbContext _context;
    private readonly ILogger<ChatRoomsController> _logger;
    private readonly IMessageService _messageService;

    public ChatRoomsController(ChatDbContext context, ILogger<ChatRoomsController> logger, IMessageService messageService)
    {
        _context = context;
        _logger = logger;
        _messageService = messageService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ChatRoomDto>>> GetChatRooms()
    {
        try
        {
            var userId = GetCurrentUserId();
            var chatRooms = await _context.ChatRooms
                .Where(cr => cr.IsActive)
                .Select(cr => new ChatRoomDto
                {
                    Id = cr.Id,
                    Name = cr.Name,
                    Description = cr.Description,
                    CreatedAt = cr.CreatedAt,
                    UserCount = cr.ChatRoomUsers.Count(cru => cru.IsActive),
                    IsUserJoined = cr.ChatRoomUsers.Any(cru => cru.UserId == userId && cru.IsActive)
                })
                .ToListAsync();

            return Ok(chatRooms);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat rooms");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ChatRoomDto>> GetChatRoom(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var chatRoom = await _context.ChatRooms
                .Where(cr => cr.Id == id && cr.IsActive)
                .Select(cr => new ChatRoomDto
                {
                    Id = cr.Id,
                    Name = cr.Name,
                    Description = cr.Description,
                    CreatedAt = cr.CreatedAt,
                    UserCount = cr.ChatRoomUsers.Count(cru => cru.IsActive),
                    IsUserJoined = cr.ChatRoomUsers.Any(cru => cru.UserId == userId && cru.IsActive)
                })
                .FirstOrDefaultAsync();

            if (chatRoom == null)
            {
                return NotFound("Chat room not found");
            }

            return Ok(chatRoom);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat room {ChatRoomId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpPost]
    public async Task<ActionResult<ChatRoomDto>> CreateChatRoom(CreateChatRoomDto createChatRoomDto)
    {
        try
        {
            var existingRoom = await _context.ChatRooms
                .FirstOrDefaultAsync(cr => cr.Name == createChatRoomDto.Name && cr.IsActive);

            if (existingRoom != null)
            {
                return BadRequest("A chat room with this name already exists");
            }

            var chatRoom = new ChatRoom
            {
                Name = createChatRoomDto.Name,
                Description = createChatRoomDto.Description,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.ChatRooms.Add(chatRoom);
            await _context.SaveChangesAsync();

            var chatRoomDto = new ChatRoomDto
            {
                Id = chatRoom.Id,
                Name = chatRoom.Name,
                Description = chatRoom.Description,
                CreatedAt = chatRoom.CreatedAt,
                UserCount = 0,
                IsUserJoined = false
            };

            _logger.LogInformation("Chat room {ChatRoomName} created successfully", chatRoom.Name);
            return CreatedAtAction(nameof(GetChatRoom), new { id = chatRoom.Id }, chatRoomDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating chat room");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpPost("{id}/join")]
    public async Task<IActionResult> JoinChatRoom(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var chatRoom = await _context.ChatRooms.FindAsync(id);

            if (chatRoom == null || !chatRoom.IsActive)
            {
                return NotFound("Chat room not found");
            }

            var existingMembership = await _context.ChatRoomUsers
                .FirstOrDefaultAsync(cru => cru.UserId == userId && cru.ChatRoomId == id);

            if (existingMembership != null)
            {
                if (existingMembership.IsActive)
                {
                    return BadRequest("User is already a member of this chat room");
                }
                else
                {
                    existingMembership.IsActive = true;
                    existingMembership.JoinedAt = DateTime.UtcNow;
                }
            }
            else
            {
                var chatRoomUser = new ChatRoomUser
                {
                    UserId = userId,
                    ChatRoomId = id,
                    JoinedAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.ChatRoomUsers.Add(chatRoomUser);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} joined chat room {ChatRoomId}", userId, id);
            return Ok(new { message = "Successfully joined chat room" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error joining chat room {ChatRoomId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpPost("{id}/leave")]
    public async Task<IActionResult> LeaveChatRoom(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var membership = await _context.ChatRoomUsers
                .FirstOrDefaultAsync(cru => cru.UserId == userId && cru.ChatRoomId == id && cru.IsActive);

            if (membership == null)
            {
                return BadRequest("User is not a member of this chat room");
            }

            membership.IsActive = false;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} left chat room {ChatRoomId}", userId, id);
            return Ok(new { message = "Successfully left chat room" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leaving chat room {ChatRoomId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    [HttpGet("{id}/messages")]
    public async Task<IActionResult> GetMessages(Guid id)
    {
        try
        {
            var roomExists = await _context.ChatRooms.AnyAsync(r => r.Id == id && r.IsActive);
            if (!roomExists)
            {
                return NotFound("Chat room not found");
            }

            var messages = await _messageService.GetMessagesAsync(id);
            return Ok(messages);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving messages for room {ChatRoomId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

}

