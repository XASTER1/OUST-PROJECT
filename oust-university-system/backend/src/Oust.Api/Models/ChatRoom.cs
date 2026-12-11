namespace Oust.Api.Models;

/// <summary>روم شات: روم لكل كلية وروم لكل فرقة، والطلاب بيشوفوا روم فرقتهم وروم كليتهم فقط.</summary>
public class ChatRoom
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ChatRoomType Type { get; set; }

    public int? FacultyId { get; set; }
    public Faculty Faculty { get; set; }

    public int? LevelId { get; set; }
    public Level Level { get; set; }

    public string Description { get; set; } = string.Empty;

    public List<ChatMessage> Messages { get; set; } = new();
}
