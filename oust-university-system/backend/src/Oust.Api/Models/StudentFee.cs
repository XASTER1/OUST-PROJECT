namespace Oust.Api.Models;

/// <summary>
/// حالة المصاريف الدراسية لطالب. الافتراضي إن الكل «مدفوع» — بنخزّن الحالة
/// لما الأدمن يغيّرها بس، من غير أي مبالغ في النظام.
/// </summary>
public class StudentFee
{
    public int Id { get; set; }
    public int StudentId { get; set; }

    /// <summary>Paid أو Unpaid.</summary>
    public string Status { get; set; } = "Paid";

    public int UpdatedById { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
