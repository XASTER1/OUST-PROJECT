using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>نتيجة حساب المعدل لطالب: الفصلي والتراكمي، مع عدد الفصول اللي فيها درجات فعلاً.</summary>
public sealed record GpaResult(
    decimal SemesterGpa,
    decimal CumulativeGpa,
    int GradedCourses,
    decimal GradedCredits,
    decimal TotalPoints,
    int TermsWithGrades,
    string Semester);

/// <summary>
/// حساب المعدل من الدرجات والساعات المعتمدة، بسلم كل كلية (FacultyScale).
/// المعدل الفصلي = Σ(نقاط المقرر × ساعاته) ÷ Σ الساعات المسجلة في الفصل (دليل ص.17، 37، 53).
/// التراكمي نفس المعادلة على كل الفصول اللي فيها درجات. مقرر بلا أي درجة مسجلة لا يُحتسب صفرًا،
/// لأنه لسه ما اتقيّمش.
/// </summary>
public static class GpaService
{
    public static GpaResult Compute(IEnumerable<Enrollment> enrollments, string currentSemester, string? facultyCode)
    {
        var graded = enrollments
            .Where(e => e.Course != null && e.GradeEntries.Count > 0)
            .Select(e =>
            {
                var scores = e.GradeEntries
                    .GroupBy(g => g.ComponentId)
                    .ToDictionary(g => g.Key, g => g.First().Score);
                var result = GradeCalculator.Compute(e.Course!.Components, scores, facultyCode);
                return new
                {
                    e.Semester,
                    Credits = (decimal)e.Course.CreditHours,
                    result.Points,
                    result.Percent
                };
            })
            .ToList();

        var terms = graded.Select(g => g.Semester).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();

        var semesterRows = graded.Where(g => string.Equals(g.Semester, currentSemester, StringComparison.OrdinalIgnoreCase)).ToList();
        var semesterCredits = semesterRows.Sum(r => r.Credits);
        var semesterPoints = semesterRows.Sum(r => r.Points * r.Credits);
        var semesterGpa = semesterCredits == 0m ? 0m : semesterPoints / semesterCredits;

        var allCredits = graded.Sum(g => g.Credits);
        var allPoints = graded.Sum(g => g.Points * g.Credits);
        var cgpa = allCredits == 0m ? 0m : allPoints / allCredits;

        return new GpaResult(
            Math.Round(semesterGpa, 4),
            Math.Round(cgpa, 4),
            graded.Count,
            allCredits,
            allPoints,
            terms.Count,
            currentSemester);
    }
}

/// <summary>
/// معدل كل الطلبة محسوب من الدرجات مرة واحدة، عشان كل الشاشات تقرأ نفس الرقم.
/// عمود Gpa المخزّن في الملف فضل للتوافق مع البيانات القديمة، ومش مصدر عرض لأي شاشة.
/// </summary>
public static class GpaIndex
{
    public static Dictionary<int, decimal> Build(Data.Excel.ExcelDataContext db, string semester)
    {
        var byStudent = new Dictionary<int, List<Enrollment>>();
        foreach (var enrollment in db.Enrollments.Items)
        {
            if (!byStudent.TryGetValue(enrollment.StudentId, out var list))
            {
                list = new List<Enrollment>();
                byStudent[enrollment.StudentId] = list;
            }
            list.Add(enrollment);
        }

        var facultyCodeById = db.Users.Items
            .Where(u => u.Role == UserRole.Student)
            .ToDictionary(u => u.Id, u => u.Faculty != null ? u.Faculty.Code : null);

        var result = new Dictionary<int, decimal>(byStudent.Count);
        foreach (var pair in byStudent)
        {
            facultyCodeById.TryGetValue(pair.Key, out var code);
            var gpa = GpaService.Compute(pair.Value, semester, code);
            result[pair.Key] = gpa.CumulativeGpa > 0m ? gpa.CumulativeGpa : gpa.SemesterGpa;
        }
        return result;
    }
}
