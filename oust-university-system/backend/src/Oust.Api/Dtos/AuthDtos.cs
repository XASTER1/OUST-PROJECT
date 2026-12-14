namespace Oust.Api.Dtos;

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? FacultyId { get; set; }
    public string FacultyName { get; set; }
    public string FacultyNameEn { get; set; } = string.Empty;
    public string Language { get; set; } = "ar";
    public int? LevelId { get; set; }
    public string LevelName { get; set; }
    public bool MustChangePassword { get; set; }
    public string Email { get; set; }
    public double Gpa { get; set; }
}
