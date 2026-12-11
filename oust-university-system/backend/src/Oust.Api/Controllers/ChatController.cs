using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ChatHistoryCache _cache;

    public ChatController(AppDbContext db, ChatHistoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    /// <summary>الرومات المتاحة للمستخدم: الطالب بيشوف روم كليته وروم فرقته فقط.</summary>
    [HttpGet("rooms")]
    public async Task<ActionResult<List<ChatRoomDto>>> Rooms()
    {
        var userId = User.GetUserId();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var query = _db.ChatRooms
            .Include(r => r.Messages).ThenInclude(m => m.Sender)
            .AsQueryable();

        if (user.Role == UserRole.Student)
        {
            query = query.Where(r => r.FacultyId == user.FacultyId &&
                                     (r.Type == ChatRoomType.Faculty || r.LevelId == user.LevelId));
        }
        else if (user.Role != UserRole.Admin)
        {
            query = query.Where(r => r.FacultyId == user.FacultyId);
        }

        var rooms = await query.OrderBy(r => r.Id).ToListAsync();

        return Ok(rooms.Select(room =>
        {
            var last = room.Messages.OrderByDescending(m => m.SentAt).FirstOrDefault();
            return new ChatRoomDto
            {
                Id = room.Id,
                Name = room.Name,
                Type = room.Type.ToString().ToLowerInvariant(),
                Description = room.Description,
                MessageCount = room.Messages.Count,
                LastMessage = last == null ? null : new LastMessageDto
                {
                    Body = last.Body,
                    SenderName = last.Sender?.FullName ?? string.Empty,
                    SentAt = last.SentAt
                }
            };
        }).ToList());
    }

    /// <summary>
    /// رسائل الروم. الترتيب: الكاش (SinglyLinkedList لآخر 50 رسالة) الأول،
    /// ولو الروم مش معمّر في الكاش بنقرأ من الداتابيز ونعمّر الكاش.
    /// </summary>
    [HttpGet("rooms/{id:int}/messages")]
    public async Task<ActionResult<List<ChatMessageDto>>> Messages(int id)
    {
        var userId = User.GetUserId();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var room = await _db.ChatRooms.FirstOrDefaultAsync(r => r.Id == id);
        if (room == null) return NotFound(new { message = "الروم غير موجود." });
        if (!CanAccess(user, room)) return Forbid();

        if (_cache.TryGetRecent(id, out var cached))
        {
            Response.Headers["X-Chat-Source"] = "cache";
            return Ok(cached.Select(message => WithMine(message, userId)).ToList());
        }

        var messages = await _db.ChatMessages
            .Include(m => m.Sender)
            .Where(m => m.RoomId == id)
            .OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id)
            .Take(ChatHistoryCache.CapacityPerRoom)
            .ToListAsync();

        var dtos = messages
            .OrderBy(m => m.SentAt).ThenBy(m => m.Id)
            .Select(ToDto)
            .ToList();

        _cache.Warm(id, dtos);
        Response.Headers["X-Chat-Source"] = "database";
        return Ok(dtos.Select(message => WithMine(message, userId)).ToList());
    }

    [HttpPost("rooms/{id:int}/messages")]
    public async Task<ActionResult<ChatMessageDto>> Send(int id, [FromBody] SendMessageRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "الرسالة فاضية." });

        var body = request.Body.Trim();
        if (body.Length > 1000) return BadRequest(new { message = "الرسالة أطول من 1000 حرف." });

        var userId = User.GetUserId();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Unauthorized();

        var room = await _db.ChatRooms.FirstOrDefaultAsync(r => r.Id == id);
        if (room == null) return NotFound(new { message = "الروم غير موجود." });
        if (!CanAccess(user, room)) return Forbid();

        var message = new ChatMessage
        {
            RoomId = room.Id,
            SenderId = user.Id,
            Body = body,
            SentAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();

        var dto = new ChatMessageDto
        {
            Id = message.Id,
            RoomId = message.RoomId,
            SenderId = user.Id,
            SenderName = user.FullName,
            SenderRole = user.Role.ToString(),
            Body = message.Body,
            SentAt = message.SentAt,
            Mine = true
        };

        _cache.Add(dto);
        return Ok(dto);
    }

    private static ChatMessageDto ToDto(ChatMessage message) => new()
    {
        Id = message.Id,
        RoomId = message.RoomId,
        SenderId = message.SenderId,
        SenderName = message.Sender?.FullName ?? string.Empty,
        SenderRole = message.Sender?.Role.ToString() ?? string.Empty,
        Body = message.Body,
        SentAt = message.SentAt,
        Mine = false
    };

    private static ChatMessageDto WithMine(ChatMessageDto message, int userId) => new()
    {
        Id = message.Id,
        RoomId = message.RoomId,
        SenderId = message.SenderId,
        SenderName = message.SenderName,
        SenderRole = message.SenderRole,
        Body = message.Body,
        SentAt = message.SentAt,
        Mine = message.SenderId == userId
    };

    private static bool CanAccess(AppUser user, ChatRoom room)
    {
        if (user.Role == UserRole.Admin) return true;
        if (room.FacultyId != user.FacultyId) return false;
        if (user.Role == UserRole.Student && room.Type == ChatRoomType.Level && room.LevelId != user.LevelId)
            return false;
        return true;
    }
}
