namespace Oust.Api.Models;

/// <summary>رسالة داخل روم شات.</summary>
public class ChatMessage
{
    public int Id { get; set; }

    public int RoomId { get; set; }
    public ChatRoom Room { get; set; }

    public int SenderId { get; set; }
    public AppUser Sender { get; set; }

    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
