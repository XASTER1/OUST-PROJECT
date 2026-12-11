namespace Oust.Api.Models;

/// <summary>كلية (هندسة / حاسبات ومعلومات / أعمال / صيدلة). كل كلية معزولة عن غيرها.</summary>
public class Faculty
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;

    public List<Level> Levels { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
    public List<AppUser> Users { get; set; } = new();
    public List<ChatRoom> ChatRooms { get; set; } = new();
}
