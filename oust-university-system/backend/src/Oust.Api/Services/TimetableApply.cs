using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// تطبيق خطة جدول جاهزة (محسوبة برّه الخدمة) في عملية واحدة وحفظ واحد:
/// - كل سكشن في الخطة بيحدّد المقرر، اليوم، الساعة، القاعة، المعيد، وقائمة الطلبة.
/// - السكاشن الموجودة بتتحدّث، والناقصة بتتضاف، والزيادة بتتشال (لو فاضية).
/// - تسجيل الطالب بيتنقل للسكشن الجديد من غير ما يتغيّر أي حاجة تانية (الدرجات بتفضل مكانها).
/// </summary>
public static class TimetableApply
{
    public sealed class PlanSection
    {
        public int CourseId { get; set; }
        public string Day { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string Ta { get; set; } = string.Empty;
        /// <summary>كود الكلية (ENG/CS/BUS/PHR): الخدمة تختار المعيد الأقل حملًا في الكلية دي.</summary>
        public string TaFaculty { get; set; } = string.Empty;
        public List<int> Students { get; set; } = new();
    }

    public sealed class Plan
    {
        public List<PlanSection> Sections { get; set; } = new();
    }

    public static object Apply(ExcelDataContext db, Plan plan)
    {
        if (plan?.Sections == null || plan.Sections.Count == 0)
            return new { ok = false, message = "الخطة فاضية." };

        var users = db.Users.Items.ToDictionary(u => u.Username, u => u, StringComparer.OrdinalIgnoreCase);
        var courses = db.Courses.Items.ToDictionary(c => c.Id);
        var enrollments = db.Enrollments.Items
            .Where(e => e.Status == EnrollmentStatus.Enrolled)
            .GroupBy(e => (e.StudentId, e.CourseId))
            .ToDictionary(g => g.Key, g => g.First());

        var existing = db.Sections.Items.GroupBy(s => s.CourseId)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.Id).ToList());

        var created = 0;
        var updated = 0;
        var moved = 0;
        var missingStudents = 0;
        var unknownTas = new HashSet<string>();
        var taLoad = new Dictionary<int, int>();

        foreach (var group in plan.Sections.GroupBy(s => s.CourseId))
        {
            if (!courses.TryGetValue(group.Key, out var course)) continue;
            existing.TryGetValue(group.Key, out var pool);
            pool ??= new List<Section>();
            var used = new List<Section>();
            var index = 0;
            foreach (var planSection in group.OrderBy(s => s.Day).ThenBy(s => s.StartTime))
            {
                Section section;
                if (index < pool.Count)
                {
                    section = pool[index];
                    section.Day = planSection.Day;
                    section.StartTime = planSection.StartTime;
                    section.EndTime = planSection.EndTime;
                    section.Room = planSection.Room;
                    updated++;
                }
                else
                {
                    section = new Section
                    {
                        CourseId = course.Id,
                        LectureId = course.Sections.FirstOrDefault()?.LectureId ?? 0,
                        Day = planSection.Day,
                        StartTime = planSection.StartTime,
                        EndTime = planSection.EndTime,
                        Room = planSection.Room,
                        Capacity = 30
                    };
                    db.Sections.Add(section);
                    created++;
                }
                if (!string.IsNullOrWhiteSpace(planSection.Ta) && users.TryGetValue(planSection.Ta, out var named) && named.Role == UserRole.Ta)
                {
                    section.TaId = named.Id;
                }
                else
                {
                    // اختيار الخدمة: المعيد الأقل حملًا في نفس الكلية (توزيع متساوي بدون أسماء وهمية)
                    var facultyId = course.FacultyId;
                    var taPool = users.Values.Where(u => u.Role == UserRole.Ta && u.FacultyId == facultyId).OrderBy(u => u.Id).ToList();
                    if (taPool.Count > 0)
                    {
                        var chosen = taPool.OrderBy(u => taLoad.GetValueOrDefault(u.Id)).ThenBy(u => u.Id).First();
                        section.TaId = chosen.Id;
                        taLoad[chosen.Id] = taLoad.GetValueOrDefault(chosen.Id) + 1;
                    }
                    if (!string.IsNullOrWhiteSpace(planSection.Ta)) unknownTas.Add(planSection.Ta);
                }
                used.Add(section);
                index++;
            }
        }

        // نقل تسجيلات الطلبة للسكاشن الجديدة
        foreach (var group in plan.Sections.GroupBy(s => s.CourseId))
        {
            if (!courses.TryGetValue(group.Key, out var course)) continue;
            var pool = db.Sections.Items.Where(s => s.CourseId == group.Key)
                .OrderBy(s => s.Day).ThenBy(s => s.StartTime).ToList();
            var index = 0;
            foreach (var planSection in group.OrderBy(s => s.Day).ThenBy(s => s.StartTime))
            {
                if (index >= pool.Count) break;
                var target = pool[index++];
                foreach (var studentId in planSection.Students)
                {
                    if (!enrollments.TryGetValue((studentId, group.Key), out var enrollment)) { missingStudents++; continue; }
                    if (enrollment.SectionId == target.Id) continue;
                    enrollment.SectionId = target.Id;
                    moved++;
                }
            }
        }

        // بعد نقل التسجيلات: أي سكشن بقى مالهوش طلبة بيتشال
        var usedIds = new HashSet<int>(db.Enrollments.Items.Select(e => e.SectionId));
        var removed = 0;
        foreach (var section in db.Sections.Items.ToList())
        {
            if (usedIds.Contains(section.Id)) continue;
            db.Sections.Remove(section);
            removed++;
        }

        return new
        {
            ok = true,
            sectionsRemoved = removed,
            sectionsInPlan = plan.Sections.Count,
            sectionsCreated = created,
            sectionsUpdated = updated,
            enrollmentsMoved = moved,
            missingEnrollments = missingStudents,
            unknownTas = unknownTas.Take(20).ToList()
        };
    }
}
