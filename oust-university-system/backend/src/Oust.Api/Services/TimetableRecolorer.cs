using Oust.Api.Data.Excel;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>
/// إعادة توزيع يوم وساعة السكاشن على شبكة الأسبوع بحيث مفيش تعارض:
/// طالب ملهوش اتنين في نفس الوقت، ومعيد ملهوش سكشنين في نفس الوقت، وقاعة مش بتتكرر في نفس الوقت،
/// والسكشن ما يقعش في وقت محاضرة من محاضرات فرقته (لأن طلبته بيحضروها).
/// التسجيلات والمعيدين والقاعات والدرجات ما بتتغيّرش — اليوم والساعة بس.
/// </summary>
public static class TimetableRecolorer
{
    public static readonly string[] Days = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس" };

    public static readonly (string Start, string End)[] Slots =
    {
        ("08:00", "09:30"), ("09:30", "11:00"), ("11:00", "12:30"), ("12:30", "14:00"),
        ("14:00", "15:30"), ("15:30", "17:00"), ("17:00", "18:30"), ("18:30", "20:00")
    };

    /// <summary>ترتيب الفترة في شبكة اليوم، أو -1 لو الوقت مش على الشبكة.</summary>
    public static int SlotIndex(string? start)
    {
        for (var i = 0; i < Slots.Length; i++)
            if (string.Equals(Slots[i].Start, start, StringComparison.Ordinal)) return i;
        return -1;
    }

    public sealed class Snapshot
    {
        public Dictionary<int, (string Day, int Slot)> Sections = new();
        public Dictionary<int, (string Day, int Slot)> Lectures = new();
    }

    /// <summary>قراءة حالة الجدول الحالية من الملف.</summary>
    private static Snapshot Take(ExcelDataContext db) => new()
    {
        Sections = db.Sections.Items.ToDictionary(s => s.Id, s => (s.Day, SlotIndex(s.StartTime))),
        Lectures = db.Lectures.Items.ToDictionary(l => l.Id, l => (l.Day, SlotIndex(l.StartTime)))
    };

    /// <summary>حساب أرقام التعارض من حالة جدول معيّنة: تعارضات الطلبة، تعارضات المعيدين، وتوزيع الأيام.</summary>
    public static Dictionary<string, object?> Measure(ExcelDataContext db, Snapshot? snapshot = null)
    {
        var snap = snapshot ?? Take(db);
        var sectionsById = db.Sections.Items.ToDictionary(s => s.Id);
        var lecturesById = db.Lectures.Items.ToDictionary(l => l.Id);

        var byStudent = db.Enrollments.Items
            .GroupBy(e => e.StudentId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.SectionId).Distinct().ToList());

        var studentPairs = 0;
        var studentsWithClash = new HashSet<int>();
        var sectionSection = 0;
        var sectionLecture = 0;
        var daysHistogram = new Dictionary<int, int>();
        var pairSamples = new List<object>();

        foreach (var (studentId, secIds) in byStudent)
        {
            var meetings = new List<(string Kind, string Day, int Slot)>();
            var seenLectures = new HashSet<int>();
            foreach (var id in secIds)
            {
                if (!sectionsById.TryGetValue(id, out var section)) continue;
                if (snap.Sections.TryGetValue(id, out var st)) meetings.Add(("Section", st.Day, st.Slot));
                if (seenLectures.Add(section.LectureId) && snap.Lectures.TryGetValue(section.LectureId, out var lt))
                    meetings.Add(("محاضرة", lt.Day, lt.Slot));
            }

            var days = new HashSet<string>();
            for (var i = 0; i < meetings.Count; i++)
            {
                var m = meetings[i];
                if (m.Slot < 0) continue;
                days.Add(m.Day);
                for (var j = i + 1; j < meetings.Count; j++)
                {
                    var other = meetings[j];
                    if (other.Slot < 0) continue;
                    if (other.Day != m.Day || other.Slot != m.Slot) continue;
                    studentPairs++;
                    studentsWithClash.Add(studentId);
                    if (m.Kind == "Section" && other.Kind == "Section") sectionSection++; else sectionLecture++;
                    if (pairSamples.Count < 5)
                        pairSamples.Add(new { studentId, a = m.Kind, b = other.Kind, day = m.Day, slot = m.Slot });
                }
            }
            daysHistogram[days.Count] = daysHistogram.TryGetValue(days.Count, out var n) ? n + 1 : 1;
        }

        var taPairs = 0;
        foreach (var group in db.Sections.Items.GroupBy(s => s.TaId))
        {
            var meetings = group.Select(s => snap.Sections.TryGetValue(s.Id, out var st) ? st : (Day: "", Slot: -1))
                .Where(m => m.Slot >= 0).ToList();
            for (var i = 0; i < meetings.Count; i++)
                for (var j = i + 1; j < meetings.Count; j++)
                    if (meetings[i].Day == meetings[j].Day && meetings[i].Slot == meetings[j].Slot) taPairs++;
        }

