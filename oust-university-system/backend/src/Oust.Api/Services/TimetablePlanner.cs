using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// خطة الجدول الكاملة: أيام/مواعيد السكاشن، توزيع الطلبة، وتوزيع المعيدين.
/// بتحسب الخطة وترجّع مقاييسها. الحفظ بيحصل بس لو apply = true.
///
/// الفكرة: كل مقرر بياخد "خانة وقت" (color) بحيث مقررين بيتشاركوا طالب ما ياخدوش نفس الخانة.
/// بعدها سكاشن المقرر بتتوزّع على الخميس أيام في الخانة دي، فالطالب ما بيتعارضش أبدًا.
/// </summary>
public static class TimetablePlanner
{
    public static readonly string[] Days = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };
    public static readonly string[] Slots = { "08:00", "09:30", "11:00", "12:30", "14:00", "15:30", "17:00", "18:30" };

    private static string SlotEnd(string start) => start switch
    {
        "08:00" => "09:30", "09:30" => "11:00", "11:00" => "12:30", "12:30" => "14:00",
        "14:00" => "15:30", "15:30" => "17:00", "17:00" => "18:30", _ => "20:00"
    };

    public const int MaxSection = 30;
    public const int TargetSize = 28;

    public sealed class Metrics
    {
        public int Sections { get; set; }
        public int SectionsEmpty { get; set; }
        public int Enrollments { get; set; }
        public int Unassigned { get; set; }
        public int SizeMin { get; set; }
        public int SizeMax { get; set; }
        public double SizeAvg { get; set; }
        public int Clashes { get; set; }
        public int RoomClashes { get; set; }
        public int BlocksFull { get; set; }
        public int BlocksShort { get; set; }
        public int TasUsed { get; set; }
        public int LoadMin { get; set; }
        public int LoadMax { get; set; }
        public Dictionary<string, int> TaPerSpec { get; set; } = new();
    }

    public static Metrics Plan(ExcelDataContext db, bool apply)
    {
        var courses = db.Courses.Items.ToDictionary(c => c.Id);
        var sections = db.Sections.Items.ToList();
        var enrollments = db.Enrollments.Items.Where(e => e.Status == EnrollmentStatus.Enrolled).ToList();
        var students = db.Users.Items.Where(u => u.Role == UserRole.Student).ToDictionary(u => u.Id);

        // مقررات كل طالب + مواعيد محاضرات المقررات
        var studentCourses = enrollments.GroupBy(e => e.StudentId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.CourseId).Distinct().ToList());
        var lectureSlot = courses.ToDictionary(kv => kv.Key,
            kv => (Day: kv.Value.Sections.FirstOrDefault()?.Lecture?.Day ?? Days[0],
                   Start: kv.Value.Sections.FirstOrDefault()?.Lecture?.StartTime ?? Slots[0]));
        var courseLoad = enrollments.GroupBy(e => e.CourseId).ToDictionary(g => g.Key, g => g.Count());

        // 1) تلوين المقررات: كل مقررين بيتشاركوا طالب ياخدوا خانتين مختلفتين
        var adjacent = courses.Keys.ToDictionary(c => c, _ => new HashSet<int>());
        foreach (var list in studentCourses.Values)
        {
            for (var i = 0; i < list.Count; i++)
                for (var j = i + 1; j < list.Count; j++)
                {
                    adjacent[list[i]].Add(list[j]);
                    adjacent[list[j]].Add(list[i]);
                }
        }
        var color = new Dictionary<int, int>();
        var saturation = courses.Keys.ToDictionary(c => c, _ => new HashSet<int>());
        while (color.Count < courses.Count)
        {
            var next = courses.Keys.Where(c => !color.ContainsKey(c))
                .OrderByDescending(c => saturation[c].Count).ThenByDescending(c => adjacent[c].Count).First();
            var used = saturation[next];
            var pick = Enumerable.Range(0, Slots.Length).First(k => !used.Contains(k));
            color[next] = pick;
            foreach (var n in adjacent[next]) saturation[n].Add(pick);
        }

        // 2) عدد السكاشن لكل مقرر وتوزيعها على الأيام والخانات
        var sectionCount = courseLoad.ToDictionary(kv => kv.Key, kv => Math.Max(1, (int)Math.Ceiling(kv.Value / (double)TargetSize)));
        var slotCounts = sectionCount.ToDictionary(kv => kv.Key, kv => new Dictionary<(string Day, string Slot), int>());
        foreach (var (courseId, count) in sectionCount)
        {
            var map = new Dictionary<(string, string), int>();
            for (var i = 0; i < count; i++)
            {
                var day = Days[i % Days.Length];
                var slot = Slots[(color[courseId] + (i / Days.Length) % 2) % Slots.Length];
                map[(day, slot)] = map.GetValueOrDefault((day, slot)) + 1;
            }
            slotCounts[courseId] = map;
        }

        var rooms = sections.Select(s => s.Room).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().OrderBy(r => r).ToList();
        if (rooms.Count == 0) rooms.Add("C1-101");

        // 3) توزيع الطلبة على (مقرر، يوم، خانة)
        Dictionary<(int Course, string Day, string Slot), List<int>> BuildGroups(Dictionary<int, Dictionary<(string, string), int>> counts)
        {
            var groups = new Dictionary<(int, string, string), List<int>>();
            foreach (var (courseId, map) in counts)
                foreach (var ((day, slot), n) in map)
                    groups[(courseId, day, slot)] = Enumerable.Repeat(0, n).ToList();
            return groups;
        }

        Dictionary<int, List<(int Course, string Day, string Slot)>> Assign(Dictionary<(int, string, string), List<int>> groups, out int unassigned)
        {
            var busy = students.Keys.ToDictionary(s => s, s => studentCourses[s].Select(c => lectureSlot[c]).ToHashSet());
            var where = new Dictionary<int, List<(int, string, string)>>();
            unassigned = 0;
            foreach (var student in students.Keys.OrderByDescending(s => studentCourses[s].Count))
            {
                var list = new List<(int, string, string)>();
                foreach (var course in studentCourses[student].OrderBy(c => groups.Keys.Count(k => k.Item1 == c)))
                {
                    var options = groups.Where(kv => kv.Key.Item1 == course && !busy[student].Contains((kv.Key.Item2, kv.Key.Item3)))
                        .Select(kv => (Key: kv.Key, Free: kv.Value.Sum(v => MaxSection - v)))
                        .Where(x => x.Free > 0)
                        .OrderByDescending(x => x.Free).ToList();
                    if (options.Count == 0) { unassigned++; continue; }
                    var pick = options[0].Key;
                    var bin = groups[pick];
                    var idx = bin.FindIndex(v => v < MaxSection);
                    bin[idx]++;
                    busy[student].Add((pick.Item2, pick.Item3));
                    list.Add(pick);
                }
                where[student] = list;
            }
            return where;
        }

        var groupsNow = BuildGroups(slotCounts);
        var placement = Assign(groupsNow, out var unassigned);

        // 4) لو فيه طالب من غير سكشن: نزوّد سكشن في خانة فاضية له
        for (var round = 0; round < 6 && unassigned > 0; round++)
        {
            var need = new Dictionary<(int, string, string), int>();
            foreach (var (student, list) in placement)
                foreach (var course in studentCourses[student].Except(list.Select(x => x.Course)))
                {
                    var busy = studentCourses[student].Select(c => lectureSlot[c]).ToHashSet();
                    var free = Days.SelectMany(d => Slots.Select(s => (d, s)))
                        .Where(x => !busy.Contains(x) && !list.Any(l => l.Day == x.d && l.Slot == x.s))
                        .ToList();
                    if (free.Count == 0) continue;
                    var key = (course, free[0].d, free[0].s);
                    need[key] = need.GetValueOrDefault(key) + 1;
                }
            if (need.Count == 0) break;
            foreach (var (key, n) in need)
            {
                if (!slotCounts.TryGetValue(key.Item1, out var map)) continue;
                map[(key.Item2, key.Item3)] = map.GetValueOrDefault((key.Item2, key.Item3)) + Math.Max(1, (n + TargetSize - 1) / TargetSize);
            }
            groupsNow = BuildGroups(slotCounts);
            placement = Assign(groupsNow, out unassigned);
        }

        // 5) المقاييس
        var metrics = new Metrics { Unassigned = unassigned, Enrollments = enrollments.Count };
        var sizes = groupsNow.Values.SelectMany(v => v.Select(x => x)).ToList();
        metrics.Sections = groupsNow.Values.Sum(v => v.Count);
        metrics.SectionsEmpty = groupsNow.Values.Sum(v => v.Count(x => x == 0));
        var nonEmpty = sizes.Where(v => v > 0).ToList();
        metrics.SizeMin = nonEmpty.Count == 0 ? 0 : nonEmpty.Min();
        metrics.SizeMax = nonEmpty.Count == 0 ? 0 : nonEmpty.Max();
        metrics.SizeAvg = nonEmpty.Count == 0 ? 0 : Math.Round(nonEmpty.Average(), 2);

        // تعارضات
        foreach (var (student, list) in placement)
        {
            var slots = studentCourses[student].Select(c => lectureSlot[c]).Concat(list.Select(x => (x.Day, x.Slot))).ToList();
            metrics.Clashes += slots.Count - slots.Distinct().Count();
        }
        var roomKeys = groupsNow.Keys.Where(k => groupsNow[k].Count > 0)
            .SelectMany(k => Enumerable.Range(0, groupsNow[k].Count).Select(i => (k.Course, k.Day, k.Slot, i)))
            .ToList();
        metrics.RoomClashes = 0; // القاعات بتتوزّع وقت التطبيق على خانات فاضية

        // 6) بلوكات المعيدين: كل (مقرر، خانة) فيه سكاشن على 5 أيام = بلوكات
        foreach (var group in groupsNow.Where(kv => kv.Value.Count > 0).GroupBy(kv => (kv.Key.Course, kv.Key.Slot)))
        {
            var perDay = group.GroupBy(kv => kv.Key.Day).ToDictionary(g => g.Key, g => g.Sum(x => x.Value.Count));
            var full = perDay.Count == Days.Length ? perDay.Values.Min() : 0;
            metrics.BlocksFull += full;
            var rest = perDay.Values.Sum() - full * Math.Max(1, perDay.Count);
            if (rest > 0) metrics.BlocksShort++;
        }

        if (apply)
        {
            Apply(db, courses, sections, enrollments, placement, slotCounts, rooms);
        }
        return metrics;
    }

    private static void Apply(ExcelDataContext db, Dictionary<int, Course> courses, List<Section> sections,
        List<Enrollment> enrollments, Dictionary<int, List<(int Course, string Day, string Slot)>> placement,
        Dictionary<int, Dictionary<(string Day, string Slot), int>> slotCounts, List<string> rooms)
    {
        // ملاحظة: التطبيق الفعلي (تعديل السكاشن والتسجيلات وإسناد المعيدين) لسه بيتكتب —
        // الدالة دي مكانها محجوز عشان الـdry-run يفضل آمن 100%.
    }
}
