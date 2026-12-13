using Oust.Api.Dtos;
using Oust.Api.Models;

namespace Oust.Api.Services;

/// <summary>تحويل الكيانات لـDTOs — مكان واحد عشان كل الـendpoints ترجّع نفس الشكل.</summary>
public static class Mappers
{
    public static UserDto ToUserDto(AppUser user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Code = user.Username,
        FullName = user.FullName,
        Role = user.Role.ToString(),
        FacultyId = user.FacultyId,
        FacultyName = user.Faculty?.NameAr ?? string.Empty,
        LevelId = user.LevelId,
        LevelName = user.Level?.NameAr ?? string.Empty,
        MustChangePassword = user.MustChangePassword,
        Email = user.Email,
        Gpa = user.Gpa
    };

    public static ComponentDto ToComponentDto(GradeComponent component, decimal? score = null) => new()
    {
        Id = component.Id,
        Name = component.Name,
        Weight = component.Weight,
        MaxScore = component.MaxScore,
        Score = score
    };

    public static CourseDto ToCourseDto(Course course, int sectionCount = 0) => new()
    {
        Id = course.Id,
        Code = course.Code,
        NameAr = course.NameAr,
        CreditHours = course.CreditHours,
        LevelNumber = course.LevelNumber,
        FacultyId = course.FacultyId,
        Description = course.Description,
        Topics = course.TopicList(),
        PrerequisiteCode = course.PrerequisiteCode ?? string.Empty,
        Components = course.Components.OrderBy(c => c.Id).Select(c => ToComponentDto(c)).ToList(),
        Sections = sectionCount
    };

    public static SectionDto ToSectionDto(Section section, Course course) => new()
    {
        Id = section.Id,
        CourseId = section.CourseId,
        CourseCode = course?.Code ?? string.Empty,
        CourseName = course?.NameAr ?? string.Empty,
        Day = section.Day,
        StartTime = section.StartTime,
        EndTime = section.EndTime,
        Room = section.Room,
        DoctorName = section.Doctor?.FullName ?? string.Empty,
        TaName = section.TeachingAssistant?.FullName ?? string.Empty,
        CreditHours = course?.CreditHours ?? 0
    };

    /// <summary>مقرر من منظور الطالب: المكوّنات + المجموع + التقدير.</summary>
    public static StudentCourseDto ToStudentCourseDto(Enrollment enrollment, Course course, Section section)
    {
        var scores = enrollment.GradeEntries
            .GroupBy(g => g.ComponentId)
            .ToDictionary(g => g.Key, g => g.First().Score);

        var components = course.Components
            .OrderBy(c => c.Id)
            .Select(c => ToComponentDto(c, scores.TryGetValue(c.Id, out var score) ? score : null))
            .ToList();

        var result = GradeCalculator.Compute(course.Components, scores);

        return new StudentCourseDto
        {
            EnrollmentId = enrollment.Id,
            CourseId = course.Id,
            Code = course.Code,
            NameAr = course.NameAr,
            CreditHours = course.CreditHours,
            Components = components,
            Total = result.Total,
            Percent = result.Percent,
            Letter = result.Letter,
            Points = result.Points,
            DoctorName = section?.Doctor?.FullName ?? string.Empty,
            SectionName = section == null ? string.Empty : $"{course.Code} — سكشن {section.Id}",
            Day = section?.Day ?? string.Empty,
            StartTime = section?.StartTime ?? string.Empty,
            EndTime = section?.EndTime ?? string.Empty,
            Room = section?.Room ?? string.Empty
        };
    }
}
