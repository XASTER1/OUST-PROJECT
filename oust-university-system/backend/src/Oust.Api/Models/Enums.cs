namespace Oust.Api.Models;

/// <summary>أدوار المستخدمين في النظام.</summary>
public enum UserRole
{
    Admin = 0,
    Student = 1,
    Doctor = 2,
    Ta = 3
}

/// <summary>حالة تسجيل الطالب في سكشن.</summary>
public enum EnrollmentStatus
{
    Enrolled = 0,
    Dropped = 1,
    Completed = 2
}

/// <summary>نوع روم الشات: روم كلية أو روم فرقة.</summary>
public enum ChatRoomType
{
    Faculty = 0,
    Level = 1,
    General = 2
}
