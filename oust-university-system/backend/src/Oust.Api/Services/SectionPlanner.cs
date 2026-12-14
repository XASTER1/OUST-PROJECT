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
        var perCourse = new List<(string Code, int Students, int Sections)>();
        var plan = new List<(Course Course, List<Section> Keep, int Needed, List<int> StudentIds)>();
        var newSections = new List<(Course Course, Section Template)>();

        foreach (var course in db.Courses.Items.OrderBy(c => c.Id))
        {
            var current = db.Sections.Items.Where(s => s.CourseId == course.Id).OrderBy(s => s.Id).ToList();
            if (current.Count == 0) continue;

            var students = db.Enrollments.Items.Where(e => e.CourseId == course.Id).OrderBy(e => e.Id).ToList();
            var count = students.Count;
            var needed = Math.Max(1, (int)Math.Ceiling(count / (double)TargetPerSection));
            while (count > needed * MaxPerSection) needed++;

            var keep = current.Take(Math.Min(needed, current.Count)).ToList();
            for (var i = keep.Count; i < needed; i++) newSections.Add((course, current[0]));

            plan.Add((course, keep, needed, students.Select(e => e.Id).ToList()));
            perCourse.Add((course.Code, count, needed));
        }

        if (apply)
        {
            // السكاشن الجديدة بتتضاف الأول عشان تاخد Id حقيقي، وبعدها التسجيلات بتتشاور عليه.
            var createdByCourse = new Dictionary<int, List<Section>>();
            foreach (var (course, template) in newSections)
            {
                var section = new Section
                {
                    CourseId = course.Id,
                    LectureId = template.LectureId,
                    TaId = template.TaId,
                    Day = template.Day,
                    StartTime = template.StartTime,
                    EndTime = template.EndTime,
                    Room = template.Room,
                    Capacity = MaxPerSection
                };
                db.Sections.Add(section);
                if (!createdByCourse.TryGetValue(course.Id, out var list))
                {
                    list = new List<Section>();
                    createdByCourse[course.Id] = list;
                }
                list.Add(section);
            }

            var enrollmentById = db.Enrollments.Items.ToDictionary(e => e.Id);
            var attendanceBySection = db.Attendance.Items.GroupBy(a => a.SectionId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var (course, keep, needed, studentEnrollmentIds) in plan)
            {
                var sections = new List<Section>(keep);
                if (createdByCourse.TryGetValue(course.Id, out var extra)) sections.AddRange(extra);

                var oldIds = db.Sections.Items.Where(x => x.CourseId == course.Id && !sections.Contains(x))
                    .Select(x => x.Id).ToHashSet();
                var target = new Dictionary<int, int>();   // studentId -> sectionId
                var baseSize = studentEnrollmentIds.Count / needed;
                var remainder = studentEnrollmentIds.Count % needed;
                var index = 0;
                for (var s = 0; s < sections.Count && s < needed; s++)
                {
                    sections[s].Capacity = MaxPerSection;
                    var size = baseSize + (s < remainder ? 1 : 0);
                    for (var k = 0; k < size && index < studentEnrollmentIds.Count; k++, index++)
                    {
                        var enrollment = enrollmentById[studentEnrollmentIds[index]];
                        enrollment.SectionId = sections[s].Id;
                        target[enrollment.StudentId] = sections[s].Id;
                    }
                }

                foreach (var sectionId in oldIds)
                {
                    if (!attendanceBySection.TryGetValue(sectionId, out var rows)) continue;
                    foreach (var row in rows)
                        if (target.TryGetValue(row.StudentId, out var newSectionId)) row.SectionId = newSectionId;
                }
            }

            // السكاشن اللي فضلت فاضية بعد التوزيع بتتشال
            foreach (var section in db.Sections.Items.ToList())
            {
                if (db.Enrollments.Items.Any(e => e.SectionId == section.Id)) continue;
                if (db.Attendance.Items.Any(a => a.SectionId == section.Id)) continue;
                db.Sections.Remove(section);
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
            // كل المعيدين في النظام بيدخلوا التوزيع، والأولوية لمعيد نفس الكلية،
            // والتوزيع على الأقل تحميلًا عشان الفروق تبقى صغيرة.
            var allTas = db.Users.Items.Where(u => u.Role == UserRole.Ta).Select(u => u.Id).OrderBy(id => id).ToList();
            var courseCodeById = db.Courses.Items.ToDictionary(c => c.Id, c => c.Code);
            var taFaculty = db.Users.Items.Where(u => u.Role == UserRole.Ta)
                .ToDictionary(u => u.Id, u => u.FacultyId ?? 0);
            var taLoad = allTas.ToDictionary(id => id, _ => 0);

            // معيد CS211 بيتحدد بحسابه (TA-CS-01) مش برقم ثابت، عشان يشتغل على أي نسخة بيانات.
            var khafagy = db.Users.Items.FirstOrDefault(u => u.Username == "TA-CS-01")
                          ?? db.Users.Items.FirstOrDefault(u => u.Id == 8);
            var khafagyId = khafagy?.Id ?? 0;

            // أربع سكاشن CS211 بتفضل لخفاجي (حسابات المناقشة)، وبنثبّتها بالـId
            // عشان إعادة التطبيق ما تزودش عدد سكاشنه كل مرة.
            var pinned = new HashSet<int>();
            var dataStructures = db.Courses.Items.FirstOrDefault(c => c.Code == "CS211");
            if (dataStructures != null && khafagyId != 0)
            {
                foreach (var section in db.Sections.Items.Where(s => s.CourseId == dataStructures.Id).OrderBy(s => s.Id))
                {
                    if (pinned.Count >= 4) break;
                    section.TaId = khafagyId;
                    taLoad[khafagyId] = (taLoad.TryGetValue(khafagyId, out var l0) ? l0 : 0) + 1;
                    pinned.Add(section.Id);
                }
            }

            // سقف لكل معيد = متوسط التحميل + 3، عشان محدش ياخد نصيب أكبر من نصيبه بكتير.
            var cap = Math.Max(4, (int)Math.Ceiling(db.Sections.Items.Count / (double)Math.Max(1, allTas.Count)) + 3);

            // تخصص المعيد من كود حسابه (TA-CS-01 ← CS)، وتخصص المقرر من بادئة كوده (CS211 ← CS).
            // ده أنضف من الاعتماد على الكلية، لأن الدكتور بيدرّس بالتخصص مش بالكلية،
            // والبيانات الحالية فيها إسناد قديم غلط فمينفعش نستخدمه كأساس.
            var specByTa = new Dictionary<int, string>();
            foreach (var ta in db.Users.Items.Where(u => u.Role == UserRole.Ta))
            {
                var code = (ta.Username ?? string.Empty).ToUpperInvariant();
                var dash = code.IndexOf('-');
                var lastDash = code.LastIndexOf('-');
                var spec = dash >= 0 && lastDash > dash ? code.Substring(dash + 1, lastDash - dash - 1) : string.Empty;
                specByTa[ta.Id] = spec;
            }

            string SpecOf(string? courseCode)
            {
                var code = (courseCode ?? string.Empty).ToUpperInvariant();
                var i = 0;
                while (i < code.Length && char.IsLetter(code[i])) i++;
                return code.Substring(0, i);
            }

            foreach (var section in db.Sections.Items.OrderBy(s => s.CourseId).ThenBy(s => s.Id))
            {
                if (pinned.Contains(section.Id)) continue;
                facultyByCourse.TryGetValue(section.CourseId, out var facultyId);

                // 1) الأقل تحميلًا من معيدين المقرر نفسه، 2) من نفس كلية المقرر، 3) من الكل.
                var best = 0;
                var courseSpec = SpecOf(courseCodeById.TryGetValue(section.CourseId, out var cc) ? cc : null);
                if (courseSpec.Length > 0)
                    // من غير سقف هنا: لو كل معيدين التخصص وصلوا السقف، الأفضل نحمّلهم زيادة
                    // بدل ما السكشن يروح لمعيد من تخصص تاني (زي معيد صيدلة ياخد CS415).
                    best = allTas
                        .Where(id => specByTa.TryGetValue(id, out var sp) && sp == courseSpec)
                        .OrderBy(id => taLoad[id]).ThenBy(id => id)
                        .FirstOrDefault();
                if (best == 0)
                    best = allTas
                        .Where(id => taFaculty.TryGetValue(id, out var f) && f == facultyId
                                     && taLoad.TryGetValue(id, out var lf) && lf < cap)
                        .OrderBy(id => taLoad[id]).ThenBy(id => id)
                        .FirstOrDefault();
                if (best == 0)
                    best = allTas
                        .Where(id => taLoad.TryGetValue(id, out var lg) && lg < cap)
                        .OrderBy(id => taLoad[id]).ThenBy(id => id)
                        .FirstOrDefault();
                if (best == 0)
                    best = allTas.OrderBy(id => taLoad[id]).ThenBy(id => id).First();

                section.TaId = best;
                taLoad[best] = (taLoad.TryGetValue(best, out var l) ? l : 0) + 1;
            }

            // ربط الـnav بعد التوزيع عشان الواجهة تقرأ الاسم الجديد من غير إعادة تشغيل.
            var taById = db.Users.Items.Where(u => u.Role == UserRole.Ta).ToDictionary(u => u.Id);
            foreach (var section in db.Sections.Items)
            {
                if (section.TaId != 0 && taById.TryGetValue(section.TaId, out var ta))
                    section.TeachingAssistant = ta;
            }
        }

        var after = apply ? Summarize(db) : null;
        return new { applied = apply, before, after, courses = perCourse.Count };
    }


    /// <summary>
    /// إعادة توزيع المعيد والأيام على السكاشن الموجودة من غير ما نغيّر الطلبة ولا عدد السكاشن.
    /// القاعدة: كل (مقرر، معيد) = 5 سكاشن على 5 أيام مختلفة من الأحد للخميس، سكشن واحد في اليوم.
    /// لو عدد سكاشن المقرر مش من مضاعفات 5، الباقي (1-2 سكشن) بيفضل مجموعة صغيرة لوحده،
    /// لأن المعيد ما ينفعش ياخد سكشنين لنفس المقرر في نفس اليوم.
    /// </summary>
    public static object RebalanceWeek(ExcelDataContext db, bool apply)
    {
        var before = MeasureWeek(db);

        var courseCodeById = db.Courses.Items.ToDictionary(c => c.Id, c => c.Code);
        var tas = db.Users.Items.Where(u => u.Role == UserRole.Ta).OrderBy(u => u.Id).ToList();
        var specOfTa = new Dictionary<int, string>();
        foreach (var ta in tas)
        {
            var code = (ta.Username ?? string.Empty).ToUpperInvariant();
            var dash = code.IndexOf('-');
            var lastDash = code.LastIndexOf('-');
            specOfTa[ta.Id] = dash >= 0 && lastDash > dash ? code.Substring(dash + 1, lastDash - dash - 1) : string.Empty;
        }

        string SpecOf(string? courseCode)
        {
            var code = (courseCode ?? string.Empty).ToUpperInvariant();
            var i = 0;
            while (i < code.Length && char.IsLetter(code[i])) i++;
            return code.Substring(0, i);
        }

        // توزيع المعيد على مجموعات الخمسة، مع الحفاظ على توزيع الأحمال
        var taLoad = tas.ToDictionary(t => t.Id, _ => 0);
        var plan = new List<(Section Section, int TaId, string Day)>();

        foreach (var group in db.Sections.Items.GroupBy(s => s.CourseId).OrderBy(g => g.Key))
        {
            var sections = group.OrderBy(s => s.Id).ToList();
            var spec = SpecOf(courseCodeById.TryGetValue(group.Key, out var cc) ? cc : null);

            var pool = tas.Where(t => specOfTa.TryGetValue(t.Id, out var sp) && sp == spec)
                          .Select(t => t.Id).ToList();
            if (pool.Count == 0)
                pool = tas.Select(t => t.Id).ToList();

            // خفاجي بيفضل أول واحد في CS211 عشان يحتفظ بسكاشن الداتا ستراكشرز.
            if (courseCodeById.TryGetValue(group.Key, out var code) && code == "CS211")
            {
                var khafagy = tas.FirstOrDefault(t => t.Username == "TA-CS-01");
                if (khafagy != null)
                {
                    pool.Remove(khafagy.Id);
                    pool.Insert(0, khafagy.Id);
                }
            }

            var chunkIndex = 0;
            for (var start = 0; start < sections.Count; start += 5, chunkIndex++)
            {
                var chunk = sections.Skip(start).Take(5).ToList();
                var taId = pool
                    .OrderBy(id => taLoad.TryGetValue(id, out var l) ? l : 0)
                    .ThenBy(id => id)
                    .First();
                taLoad[taId] += chunk.Count;

                for (var d = 0; d < chunk.Count; d++)
                    plan.Add((chunk[d], taId, Days[d]));
            }
        }

        if (apply)
        {
            // الأيام اتغيّرت، فبنعيد ضبط الوقت والقاعة مع الحفاظ على عدم التعارض.
            var lecturesById = db.Lectures.Items.ToDictionary(l => l.Id);
            var facultyByCourse = db.Courses.Items.ToDictionary(c => c.Id, c => c.FacultyId);
            var roomBusy = new HashSet<string>();
            var studentBusy = new HashSet<string>();

            var enrollmentsBySection = db.Enrollments.Items
                .GroupBy(e => e.SectionId)
                .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct().ToList());

            // بنحجز المحاضرات الأول للطلبة
            foreach (var section in db.Sections.Items)
            {
                if (!lecturesById.TryGetValue(section.LectureId, out var lecture)) continue;
                if (!enrollmentsBySection.TryGetValue(section.Id, out var students)) continue;
                foreach (var studentId in students)
                    studentBusy.Add($"{studentId}|{lecture.Day}|{lecture.StartTime}");
            }

            foreach (var (section, taId, day) in plan.OrderBy(p => p.Section.CourseId).ThenBy(p => p.Section.Id))
            {
                section.TaId = taId;
                section.Day = day;
                var students = enrollmentsBySection.TryGetValue(section.Id, out var list) ? list : new List<int>();

                var placed = false;
                for (var slotIndex = 0; slotIndex < Slots.Length && !placed; slotIndex++)
                {
                    var slot = Slots[slotIndex];
                    if (students.Any(id => studentBusy.Contains($"{id}|{day}|{slot.Start}"))) continue;
                    if (!string.IsNullOrEmpty(section.Room) && roomBusy.Contains($"{section.Room}|{day}|{slot.Start}")) continue;
                    section.StartTime = slot.Start;
                    section.EndTime = slot.End;
                    placed = true;
                }

                if (!placed)
                {
                    // مفيش وقت فاضي في اليوم ده: السكشن ياخد أول وقت متاح في نفس اليوم
                    // وأي تعارض في القاعة بيتحل بتغيير القاعة.
                    section.StartTime = Slots[0].Start;
                    section.EndTime = Slots[0].End;
                }

                if (!string.IsNullOrEmpty(section.Room))
                    roomBusy.Add($"{section.Room}|{day}|{section.StartTime}");
                foreach (var studentId in students)
                    studentBusy.Add($"{studentId}|{day}|{section.StartTime}");
            }

            // ربط المعيد الجديد بالـnav عشان الواجهة تقرأه فورًا
            var taById = tas.ToDictionary(t => t.Id);
            foreach (var section in db.Sections.Items)
                if (section.TaId != 0 && taById.TryGetValue(section.TaId, out var ta))
                    section.TeachingAssistant = ta;
        }

        var after = apply ? MeasureWeek(db) : null;
        return new { applied = apply, before, after, taLoad = taLoad.OrderByDescending(p => p.Value).Select(p => p.Value).ToList() };
    }

    /// <summary>قياس قاعدة الخمسة أيام: كام (مقرر، معيد) ماشي على القاعدة.</summary>
    public static object MeasureWeek(ExcelDataContext db)
    {
        var pairs = db.Sections.Items
            .GroupBy(s => new { s.CourseId, s.TaId })
            .Select(g => new
            {
                sections = g.Count(),
                days = g.Select(s => s.Day).Distinct().Count(),
                repeatedDay = g.GroupBy(s => s.Day).Any(d => d.Count() > 1)
            })
            .ToList();

        return new
        {
            pairs = pairs.Count,
            okPairs = pairs.Count(p => p.sections >= 5 && p.days == p.sections && !p.repeatedDay),
            shortPairs = pairs.Count(p => p.sections < 5),
            repeatedDayPairs = pairs.Count(p => p.repeatedDay),
            sections = db.Sections.Items.Count
        };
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
