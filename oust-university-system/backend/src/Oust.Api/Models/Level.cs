namespace Oust.Api.Models;

/// <summary>فرقة داخل كلية (1..4). لكل فرقة مقرراتها وطلابها وروم شات خاص بها.</summary>
public class Level
{
    public int Id { get; set; }
    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; }

    /// <summary>رقم الفرقة: 1 = الأولى … 4 = الرابعة.</summary>
    public int Number { get; set; }
    public string NameAr { get; set; } = string.Empty;

    public List<AppUser> Students { get; set; } = new();
    public List<ChatRoom> ChatRooms { get; set; } = new();
}
