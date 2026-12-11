using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Oust.Api.Data;
using Oust.Api.Dtos;
using Oust.Api.Models;
using Oust.Api.Services;

namespace Oust.Api.Hubs;

/// <summary>
/// شات لحظي عبر SignalR. الواجهة بتستخدم REST بشكل افتراضي (عشان تشتغل standalone)،
/// والـhub موجود لو حبيت real-time: connect على /hubs/chat?access_token=...
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    private readonly AppDbContext _db;

    public ChatHub(AppDbContext db) => _db = db;

    public Task JoinRoom(int roomId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(roomId));

    public Task LeaveRoom(int roomId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, RoomGroup(roomId));

    public async Task<ChatMessageDto> SendMessage(int roomId, string body)
    {
        var userId = Context.User.GetUserId();
        if (userId == 0 || string.IsNullOrWhiteSpace(body))
            throw new HubException("رسالة غير صالحة.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) throw new HubException("المستخدم غير موجود.");

        var message = new ChatMessage
        {
            RoomId = roomId,
            SenderId = user.Id,
            Body = body.Trim(),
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
            Mine = false
        };

        await Clients.Group(RoomGroup(roomId)).SendAsync("message", dto);
        return dto;
    }

    private static string RoomGroup(int roomId) => $"room-{roomId}";
}
