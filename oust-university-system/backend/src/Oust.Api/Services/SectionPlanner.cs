using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// إعادة تقسيم السكاشن على قاعدة المستخدم: كل سكشن ≤ 30 طالب والمستهدف 25-28.
/// الطالب يفضل في نفس المقررات وبنفس الدرجات، وسطور الحضور بتتنقل معاه للسكشن الجديد
/// بدل ما تفضل معلّقة على سكشن قديم (عشان نسبته ما تتغيرش).
/// وبعد التقسيم بيتوزّع اليوم والوقت والقاعة على الأسبوع، والقاعات بأكواد الجامعة
/// {حرف الكلية}{رقم المبنى}-{الدور}{رقم القاعة}، والبدروم بحرف B بعد الشرطة.
/// </summary>
public static class SectionPlanner
{
    public const int MaxPerSection = 30;
    public const int TargetPerSection = 28;

    private static readonly string[] Days = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };
    private static readonly (string Start, string End)[] Slots =
    {
        ("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"),
        ("12:30", "14:00"), ("14:00", "15:30"), ("15:30", "17:00")
    };

    private static string Prefix(string? facultyCode) => (facultyCode ?? "").ToUpperInvariant() switch
    {
        "ENG" => "E",
        "BUS" => "B",
        "PHR" => "P",
        _ => "C"
    };

    public static object Regenerate(ExcelDataContext db, bool apply)
    {
        var before = Summarize(db);

        // ---------- 1) حساب الخطة وتوزيع الطلاب على السكاشن ----------
        // فهرسة الحضور بالسكشن مرة واحدة بدل ما نلف على كل السطور لكل مقرر
        var attendanceBySection = db.Attendance.Items.GroupBy(a => a.SectionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var created = new List<Section>();
        var surplus = new List<Section>();
        var moveAttendance = new Dictionary<int, int>();   // attendanceId -> new sectionId
        var perCourse = new List<(string Code, int Students, int Sections)>();

        foreach (var course in db.Courses.Items.OrderBy(c => c.Id))
        {
            var current = db.Sections.Items.Where(s => s.CourseId == course.Id).OrderBy(s => s.Id).ToList();
            if (current.Count == 0) continue;

            var students = db.Enrollments.Items.Where(e => e.CourseId == course.Id).OrderBy(e => e.Id).ToList();
            var count = students.Count;
            var needed = Math.Max(1, (int)Math.Ceiling(count / (double)TargetPerSection));
            while (count > needed * MaxPerSection) needed++;

            while (current.Count < needed)
            {
                var template = current[current.Count - 1];
                var extra = new Section
                {
                    CourseId = template.CourseId,
                    LectureId = template.LectureId,
                    TaId = template.TaId,
                    Day = template.Day,
                    StartTime = template.StartTime,
                    EndTime = template.EndTime,
                    Room = template.Room,
                    Capacity = MaxPerSection
                };
                created.Add(extra);
                current.Add(extra);
            }
            for (var i = needed; i < current.Count; i++) surplus.Add(current[i]);

            var keep = current.Take(needed).ToList();
            foreach (var section in keep) section.Capacity = MaxPerSection;

            var oldIds = current.Select(s => s.Id).ToHashSet();
            var studentToSection = new Dictionary<int, int>();
            var baseSize = count / needed;
            var remainder = count % needed;
            var index = 0;
            for (var s = 0; s < needed; s++)
            {
                var size = baseSize + (s < remainder ? 1 : 0);
                for (var k = 0; k < size && index < students.Count; k++, index++)
                {
                    students[index].SectionId = keep[s].Id;
                    studentToSection[students[index].StudentId] = keep[s].Id;
                }
            }

            foreach (var sectionId in oldIds)
            {
                if (!attendanceBySection.TryGetValue(sectionId, out var rows)) continue;
                foreach (var row in rows)
                    if (studentToSection.TryGetValue(row.StudentId, out var target)) moveAttendance[row.Id] = target;
            }

            perCourse.Add((course.Code, count, needed));
        }

        if (apply)
        {
            foreach (var section in created) db.Sections.Add(section);
            foreach (var section in surplus)
            {
                if (!db.Enrollments.Items.Any(e => e.SectionId == section.Id)) db.Sections.Remove(section);
            }
            foreach (var row in db.Attendance.Items)
            {
                if (moveAttendance.TryGetValue(row.Id, out var target)) row.SectionId = target;
            }
        }

        // ---------- 2) الأيام والمواعيد والقاعات ----------
        var facultyByCourse = db.Courses.Items.ToDictionary(c => c.Id, c => c.FacultyId);
        var facultyCodeById = db.Faculties.Items.ToDictionary(f => f.Id, f => f.Code);
        var allSections = db.Sections.Items.ToList();

        var roomPools = new Dictionary<int, List<string>>();
        foreach (var faculty in db.Faculties.Items)
        {
            var prefix = Prefix(faculty.Code);
            var pool = new List<string>();
            if (prefix == "C")
            {
                pool.AddRange(new[]
                {
                    "C2-002", "C2-004", "C2-005", "C2-006", "C2-101", "C2-102", "C2-103", "C2-104",
                    "C2-105", "C2-204", "C2-205", "C2-B05", "C3-001", "C3-008", "C3-101", "C3-106",
                    "C3-108", "C3-201", "C3-206"
                });
            }
            foreach (var building in new[] { 1, 2, 3 })
                foreach (var floor in new[] { "0", "1", "2", "B" })
                    for (var n = 1; n <= 14; n++)
                        pool.Add($"{prefix}{building}-{floor}{n:00}");
            roomPools[faculty.Id] = pool.Distinct().ToList();
        }

        var hallPools = new Dictionary<int, List<string>>();
        foreach (var faculty in db.Faculties.Items)
        {
            var prefix = Prefix(faculty.Code);
            var halls = new List<string>();
            foreach (var building in new[] { 1, 2, 3 })
                for (var n = 1; n <= 25; n++) halls.Add($"{prefix}{building}-3{n:00}");
            hallPools[faculty.Id] = halls;
        }

        var roomBusy = new HashSet<string>();
        var studentBusy = new HashSet<string>();

        if (apply)
        {
            // مدرجات: نفس القاعدة، الدور الثالث
            var hallRotation = new Dictionary<int, int>();
            foreach (var lecture in db.Lectures.Items.OrderBy(l => l.Id))
            {
                if (!facultyByCourse.TryGetValue(lecture.CourseId, out var facultyId)) continue;
                var pool = hallPools[facultyId];
                var rotation = hallRotation.TryGetValue(facultyId, out var r) ? r : 0;
                for (var offset = 0; offset < pool.Count; offset++)
                {
                    var idx = (rotation + offset) % pool.Count;
                    var candidate = pool[idx];
                    if (roomBusy.Contains($"{candidate}|{lecture.Day}|{lecture.StartTime}")) continue;
                    lecture.Room = candidate;
                    hallRotation[facultyId] = idx + 1;
                    break;
                }
                roomBusy.Add($"{lecture.Room}|{lecture.Day}|{lecture.StartTime}");
            }

            // حجز أوقات المحاضرات للطلاب
            var lecturesById = db.Lectures.Items.ToDictionary(l => l.Id);
            var enrollmentsBySection = db.Enrollments.Items.GroupBy(e => e.SectionId)
                .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct().ToList());
            foreach (var section in allSections)
            {
                if (!lecturesById.TryGetValue(section.LectureId, out var lecture)) continue;
                if (!enrollmentsBySection.TryGetValue(section.Id, out var students)) continue;
                foreach (var studentId in students)
                    studentBusy.Add($"{studentId}|{lecture.Day}|{lecture.StartTime}");
            }

            var sectionRotation = new Dictionary<int, int>();
            var roomRotation = new Dictionary<int, int>();
            foreach (var section in allSections.OrderBy(s => s.CourseId).ThenBy(s => s.Id))
            {
                if (!facultyByCourse.TryGetValue(section.CourseId, out var facultyId)) continue;
                var pool = roomPools[facultyId];
                var students = enrollmentsBySection.TryGetValue(section.Id, out var list) ? list : new List<int>();
                var rot = sectionRotation.TryGetValue(facultyId, out var r2) ? r2 : 0;
                var placed = false;

                for (var attempt = 0; attempt < Days.Length * Slots.Length; attempt++)
                {
                    var idx = (rot + attempt) % (Days.Length * Slots.Length);
                    var day = Days[idx / Slots.Length];
                    var slot = Slots[idx % Slots.Length];
                    if (students.Any(id => studentBusy.Contains($"{id}|{day}|{slot.Start}"))) continue;
                    section.Day = day;
                    section.StartTime = slot.Start;
                    section.EndTime = slot.End;
                    sectionRotation[facultyId] = idx + 1;
                    placed = true;
                    break;
                }
                if (!placed) continue;

                var rrot = roomRotation.TryGetValue(facultyId, out var r3) ? r3 : 0;
                for (var offset = 0; offset < pool.Count; offset++)
                {
                    var idx = (rrot + offset) % pool.Count;
                    var candidate = pool[idx];
                    if (roomBusy.Contains($"{candidate}|{section.Day}|{section.StartTime}")) continue;
                    section.Room = candidate;
                    roomRotation[facultyId] = idx + 1;
                    break;
                }
                roomBusy.Add($"{section.Room}|{section.Day}|{section.StartTime}");
                foreach (var studentId in students)
                    studentBusy.Add($"{studentId}|{section.Day}|{section.StartTime}");
            }

            // ---------- 3) توزيع المعيدين ----------
            var tasByFaculty = db.Users.Items
                .Where(u => u.Role == UserRole.Ta && u.FacultyId.HasValue)
                .GroupBy(u => u.FacultyId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(u => u.Id).OrderBy(id => id).ToList());
            var taLoad = tasByFaculty.SelectMany(kv => kv.Value).ToDictionary(id => id, _ => 0);

            // خفاجي يفضل على سكاشن مادة هياكل البيانات (CS211) — أول 4 سكاشن منها
            const int khafagyId = 8;
            var dataStructures = db.Courses.Items.FirstOrDefault(c => c.Code == "CS211");
            var kept = 0;
            if (dataStructures != null)
            {
                foreach (var section in db.Sections.Items.Where(s => s.CourseId == dataStructures.Id).OrderBy(s => s.Id))
                {
                    if (kept >= 4) break;
                    section.TaId = khafagyId;
                    taLoad[khafagyId] = taLoad.TryGetValue(khafagyId, out var l0) ? l0 + 1 : 1;
                    kept++;
                }
            }

            foreach (var section in db.Sections.Items.OrderBy(s => s.CourseId).ThenBy(s => s.Id))
            {
                if (section.TaId == khafagyId) continue;
                if (!facultyByCourse.TryGetValue(section.CourseId, out var facultyId)) continue;
                if (!tasByFaculty.TryGetValue(facultyId, out var tas) || tas.Count == 0) continue;
                var best = tas.OrderBy(id => taLoad.TryGetValue(id, out var load) ? load : 0).ThenBy(id => id).First();
                section.TaId = best;
                taLoad[best] = (taLoad.TryGetValue(best, out var l) ? l : 0) + 1;
            }
        }

        var after = apply ? Summarize(db) : null;
        return new { applied = apply, before, after, courses = perCourse.Count };
    }

    /// <summary>ملخص أحجام السكاشن: أصغر وأكبر ومتوسط، وعدد السكاشن الفاضية.</summary>
    public static object Summarize(ExcelDataContext db)
    {
        var counts = db.Enrollments.Items
            .GroupBy(e => e.SectionId)
            .ToDictionary(g => g.Key, g => g.Count());
        var sizes = db.Sections.Items
            .Select(s => counts.TryGetValue(s.Id, out var c) ? c : 0)
            .ToList();

        return new
        {
            sections = db.Sections.Items.Count,
            enrollments = db.Enrollments.Items.Count,
            students = db.Users.Items.Count(u => u.Role == UserRole.Student),
            empty = sizes.Count(x => x == 0),
            min = sizes.Count == 0 ? 0 : sizes.Min(),
            max = sizes.Count == 0 ? 0 : sizes.Max(),
            average = sizes.Count == 0 ? 0 : Math.Round(sizes.Average(), 1),
            over30 = sizes.Count(x => x > MaxPerSection)
        };
    }
}
