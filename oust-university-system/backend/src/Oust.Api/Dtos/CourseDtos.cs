namespace Oust.Api.Dtos;

public class ComponentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public decimal MaxScore { get; set; }
    public decimal? Score { get; set; }
}

public class CourseDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public int CreditHours { get; set; }
    public int LevelNumber { get; set; }
    public int FacultyId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string[] Topics { get; set; } = Array.Empty<string>();
    public string PrerequisiteCode { get; set; } = string.Empty;
    public List<ComponentDto> Components { get; set; } = new();
    public int Sections { get; set; }
}
