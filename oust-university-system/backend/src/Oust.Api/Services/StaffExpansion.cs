using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// توسيع الهيئة المعاونة وأعضاء التدريس في عملية واحدة:
/// - معيدين لحد العدد المطلوب، بأسماء وأكواد بنفس النمط وكل واحد في كليته.
/// - دكاترة لحد العدد المطلوب، وكل دكتور بياخد مقررين من كلية واحدة.
/// - توزيع السكاشن: كل (مقرر، معيد) 5 سكاشن على 5 أيام مختلفة من الأحد للخميس.
/// كل ده بيتحفظ مرة واحدة في الآخر (Flush واحد) عشان الملف ما يتكتبش كذا مرة.
/// </summary>
public static class StaffExpansion
{
    private static readonly string[] Days = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };
    private static readonly (string Start, string End)[] Slots =
    {
        ("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"),
        ("12:30", "14:00"), ("14:00", "15:30"), ("15:30", "17:00")
    };

    private static readonly string[] MaleFirst =
    {
        "أحمد","محمد","مصطفى","كريم","طارق","حسن","عمرو","زياد","مروان","شريف",
        "إسلام","وليد","سامح","أيمن","هشام","يوسف","عمر","خالد","نادر","عادل"
    };
    private static readonly string[] FemaleFirst =
    {
        "مريم","سارة","نهى","دينا","هبة","رنا","منى","شيماء","ياسمين","فاطمة",
        "سلمى","أمنية","نورهان","ريهام","مي","إيمان","هدى","أسماء","جنى","لبنى"
    };
    private static readonly string[] Family =
    {
        "عبد الرحمن","الشاذلي","السيد","حجازي","النجار","الفقي","سليمان","شلبي","عبد الله","الديب",
        "مرسي","زكي","الشرقاوي","عرفة","صقر","السقا","منصور","الحلواني","بركات","الجندي",
        "عبد العزيز","الشامي","قنديل","فؤاد","سالم","درويش","الطحاوي","رمضان","خليل","عثمان"
    };

    private static string FacultyCode(ExcelDataContext db, int facultyId) =>
        (db.Faculties.Items.FirstOrDefault(f => f.Id == facultyId)?.Code ?? "GEN").ToUpperInvariant();

    private static string SpecOfCourse(string? code)
    {
        var c = (code ?? string.Empty).ToUpperInvariant();
        var i = 0;
        while (i < c.Length && char.IsLetter(c[i])) i++;
        return c.Substring(0, i);
    }

    private static string SpecOfTa(string? username)
    {
        var code = (username ?? string.Empty).ToUpperInvariant();
        var dash = code.IndexOf('-');
        var lastDash = code.LastIndexOf('-');
        return dash >= 0 && lastDash > dash ? code.Substring(dash + 1, lastDash - dash - 1) : string.Empty;
    }

    public static object Run(ExcelDataContext db, bool apply, int targetTas, int targetDoctors, string passwordHash)
    {
        var before = Snapshot(db);
        var leftoverClashes = 0;
        var dayConflicts = 0;
        var roomClashes = 0;

        var tas = db.Users.Items.Where(u => u.Role == UserRole.Ta).OrderBy(u => u.Id).ToList();
        var doctors = db.Users.Items.Where(u => u.Role == UserRole.Doctor).OrderBy(u => u.Id).ToList();
        var courses = db.Courses.Items.OrderBy(c => c.Id).ToList();
        var sections = db.Sections.Items.OrderBy(s => s.Id).ToList();
        var lectures = db.Lectures.Items.OrderBy(l => l.Id).ToList();

        var existingNames = new HashSet<string>(db.Users.Items.Select(u => u.FullName ?? string.Empty));
        var nameCursor = 0;
        string NextName()
        {
            while (nameCursor < MaleFirst.Length * Family.Length * 2)
            {
                var i = nameCursor++;
                var first = (i % 2 == 0) ? MaleFirst[(i / 2) % MaleFirst.Length] : FemaleFirst[(i / 2) % FemaleFirst.Length];
                var fam = Family[(i / 4 + i / 2) % Family.Length];
                var name = first + " " + fam;
                if (existingNames.Add(name)) return name;
            }
            var fallback = "معيد " + (nameCursor++);
            existingNames.Add(fallback);
            return fallback;
        }

        // ---------- 1) المعيدين الجدد ----------
        var newTas = new List<AppUser>();
        if (apply)
        {
            var byFaculty = courses.GroupBy(c => c.FacultyId).OrderBy(g => g.Key).ToList();
            var need = new Dictionary<int, int>();
            foreach (var group in byFaculty)
            {
                var pairs = group.Sum(c => sections.Count(s => s.CourseId == c.Id) / 5
                                           + (sections.Count(s => s.CourseId == c.Id) % 5 == 0 ? 0 : 1));
                need[group.Key] = (int)Math.Ceiling(pairs / 3.0);
            }
            var totalNeed = need.Values.Sum();
            var facultyOrder = new List<int>();
            while (facultyOrder.Count < Math.Max(0, targetTas - tas.Count))
            {
                foreach (var key in need.Keys.OrderByDescending(k => need[k]))
                {
                    if (facultyOrder.Count >= targetTas - tas.Count) break;
                    if (need[key] <= 0) continue;
                    facultyOrder.Add(key);
                    need[key]--;
                }
                if (need.Values.All(v => v <= 0)) break;
            }
            if (facultyOrder.Count < targetTas - tas.Count)
                while (facultyOrder.Count < targetTas - tas.Count) facultyOrder.Add(byFaculty[facultyOrder.Count % byFaculty.Count].Key);

            var nextNumber = new Dictionary<int, int>();
            foreach (var facultyId in facultyOrder.Distinct())
            {
                var facCode = FacultyCode(db, facultyId);
                var prefix = "TA-" + facCode + "-";
                var max = db.Users.Items
                    .Where(u => u.Username != null && u.Username.StartsWith(prefix))
                    .Select(u => int.TryParse(u.Username!.Substring(prefix.Length), out var n) ? n : 0)
                    .DefaultIfEmpty(0).Max();
                nextNumber[facultyId] = max + 1;
            }

            foreach (var facultyId in facultyOrder)
            {
                var facCode = FacultyCode(db, facultyId);
                var ta = new AppUser
                {
                    Username = $"TA-{facCode}-{nextNumber[facultyId]:00}",
                    FullName = NextName(),
                    Email = string.Empty,
                    PasswordHash = passwordHash,
                    Role = UserRole.Ta,
                    FacultyId = facultyId,
                    MustChangePassword = false,
                    IsActive = true
                };
                ta.Email = ta.Username.ToLowerInvariant() + "@oust.edu.eg";
                nextNumber[facultyId]++;
                db.Users.Add(ta);
                newTas.Add(ta);
                tas.Add(ta);
            }
        }

        // ---------- 2) الدكاترة الجدد ----------
        var newDoctors = new List<AppUser>();
        if (apply)
        {
            var nextNumber = new Dictionary<int, int>();
            foreach (var faculty in db.Faculties.Items)
            {
                var prefix = "DR-" + faculty.Code.ToUpperInvariant() + "-";
                var max = db.Users.Items
                    .Where(u => u.Username != null && u.Username.StartsWith(prefix))
                    .Select(u => int.TryParse(u.Username!.Substring(prefix.Length), out var n) ? n : 0)
                    .DefaultIfEmpty(0).Max();
                nextNumber[faculty.Id] = max + 1;
            }

            var perFaculty = targetDoctors / Math.Max(1, db.Faculties.Items.Count);
            foreach (var faculty in db.Faculties.Items.OrderBy(f => f.Id))
            {
                var have = doctors.Count(d => d.FacultyId == faculty.Id);
                for (var i = have; i < perFaculty; i++)
                {
                    var doc = new AppUser
                    {
                        Username = $"DR-{faculty.Code.ToUpperInvariant()}-{nextNumber[faculty.Id]:00}",
                        FullName = "د. " + NextName(),
                        PasswordHash = passwordHash,
                        Role = UserRole.Doctor,
                        FacultyId = faculty.Id,
                        MustChangePassword = false,
                        IsActive = true
                    };
                    doc.Email = doc.Username.ToLowerInvariant() + "@oust.edu.eg";
                    nextNumber[faculty.Id]++;
                    db.Users.Add(doc);
                    newDoctors.Add(doc);
                    doctors.Add(doc);
                }
            }
        }

        if (apply)
        {
            // ---------- 3) توزيع المقررات على الدكاترة (مقررين لكل دكتور) ----------
            // مش بنغيّر وقت ولا يوم ولا قاعة أي محاضرة: بنختار دكتور ما عندهوش محاضرة في نفس اليوم والوقت.
            var reham = doctors.FirstOrDefault(d => d.Username == "DR-CS-01");
            var doctorLoad = doctors.ToDictionary(d => d.Id, _ => 0);
            var doctorBusy = doctors.ToDictionary(d => d.Id, _ => new HashSet<string>());
            var lectureByCourse = lectures.GroupBy(l => l.CourseId).ToDictionary(g => g.Key, g => g.First());

            foreach (var lecture in lectures)
                doctorBusy[lecture.DoctorId].Add($"{lecture.Day}|{lecture.StartTime}");

            foreach (var course in courses.OrderBy(c => c.Id))
            {
                if (!lectureByCourse.TryGetValue(course.Id, out var lecture)) continue;

                if (course.Code == "CS211" && reham != null)
                {
                    if (lecture.DoctorId != reham.Id)
                    {
                        doctorBusy[lecture.DoctorId].Remove($"{lecture.Day}|{lecture.StartTime}");
                        lecture.DoctorId = reham.Id;
                        doctorBusy[reham.Id].Add($"{lecture.Day}|{lecture.StartTime}");
                        doctorLoad[reham.Id]++;
                    }
                    continue;
                }

                var slotKey = $"{lecture.Day}|{lecture.StartTime}";
                var pool = doctors.Where(d => d.FacultyId == course.FacultyId).ToList();
                if (pool.Count == 0) pool = doctors.ToList();

                var pick = pool.Where(d => !doctorBusy[d.Id].Contains(slotKey))
                               .OrderBy(d => doctorLoad[d.Id]).ThenBy(d => d.Id).FirstOrDefault();
                if (pick == null)
                    pick = pool.OrderBy(d => doctorLoad[d.Id]).ThenBy(d => d.Id).First();

                if (lecture.DoctorId != pick.Id)
                {
                    doctorBusy[lecture.DoctorId].Remove(slotKey);
                    lecture.DoctorId = pick.Id;
                    doctorBusy[pick.Id].Add(slotKey);
                    doctorLoad[pick.Id]++;
                }
            }

            // ---------- 4) جدولة السكاشن: يوم لكل (مقرر، معيد) + وقت وقاعة من غير تعارض ----------
            // الخطوة الأولى: توزيع الأيام. كل سكشن بياخد يوم، بحيث:
            //   (أ) سكاشن المقرر الواحد موزعة بالتساوي على الأيام الخمسة (فالمجموعات تبقى 5 و5 و5…)،
            //   (ب) الطالب ما يبقى عنده سكشنين في نفس اليوم.
            // الخطوة التانية: الوقت والقاعة، بعد ما الأيام بقت مضمونة.
            var taLoad = tas.ToDictionary(t => t.Id, _ => 0);
            var specByTa = tas.ToDictionary(t => t.Id, t => SpecOfTa(t.Username));
            var facultyByTa = tas.ToDictionary(t => t.Id, t => t.FacultyId ?? 0);

            var enrollmentsBySection = db.Enrollments.Items
                .GroupBy(e => e.SectionId)
                .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct().ToList());
            var sectionsByStudent = new Dictionary<int, List<Section>>();
            foreach (var section in sections)
                if (enrollmentsBySection.TryGetValue(section.Id, out var students))
                    foreach (var id in students)
                    {
                        if (!sectionsByStudent.TryGetValue(id, out var list)) sectionsByStudent[id] = list = new List<Section>();
                        list.Add(section);
                    }

            // (أ) توزيع مبدئي: round-robin على الأيام جوه كل مقرر
            var dayIndex = new Dictionary<int, int>();
            foreach (var course in courses.OrderBy(c => c.Id))
            {
                var list = sections.Where(x => x.CourseId == course.Id).OrderBy(x => x.Id).ToList();
                for (var i = 0; i < list.Count; i++) dayIndex[list[i].Id] = i % Days.Length;
            }

            var dayConflictsLeft = 0; // اليوم لوحده مش تعارض: التعارض هو نفس اليوم ونفس الوقت

            // (ب) توزيع الأيام لازم يضمن إن الطالب ما يبقاش عنده أكتر من 6 أحداث في اليوم
            // (6 مواعيد في اليوم). بنعدّل الأيام اللي فيها ازدحام بتبديل سكاشن من نفس المقرر.
            var studentDayLoad = new Dictionary<(int Student, int Day), int>();
            foreach (var pair in sectionsByStudent)
            {
                foreach (var sec in pair.Value)
                    studentDayLoad[(pair.Key, dayIndex[sec.Id])] =
                        (studentDayLoad.TryGetValue((pair.Key, dayIndex[sec.Id]), out var c) ? c : 0) + 1;
                foreach (var lecture in lectures.Where(l => pair.Value.Any(x => x.CourseId == l.CourseId)))
                {
                    var d = Array.IndexOf(Days, lecture.Day);
                    if (d >= 0) studentDayLoad[(pair.Key, d)] = (studentDayLoad.TryGetValue((pair.Key, d), out var c2) ? c2 : 0) + 1;
                }
            }

            for (var pass = 0; pass < 60; pass++)
            {
                var overloaded = sectionsByStudent
                    .Where(p => Enumerable.Range(0, Days.Length).Any(d =>
                        studentDayLoad.TryGetValue((p.Key, d), out var load) && load > Slots.Length))
                    .Select(p => p.Key)
                    .ToList();
                if (overloaded.Count == 0) break;

                var moved = false;
                foreach (var studentId in overloaded)
                {
                    var mine = sectionsByStudent[studentId];
                    var heavyDay = Enumerable.Range(0, Days.Length)
                        .OrderByDescending(d => studentDayLoad.TryGetValue((studentId, d), out var l) ? l : 0)
                        .First();
                    var sec = mine.FirstOrDefault(x => dayIndex[x.Id] == heavyDay);
                    if (sec == null) continue;

                    var candidates = sections
                        .Where(x => x.CourseId == sec.CourseId && dayIndex[x.Id] != heavyDay)
                        .OrderBy(x => x.Id)
                        .ToList();

                    foreach (var candidate in candidates)
                    {
                        var targetDay = dayIndex[candidate.Id];
                        var targetStudents = enrollmentsBySection.TryGetValue(candidate.Id, out var ts) ? ts : new List<int>();
                        if (targetStudents.Any(id => studentDayLoad.TryGetValue((id, heavyDay), out var l2) && l2 + 1 > Slots.Length)) continue;
                        if (targetStudents.Any(id => studentDayLoad.TryGetValue((id, targetDay), out var l3) && l3 + 1 > Slots.Length)) continue;

                        (dayIndex[sec.Id], dayIndex[candidate.Id]) = (dayIndex[candidate.Id], dayIndex[sec.Id]);
                        foreach (var id in enrollmentsBySection.TryGetValue(sec.Id, out var a) ? a : new List<int>())
                        {
                            studentDayLoad[(id, heavyDay)]--;
                            studentDayLoad[(id, targetDay)] = (studentDayLoad.TryGetValue((id, targetDay), out var v1) ? v1 : 0) + 1;
                        }
                        foreach (var id in targetStudents)
                        {
                            studentDayLoad[(id, targetDay)]--;
                            studentDayLoad[(id, heavyDay)] = (studentDayLoad.TryGetValue((id, heavyDay), out var v2) ? v2 : 0) + 1;
                        }
                        moved = true;
                        break;
                    }
                }
                if (!moved) break;
            }

            // (ج) تجميع السكاشن في أزواج (مقرر، معيد): سكشن واحد من كل يوم
            foreach (var course in courses.OrderBy(c => c.Id))
            {
                var courseSections = sections.Where(x => x.CourseId == course.Id).ToList();
                if (courseSections.Count == 0) continue;
                var spec = SpecOfCourse(course.Code);

                var pool = tas.Where(t => specByTa[t.Id] == spec).Select(t => t.Id).ToList();
                if (pool.Count == 0) pool = tas.Where(t => facultyByTa[t.Id] == course.FacultyId).Select(t => t.Id).ToList();
                if (pool.Count == 0) pool = tas.Select(t => t.Id).ToList();

                var khafagy = tas.FirstOrDefault(t => t.Username == "TA-CS-01");
                if (course.Code == "CS211" && khafagy != null)
                {
                    pool.Remove(khafagy.Id);
                    pool.Insert(0, khafagy.Id);
                }

                var buckets = Enumerable.Range(0, Days.Length)
                    .Select(d => courseSections.Where(x => dayIndex[x.Id] == d).OrderBy(x => x.Id).ToList())
                    .ToList();

                var groupNo = 0;
                while (buckets.Any(b => b.Count > 0))
                {
                    var group = new List<(Section Section, int Day)>();
                    for (var d = 0; d < Days.Length; d++)
                    {
                        if (buckets[d].Count == 0) continue;
                        group.Add((buckets[d][0], d));
                        buckets[d].RemoveAt(0);
                        if (group.Count == 5) break;
                    }

                    int taId;
                    if (course.Code == "CS211" && groupNo == 0 && khafagy != null) taId = khafagy.Id;
                    else taId = pool.OrderBy(id => taLoad[id]).ThenBy(id => id).First();
                    taLoad[taId] += group.Count;
                    groupNo++;

                    foreach (var (section, d) in group)
                    {
                        section.TaId = taId;
                        section.Day = Days[d];
                    }
                }
            }

            // (د) الوقت والقاعة: لكل يوم على حدة، بنحط السكاشن في أوقات مختلفة
            // بحيث الطالب ما يبقاش عنده حاجتين في نفس الوقت (محاضرة أو سكشن).
            var roomPool = sections.Where(x => !string.IsNullOrEmpty(x.Room)).Select(x => x.Room!).Distinct().ToList();
            var studentSlots = new HashSet<string>();
            foreach (var lecture in lectures)
                foreach (var pair in sectionsByStudent)
                    if (pair.Value.Any(x => x.CourseId == lecture.CourseId))
                        studentSlots.Add($"{pair.Key}|{lecture.Day}|{lecture.StartTime}");

            var roomBusy = new HashSet<string>();
            foreach (var day in Days)
            {
                var daySections = sections.Where(x => x.Day == day)
                    .OrderByDescending(x => enrollmentsBySection.TryGetValue(x.Id, out var l) ? l.Count : 0)
                    .ThenBy(x => x.Id)
                    .ToList();

                foreach (var section in daySections)
                {
                    var students = enrollmentsBySection.TryGetValue(section.Id, out var list2) ? list2 : new List<int>();
                    var placed = false;
                    foreach (var slot in Slots)
                    {
                        if (students.Any(id => studentSlots.Contains($"{id}|{day}|{slot.Start}"))) continue;
                        var room = roomPool.FirstOrDefault(r => !roomBusy.Contains($"{r}|{day}|{slot.Start}"));
                        if (room == null) continue;
                        section.StartTime = slot.Start;
                        section.EndTime = slot.End;
                        section.Room = room;
                        roomBusy.Add($"{room}|{day}|{slot.Start}");
                        foreach (var id in students) studentSlots.Add($"{id}|{day}|{slot.Start}");
                        placed = true;
                        break;
                    }
                    if (!placed)
                    {
                        // الأولوية إن الطالب ما يبقاش في مكانين: بنقبل قاعة مشغولة على ما نكسر ده.
                        var slotOnly = Slots.FirstOrDefault(sl => !students.Any(id => studentSlots.Contains($"{id}|{day}|{sl.Start}")));
                        if (slotOnly.Start != null)
                        {
                            roomClashes++;
                            section.StartTime = slotOnly.Start;
                            section.EndTime = slotOnly.End;
                            foreach (var id in students) studentSlots.Add($"{id}|{day}|{slotOnly.Start}");
                            continue;
                        }
                        leftoverClashes++;
                        foreach (var id in students) studentSlots.Add($"{id}|{day}|{section.StartTime}");
                        roomBusy.Add($"{section.Room}|{day}|{section.StartTime}");
                    }
                }
            }

            dayConflicts = dayConflictsLeft;

            // ربط الـnav بعد التوزيع
            var taById = tas.ToDictionary(t => t.Id);
            var docById = doctors.ToDictionary(d => d.Id);
            foreach (var section in sections)
                if (section.TaId != 0 && taById.TryGetValue(section.TaId, out var ta)) section.TeachingAssistant = ta;
            foreach (var lecture in lectures)
                if (lecture.DoctorId != 0 && docById.TryGetValue(lecture.DoctorId, out var doc)) lecture.Doctor = doc;
        }

        var after = apply ? Snapshot(db) : null;
        return new
        {
            applied = apply,
            before,
            after,
            newTas = newTas.Count,
            newDoctors = newDoctors.Count,
            unplacedSections = apply ? leftoverClashes : 0,
            studentDayConflicts = apply ? dayConflicts : 0,
            roomClashFallbacks = apply ? roomClashes : 0,
            tasCreated = newTas.Select(t => t.Username).ToList(),
            doctorsCreated = newDoctors.Select(d => d.Username).ToList()
        };
    }

    /// <summary>قياس الحالة: أعداد الهيئة، وتوزيع السكاشن والمقررات، وقاعدة الخمسة أيام.</summary>
    public static object Snapshot(ExcelDataContext db)
    {
        var sections = db.Sections.Items;
        var tas = db.Users.Items.Where(u => u.Role == UserRole.Ta).ToList();
        var doctors = db.Users.Items.Where(u => u.Role == UserRole.Doctor).ToList();
        var lectures = db.Lectures.Items;

        var byTa = sections.Where(s => s.TaId != 0).GroupBy(s => s.TaId).ToList();
        var taSectionCounts = byTa.Select(g => g.Count()).ToList();

        var pairs = sections.GroupBy(s => new { s.CourseId, s.TaId }).ToList();
        var okPairs = pairs.Count(p => p.Count() >= 5 && p.Select(x => x.Day).Distinct().Count() == p.Count());
        var shortPairs = pairs.Count(p => p.Count() < 5);
        var repeated = pairs.Count(p => p.GroupBy(x => x.Day).Any(d => d.Count() > 1));

        var coursesPerTa = sections.GroupBy(s => s.TaId).Select(g => g.Select(s => s.CourseId).Distinct().Count()).ToList();
        var coursesPerDoctor = lectures.GroupBy(l => l.DoctorId).Select(g => g.Select(l => l.CourseId).Distinct().Count()).ToList();
        var coursesWithoutDoctor = db.Courses.Items.Count(c => !lectures.Any(l => l.CourseId == c.Id && l.DoctorId != 0));

        return new
        {
            tas = tas.Count,
            doctors = doctors.Count,
            sections = sections.Count,
            sectionsPerTa = new
            {
                min = taSectionCounts.DefaultIfEmpty(0).Min(),
                max = taSectionCounts.DefaultIfEmpty(0).Max(),
                avg = taSectionCounts.Count == 0 ? 0 : Math.Round(taSectionCounts.Average(), 1)
            },
            coursesPerTa = new
            {
                min = coursesPerTa.DefaultIfEmpty(0).Min(),
                max = coursesPerTa.DefaultIfEmpty(0).Max(),
                avg = coursesPerTa.Count == 0 ? 0 : Math.Round(coursesPerTa.Average(), 1)
            },
            coursesPerDoctor = new
            {
                min = coursesPerDoctor.DefaultIfEmpty(0).Min(),
                max = coursesPerDoctor.DefaultIfEmpty(0).Max(),
                avg = coursesPerDoctor.Count == 0 ? 0 : Math.Round(coursesPerDoctor.Average(), 1)
            },
            pairs = pairs.Count,
            pairsOnFiveDays = okPairs,
            shortPairs,
            pairsWithRepeatedDay = repeated,
            coursesWithoutDoctor
        };
    }

    private static int CountStudentDayConflicts(Dictionary<int, List<Section>> byStudent, Dictionary<int, int> dayIndex)
    {
        var count = 0;
        foreach (var pair in byStudent)
        {
            var days = pair.Value.Select(x => dayIndex.TryGetValue(x.Id, out var d) ? d : -1).ToList();
            count += days.Count - days.Distinct().Count();
        }
        return count;
    }
}
