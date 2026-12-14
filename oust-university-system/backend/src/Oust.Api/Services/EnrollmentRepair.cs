using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// تصليح توزيع الطلبة على المقررات والسكشنات (عملية لمرة واحدة، وبايوافق من الأدمن).
///
/// المشكلة: 27 مقرر كان فيهم تسجيلات لطلبة من الفرقة اللي قبلها، فمقرر زي CS211 كان
/// بيطلع 736 طالب والفرقة نفسها 450. ده بيخلي حساب السعة والجلوس غلط.
///
/// اللي بيتعمل:
/// 1) أي تسجيل لطالب فرقته/كليته مختلفة عن المقرر بيتشال.
/// 2) درجات التسجيلات اللي اتشالت بتتشال معاها (الطالب مكانش في المقرر أصلًا).
/// 3) طلبة كل مقرر بيتوزعوا على سكشناته الموجودة بالترتيب بكودهم، كل سكشن من 25 لـ30
///    (وبحد أقصى 30)، والسكشنات الزيادة بتتشال — من غير ما نلمس مواعيد أو قاعات أو معيدين.
/// 4) صفوف الحضور بتتربط بالسكشن الجديد عن طريق الطالب + المقرر، واللي مالوش مقرر بيتشال.
///
/// apply=false = قراءة فقط وبيرجع الأرقام قبل/بعد من غير أي تغيير.
/// </summary>
public static class EnrollmentRepair
{
    private const int TargetSectionsPerCourse = 17;   // ~26-27 طالب للسكشن
    private const int MaxSectionSize = 30;
    private const int MinSectionSize = 25;

    public sealed record Result(
        int Students,
        int EnrollmentsBefore, int EnrollmentsAfter, int EnrollmentsRemoved,
        int SectionsBefore, int SectionsAfter, int SectionsRemoved,
        int GradeEntriesBefore, int GradeEntriesAfter, int GradeEntriesRemoved,
        int AttendanceBefore, int AttendanceAfter, int AttendanceRelinked, int AttendanceRemoved,
        int SectionsOver30After, int MinSectionSizeAfter, int MaxSectionSizeAfter, double AvgSectionSizeAfter,
        int CoursesWithOutsideLevelEnrollmentsAfter, int CoursesOverLevelCountAfter,
        int EnrollmentsRelinked, bool Applied);

