namespace Oust.Api.Models;

/// <summary>
/// صف في شيت Data — سجل إضافي (append-only) لكل إضافة/تعديل/حذف على أي جدول.
/// ده اللي بيخلّي التغيير قابل للتتبع: مين عمله، إمتى، والقيمة القديمة والجديدة.
/// </summary>
public class DataLogEntry
{
    public int Id { get; set; }
    public DateTime EventAt { get; set; } = DateTime.UtcNow;
    public string TableName { get; set; } = string.Empty;
    public int RecordId { get; set; }

    /// <summary>Insert / Update / Delete.</summary>
    public string Action { get; set; } = string.Empty;

    public string FieldName { get; set; } = string.Empty;
    public string OldValue { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public int? ActorUserId { get; set; }
    public string ActorRole { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}
