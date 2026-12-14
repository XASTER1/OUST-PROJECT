namespace Oust.Api.Models;

/// <summary>إشعار داخل النظام للطالب (إنذار أكاديمي أو مصاريف). مفيش بريد ولا إرسال خارجي.</summary>
public class StudentNotice
{
    public int Id { get; set; }
    public int StudentId { get; set; }

    /// <summary>Warning أو Fees.</summary>
    public string Kind { get; set; } = "Warning";

    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