    public static Result Run(ExcelDataContext db, bool apply)
    {
        var levelOf = db.Users.Items
            .Where(u => u.Role == UserRole.Student && u.FacultyId.HasValue && u.LevelId.HasValue)
            .ToDictionary(u => u.Id, u => (Faculty: u.FacultyId!.Value, Level: LevelNumberOf(db, u.LevelId!.Value)));
        var codeOf = db.Users.Items.Where(u => u.Role == UserRole.Student).ToDictionary(u => u.Id, u => u.Username);
        var scopeOf = db.Courses.Items.ToDictionary(c => c.Id, c => (c.FacultyId, c.LevelNumber));

        bool SameScope(int studentId, int courseId) =>
            levelOf.TryGetValue(studentId, out var st) && scopeOf.TryGetValue(courseId, out var co)
            && st.Faculty == co.FacultyId && st.Level == co.LevelNumber;

        var enrollments = db.Enrollments.Items.ToList();
        var removedEnrollments = enrollments.Where(e => !SameScope(e.StudentId, e.CourseId)).ToList();
        var removedEnrollmentIds = removedEnrollments.Select(e => e.Id).ToHashSet();
        var keptEnrollments = enrollments.Where(e => !removedEnrollmentIds.Contains(e.Id)).ToList();

        var gradeEntries = db.GradeEntries.Items.ToList();
        var removedGrades = gradeEntries.Where(g => removedEnrollmentIds.Contains(g.EnrollmentId)).ToList();
        var keptGrades = gradeEntries.Where(g => !removedEnrollmentIds.Contains(g.EnrollmentId)).ToList();

        var sections = db.Sections.Items.ToList();
        var sectionCourse = sections.ToDictionary(s => s.Id, s => s.CourseId);
        var attendance = db.Attendance.Items.ToList();

        // التوزيع الجديد
        var studentsByCourse = keptEnrollments
            .GroupBy(e => e.CourseId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct()
                .OrderBy(id => codeOf.TryGetValue(id, out var c) ? c : string.Empty, StringComparer.Ordinal).ToList());

        var keptSections = new List<Section>();
        var droppedSections = new HashSet<int>();
        var sectionOf = new Dictionary<(int Student, int Course), int>();
        foreach (var group in sections.GroupBy(s => s.CourseId))
        {
            var courseId = group.Key;
            var studs = studentsByCourse.TryGetValue(courseId, out var list) ? list : new List<int>();
            var existing = group.OrderBy(s => s.Id).ToList();
            if (studs.Count == 0)
            {
                foreach (var s in existing) droppedSections.Add(s.Id);
                continue;
            }
            var k = Math.Min(existing.Count, TargetSectionsPerCourse);
            k = Math.Max(k, (int)Math.Ceiling(studs.Count / (double)MaxSectionSize));
            k = Math.Min(k, studs.Count);
            var use = existing.Take(k).ToList();
            foreach (var s in existing.Skip(k)) droppedSections.Add(s.Id);
            var baseSize = studs.Count / k;
            var extra = studs.Count % k;
            var pos = 0;
            for (var idx = 0; idx < use.Count; idx++)
            {
                var size = baseSize + (idx < extra ? 1 : 0);
                for (var j = 0; j < size; j++) sectionOf[(studs[pos + j], courseId)] = use[idx].Id;
                pos += size;
                keptSections.Add(use[idx]);
            }
        }

        // الحضور: إعادة ربط بالسكشن الجديد
        var keptAttendance = new List<Attendance>();
        var relinked = 0;
        foreach (var row in attendance)
        {
            if (!sectionCourse.TryGetValue(row.SectionId, out var courseId)) { continue; }
            if (!sectionOf.TryGetValue((row.StudentId, courseId), out var newSection)) continue;
            if (newSection != row.SectionId) relinked++;
            keptAttendance.Add(row);
        }

        // أحجام السكشنات من التسجيلات نفسها بعد التوزيع (مش من خريطة في الذاكرة).
        var sizeMap = new Dictionary<int, int>();
        foreach (var e in keptEnrollments)
        {
            if (!sectionOf.TryGetValue((e.StudentId, e.CourseId), out var target)) continue;
            sizeMap[target] = sizeMap.TryGetValue(target, out var n) ? n + 1 : 1;
        }
        var sizes = sizeMap.Values.ToList();
        var relinkNeeded = keptEnrollments.Count(e =>
            sectionOf.TryGetValue((e.StudentId, e.CourseId), out var t) && e.SectionId != t);
        var outsideAfter = keptEnrollments.Count(e => !SameScope(e.StudentId, e.CourseId));
        var perCourse = keptEnrollments.GroupBy(e => e.CourseId).ToDictionary(g => g.Key, g => g.Count());
        var levelCount = levelOf.Values.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
        var overLevel = perCourse.Count(p => scopeOf.TryGetValue(p.Key, out var co)
            && levelCount.TryGetValue((co.FacultyId, co.LevelNumber), out var n) && p.Value > n);

        var result = new Result(
            levelOf.Count,
            enrollments.Count, keptEnrollments.Count, removedEnrollments.Count,
            sections.Count, keptSections.Count, droppedSections.Count,
            gradeEntries.Count, keptGrades.Count, removedGrades.Count,
            attendance.Count, keptAttendance.Count, relinked, attendance.Count - keptAttendance.Count,
            sizes.Count(x => x > MaxSectionSize),
            sizes.Count == 0 ? 0 : sizes.Min(),
            sizes.Count == 0 ? 0 : sizes.Max(),
            sizes.Count == 0 ? 0 : Math.Round(sizes.Average(), 1),
            outsideAfter, overLevel, relinkNeeded, apply);

        if (!apply) return result;

        foreach (var e in removedEnrollments) db.Enrollments.Remove(e);
        foreach (var g in removedGrades) db.GradeEntries.Remove(g);
        foreach (var s in sections.Where(s => droppedSections.Contains(s.Id))) db.Sections.Remove(s);
        foreach (var s in keptSections)
        {
            s.Capacity = MaxSectionSize;
            db.Sections.Update(s);
        }
        // التسجيلات نفسها لازم تشاور على السكشن الجديد، مش السكشن القديم اللي ممكن يكون اتشال.
        foreach (var e in keptEnrollments)
        {
            if (!sectionOf.TryGetValue((e.StudentId, e.CourseId), out var target)) continue;
            if (e.SectionId != target)
            {
                e.SectionId = target;
                db.Enrollments.Update(e);
            }
        }

        foreach (var row in attendance)
        {
            if (!sectionCourse.TryGetValue(row.SectionId, out var courseId)) continue;
            if (!sectionOf.TryGetValue((row.StudentId, courseId), out var newSection)) { db.Attendance.Remove(row); continue; }
            if (newSection != row.SectionId)
            {
                row.SectionId = newSection;
                db.Attendance.Update(row);
            }
        }
        db.SaveChanges();
        return result;
    }

    private static int LevelNumberOf(ExcelDataContext db, int levelId)
        => db.Levels.Items.FirstOrDefault(l => l.Id == levelId)?.Number ?? 0;
}
