using System.Security.Claims;
using Oust.Api.Models;

namespace Oust.Api.Services;

public static class ClaimsHelper
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var raw = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(raw, out var id) ? id : 0;
    }

    public static UserRole? GetRole(this ClaimsPrincipal user)
    {
        var raw = user?.FindFirst(ClaimTypes.Role)?.Value;
        return Enum.TryParse<UserRole>(raw, out var role) ? role : null;
    }

    public static int? GetFacultyId(this ClaimsPrincipal user)
    {
        var raw = user?.FindFirst("facultyId")?.Value;
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static int? GetLevelId(this ClaimsPrincipal user)
    {
        var raw = user?.FindFirst("levelId")?.Value;
        return int.TryParse(raw, out var id) ? id : null;
    }
}
