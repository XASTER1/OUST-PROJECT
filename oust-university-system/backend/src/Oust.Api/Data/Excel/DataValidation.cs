using System.Text.RegularExpressions;
using Oust.Api.Models;

namespace Oust.Api.Data.Excel;

/// <summary>
/// التحقق من المدخلات (قبل أي كتابة) + فحص دوري لصفوف الملف نفسه.
/// القاعدة: أي مدخل غلط بيترفض برسالة واضحة، وأي صف قديم غلط بيتكشف ويتشال
/// من الملف بسطر في شيت Data بيقول السبب.
/// </summary>
public static class DataValidation
{
    private static readonly Regex StudentCode = new(@"^[A-Z]{2,4}-[1-4]-\d{4}$", RegexOptions.Compiled);
    private static readonly Regex StaffCode = new(@"^(DR|TA)-[A-Z]{2,4}-\d{2,3}$", RegexOptions.Compiled);
    private static readonly Regex AdminCode = new(@"^admin$", RegexOptions.Compiled);
    private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public static string CodeProblem(string code, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(code)) return "الكود مطلوب.";
        var trimmed = code.Trim();
        if (trimmed.Length > 24) return "الكود طويل جدًا.";
        return role switch
        {
            UserRole.Student => StudentCode.IsMatch(trimmed) ? null : "يجب أن يكون كود الطالب بالشكل CS-1-0001.",
            UserRole.Doctor => StaffCode.IsMatch(trimmed) && trimmed.StartsWith("DR-") ? null : "يجب أن يكون كود الدكتور بالشكل DR-CS-01.",
            UserRole.Ta => StaffCode.IsMatch(trimmed) && trimmed.StartsWith("TA-") ? null : "يجب أن يكون كود المعيد بالشكل TA-CS-01.",
            _ => AdminCode.IsMatch(trimmed) ? null : "يجب أن يكون كود الإدارة admin."
        };
    }

    public static string NameProblem(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "الاسم مطلوب.";
        var trimmed = fullName.Trim();
        if (trimmed.Length < 3) return "الاسم قصير جدًا.";
        if (trimmed.Length > 80) return "الاسم طويل جدًا (الحد 80 حرف).";
        if (!trimmed.Any(char.IsLetter)) return "يجب أن يحتوي الاسم على حروف.";
        return null;
    }

    public static string EmailProblem(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "الإيميل مطلوب.";
        return Email.IsMatch(email.Trim()) ? null : "صيغة الإيميل غير صحيحة.";
    }

    /// <summary>فحص صفوف الملف: بيرجّع قائمة المشاكل، ولو fix=true بيشيل الصفوف الغلط ويسجلها.</summary>
    public static ValidationReport Audit(ExcelDataContext db, bool fix)
    {
        var report = new ValidationReport();
        var facultyIds = db.Faculties.Items.Select(f => f.Id).ToHashSet();
        var levelIds = db.Levels.Items.Select(l => l.Id).ToHashSet();
        var courseIds = db.Courses.Items.Select(c => c.Id).ToHashSet();

        var badUsers = new List<AppUser>();
        foreach (var user in db.Users.Items.ToList())
        {
            string problem = null;
            if (user.Role == UserRole.Student && !user.LevelId.HasValue) problem = "طالب بدون فرقة";
            else if (user.FacultyId.HasValue && !facultyIds.Contains(user.FacultyId.Value)) problem = "كلية غير موجودة";
            else if (user.LevelId.HasValue && !levelIds.Contains(user.LevelId.Value)) problem = "فرقة غير موجودة";
            else if (user.Role == UserRole.Student && CodeProblem(user.Username, user.Role) != null) problem = "كود طالب غير صحيح";
            else if ((user.Role == UserRole.Doctor || user.Role == UserRole.Ta) && CodeProblem(user.Username, user.Role) != null) problem = "كود هيئة غير صحيح";
            else if (string.IsNullOrWhiteSpace(user.PasswordHash)) problem = "بدون كلمة مرور";
            else if (EmailProblem(user.Email) != null) problem = "إيميل غير صحيح";

            if (problem == null) continue;
            report.Issues.Add(new ValidationIssue("Users", user.Id, user.Username, problem));
            if (fix) badUsers.Add(user);
        }

        foreach (var section in db.Sections.Items.ToList())
        {
            string problem = null;
            if (!courseIds.Contains(section.CourseId)) problem = "مقرر غير موجود";
            else if (db.Lectures.FirstOrDefault(l => l.Id == section.LectureId) == null) problem = "محاضرة غير موجودة";
            else if (db.Users.FirstOrDefault(u => u.Id == db.Lectures.First(l => l.Id == section.LectureId).DoctorId) == null) problem = "دكتور غير موجود";
            else if (db.Users.FirstOrDefault(u => u.Id == section.TaId) == null) problem = "معيد غير موجود";
            else if (string.IsNullOrWhiteSpace(section.Day) || string.IsNullOrWhiteSpace(section.StartTime)) problem = "موعد Section ناقص";

            if (problem == null) continue;
            report.Issues.Add(new ValidationIssue("Sections", section.Id, section.Id.ToString(), problem));
            if (fix) db.Sections.Remove(section);
        }

        foreach (var enrollment in db.Enrollments.Items.ToList())
        {
            string problem = null;
            if (db.Users.FirstOrDefault(u => u.Id == enrollment.StudentId) == null) problem = "طالب غير موجود";
            else if (db.Sections.FirstOrDefault(s => s.Id == enrollment.SectionId) == null) problem = "Section غير موجود";

            if (problem == null) continue;
            report.Issues.Add(new ValidationIssue("Enrollments", enrollment.Id, enrollment.Id.ToString(), problem));
            if (fix) db.Enrollments.Remove(enrollment);
        }

        if (fix && badUsers.Count > 0)
        {
            foreach (var user in badUsers)
            {
                foreach (var enrollment in db.Enrollments.Where(e => e.StudentId == user.Id).ToList()) db.Enrollments.Remove(enrollment);
                db.Users.Remove(user);
            }
        }

        if (fix) db.SaveChanges();

        report.Checked = db.Users.Count() + db.Sections.Count() + db.Enrollments.Count();
        report.Fixed = fix ? report.Issues.Count : 0;
        return report;
    }
}

public sealed class ValidationIssue
{
    public ValidationIssue(string table, int id, string key, string problem)
    {
        Table = table;
        Id = id;
        Key = key;
        Problem = problem;
    }

    public string Table { get; }
    public int Id { get; }
    public string Key { get; }
    public string Problem { get; }
}

public sealed class ValidationReport
{
    public int Checked { get; set; }
    public int Fixed { get; set; }
    public List<ValidationIssue> Issues { get; } = new();
}
