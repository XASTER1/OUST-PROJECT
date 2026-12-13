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
