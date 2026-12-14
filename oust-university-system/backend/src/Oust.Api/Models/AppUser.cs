namespace Oust.Api.Models;

/// <summary>حساب مستخدم: طالب أو دكتور أو معيد أو إدارة. كلمة المرور مخزّنة كـPBKDF2 hash فقط.</summary>
public class AppUser
{
    public int Id { get; set; }

    /// <summary>الرقم الجامعي (مثال: CS-1-0001) أو اسم مستخدم الهيئة (DR-CS-01 / TA-CS-01 / admin).</summary>
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public int? FacultyId { get; set; }
    public Faculty Faculty { get; set; }

    public int? LevelId { get; set; }
    public Level Level { get; set; }

    /// <summary>لازم يغيّر كلمة المرور عند أول دخول (باسورد الفرقة الموحّد).</summary>
    public bool MustChangePassword { get; set; }

    /// <summary>لغة الواجهة المفضّلة للمستخدم: ar أو en.</summary>
    public string Language { get; set; } = "ar";

    /// <summary>الإيقاف بدل الحذف. الحذف النهائي متاح للإدارة فقط.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public double Gpa { get; set; }

    public List<Enrollment> Enrollments { get; set; } = new();
    public List<ChatMessage> Messages { get; set; } = new();
}
