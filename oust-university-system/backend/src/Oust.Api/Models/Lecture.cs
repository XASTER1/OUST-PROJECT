namespace Oust.Api.Models;

/// <summary>
/// محاضرة: الدكتور هو اللي بيدرّسها. كل محاضرة ليها سكاشن (مجموعات) بيدرّسها المعيدين.
/// </summary>
public class Lecture
{
    public int Id { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; }

    public int DoctorId { get; set; }
    public AppUser Doctor { get; set; }

    public string Day { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public int Capacity { get; set; } = 200;

    public List<Section> Sections { get; set; } = new();
}