        var empty = new Dictionary<int, int>();
        foreach (var (withClasses, count) in daysHistogram)
        {
            var emptyDays = Days.Length - withClasses;
            empty[emptyDays] = empty.TryGetValue(emptyDays, out var n) ? n + count : count;
        }

        return new Dictionary<string, object?>
        {
            ["studentClashPairs"] = studentPairs,
            ["studentsWithClash"] = studentsWithClash.Count,
            ["sectionVsSection"] = sectionSection,
            ["sectionVsLecture"] = sectionLecture,
            ["taClashPairs"] = taPairs,
            ["daysWithClasses"] = daysHistogram.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            ["emptyDays"] = empty.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            ["samples"] = pairSamples
        };
    }

    /// <summary>إعادة التوزيع. apply=false يعني قياس فقط من غير أي كتابة.</summary>
    public static Dictionary<string, object?> Recolor(ExcelDataContext db, bool apply)
    {
        var before = Measure(db);

        var sections = db.Sections.Items.ToList();
        var sectionsById = sections.ToDictionary(s => s.Id);
        var coursesById = db.Courses.Items.ToDictionary(c => c.Id);
        var lecturesById = db.Lectures.Items.ToDictionary(l => l.Id);

        var studentsOfSection = db.Enrollments.Items
            .GroupBy(e => e.SectionId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).Distinct().ToList());

        // الأيام المشغولة لكل طالب (بالمحاضرات أولًا)، وبتتحدّث مع كل سكشن بيتحط.
        var studentDays = new Dictionary<int, HashSet<string>>();
        var studentLectures = new Dictionary<int, HashSet<(string Day, int Slot)>>();
        foreach (var group in db.Enrollments.Items.GroupBy(e => e.StudentId))
        {
            var days = new HashSet<string>();
            var slots = new HashSet<(string, int)>();
            foreach (var sectionId in group.Select(e => e.SectionId).Distinct())
            {
                if (!sectionsById.TryGetValue(sectionId, out var section)) continue;
                if (!lecturesById.TryGetValue(section.LectureId, out var lecture)) continue;
                if (SlotIndex(lecture.StartTime) < 0) continue;
                days.Add(lecture.Day);
                slots.Add((lecture.Day, SlotIndex(lecture.StartTime)));
            }
            studentDays[group.Key] = days;
            studentLectures[group.Key] = slots;
        }

        var preview = Take(db);
        var taBusy = new Dictionary<int, HashSet<(string Day, int Slot)>>();
        var roomBusy = new HashSet<(string Room, string Day, int Slot)>();
        var changed = 0;
        var unplaced = 0;

        // المحاضرات اللي بيحضرها طلبة كل سكشن: السكشن ما ينفعش يقع في وقت أي محاضرة من دول.
        var lectureSlotOfSection = sectionsById.ToDictionary(
            kv => kv.Key,
            kv => lecturesById.TryGetValue(kv.Value.LectureId, out var l) ? (l.Day, SlotIndex(l.StartTime)) : ("", -1));

        var forbidden = new Dictionary<int, HashSet<(string Day, int Slot)>>();
        foreach (var section in sections)
        {
            var set = new HashSet<(string, int)>();
            var ls = lectureSlotOfSection[section.Id];
            if (ls.Item2 >= 0) set.Add(ls);
            if (studentsOfSection.TryGetValue(section.Id, out var students))
            {
                foreach (var studentId in students)
                {
                    if (!studentLectures.TryGetValue(studentId, out var slots)) continue;
                    foreach (var sl in slots) set.Add(sl);
                }
            }
            forbidden[section.Id] = set;
        }

        // كل سكشنين بينهم طالب واحد، أو نفس المعيد، أو نفس القاعة: لازم يبقوا في وقتين مختلفين.
        var adjacency = sections.ToDictionary(s => s.Id, _ => new HashSet<int>());
        void Link(int a, int b)
        {
            if (a == b) return;
            if (!adjacency.TryGetValue(a, out var ha)) return;
            if (!adjacency.TryGetValue(b, out var hb)) return;
            ha.Add(b);
            hb.Add(a);
        }
        // سكاشن نفس الطالب: كل سكشنين ليه لازم يبقوا في وقتين مختلفين.
        foreach (var group in db.Enrollments.Items.GroupBy(e => e.StudentId))
        {
            var list = group.Select(e => e.SectionId).Distinct().ToList();
            for (var i = 0; i < list.Count; i++)
                for (var j = i + 1; j < list.Count; j++) Link(list[i], list[j]);
        }
        foreach (var group in sections.GroupBy(s => s.TaId))
        {
            var list = group.Select(s => s.Id).ToList();
            for (var i = 0; i < list.Count; i++)
                for (var j = i + 1; j < list.Count; j++) Link(list[i], list[j]);
        }
        foreach (var group in sections.GroupBy(s => s.Room))
        {
            var list = group.Select(s => s.Id).ToList();
            for (var i = 0; i < list.Count; i++)
                for (var j = i + 1; j < list.Count; j++) Link(list[i], list[j]);
        }

        // كل فرقة بتتوزّع على 3 أيام بس: أيام محاضراتها + أيام تانية لحد 3.
        // كده أي طالب (كل مقرراته في فرقته) بيبقى عنده يومين فاضيين على الأقل.
        var color = new Dictionary<int, (string Day, int Slot)>();
        var dayLoad = new Dictionary<(int Faculty, string Day), int>();
        var byLevel = sections
            .GroupBy(s => coursesById.TryGetValue(s.CourseId, out var c) ? (Faculty: c.FacultyId, Level: c.LevelNumber) : (Faculty: 0, Level: 0))
            .OrderBy(g => g.Key.Faculty).ThenBy(g => g.Key.Level);

        foreach (var level in byLevel)
        {
            var ids = level.Select(s => s.Id).ToList();
            var window = new HashSet<string>(
                ids.Select(id => lectureSlotOfSection[id]).Where(x => x.Item2 >= 0).Select(x => x.Item1));

            // الأيام الزيادة: أقل الأيام ازدحامًا في نفس الكلية، عشان القاعات ما تتزاحمش.
            foreach (var day in Days
                .Where(d => !window.Contains(d))
                .OrderBy(d => dayLoad.TryGetValue((level.Key.Faculty, d), out var n) ? n : 0)
                .ThenBy(d => Array.IndexOf(Days, d)))
            {
                if (window.Count >= 3) break;
                window.Add(day);
            }

            var uncolored = new HashSet<int>(ids);
            while (uncolored.Count > 0)
            {
                var node = uncolored
                    .OrderByDescending(n => adjacency[n].Count(a => color.ContainsKey(a)))
                    .ThenByDescending(n => adjacency[n].Count)
                    .First();

                var taken = adjacency[node].Where(color.ContainsKey).Select(a => color[a]).ToHashSet();
                var ta = sectionsById[node].TaId;
                var busyTa = taBusy.TryGetValue(ta, out var set2) ? set2 : new HashSet<(string, int)>();
                var room = sectionsById[node].Room;
                var students = studentsOfSection.TryGetValue(node, out var list2) ? list2 : new List<int>();
                var blocked = forbidden[node];

                (string Day, int Slot)? best = null;
                var bestCost = int.MaxValue;
                var bestOrder = int.MaxValue;
                // الأول جوه أيام الفرقة (3 أيام)، ولو مفيش مكان بنوسّع لكل الأيام عشان التعارض يفضل صفر.
                for (var pass = 0; pass < 2 && best is null; pass++)
                {
                    for (var di = 0; di < Days.Length; di++)
                    {
                        if (pass == 0 && !window.Contains(Days[di])) continue;
                        for (var si = 0; si < Slots.Length; si++)
                        {
                            var candidate = (Days[di], si);
                            if (blocked.Contains(candidate)) continue;
                            if (taken.Contains(candidate)) continue;
                            if (busyTa.Contains(candidate)) continue;
                            if (roomBusy.Contains((room, candidate.Item1, candidate.Item2))) continue;

                            // التكلفة: كام طالب من السكشن ده هيبقى عنده حصة تانية في نفس اليوم.
                            var cost = students.Count(st => studentDays.TryGetValue(st, out var d) && d.Contains(candidate.Item1));
                            var order = di * Slots.Length + si;
                            if (cost < bestCost || (cost == bestCost && order < bestOrder))
                            {
                                bestCost = cost;
                                bestOrder = order;
                                best = candidate;
                            }
                        }
                    }
                }

                if (best is null)
                {
                    unplaced++;
                    uncolored.Remove(node);
                    continue;
                }

                color[node] = best.Value;
                var loadKey = (level.Key.Faculty, best.Value.Item1);
                dayLoad[loadKey] = dayLoad.TryGetValue(loadKey, out var ln) ? ln + 1 : 1;
                if (!taBusy.TryGetValue(ta, out var set3)) taBusy[ta] = set3 = new HashSet<(string, int)>();
                set3.Add(best.Value);
                roomBusy.Add((room, best.Value.Item1, best.Value.Item2));
                foreach (var st in students)
                {
                    if (!studentDays.TryGetValue(st, out var d)) studentDays[st] = d = new HashSet<string>();
                    d.Add(best.Value.Item1);
                }
                uncolored.Remove(node);
            }
        }

        foreach (var (id, slot) in color)
        {
            var section = sectionsById[id];
            var same = section.Day == slot.Day && section.StartTime == Slots[slot.Slot].Start;
            preview.Sections[id] = slot;
            if (same) continue;
            changed++;
            if (!apply) continue;
            section.Day = slot.Day;
            section.StartTime = Slots[slot.Slot].Start;
            section.EndTime = Slots[slot.Slot].End;
            db.Sections.Update(section);
        }

        if (apply)
        {
            db.SaveChanges();
            db.Flush();
        }

        var after = Measure(db, preview);

        return new Dictionary<string, object?>
        {
            ["applied"] = apply,
            ["sectionsTotal"] = sections.Count,
            ["sectionsChanged"] = changed,
            ["sectionsUnplaced"] = unplaced,
            ["before"] = before,
            ["after"] = after
        };
    }
}
