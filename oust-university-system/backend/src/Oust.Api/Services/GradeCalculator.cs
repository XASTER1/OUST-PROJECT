namespace Oust.Api.Services;

public class GradeResult
{
    public decimal Total { get; set; }
    public decimal Percent { get; set; }
    public string Letter { get; set; } = "F";
    public decimal Points { get; set; }
}

/// <summary>
/// حساب درجة المقرر من مكوّناته: كل مكوّن له وزن ونسبة، والمجموع = Σ (الدرجة ÷ العظمى × الوزن).
/// </summary>
public static class GradeCalculator
{
    public static GradeResult Compute(IEnumerable<Models.GradeComponent> components, IReadOnlyDictionary<int, decimal?> scores)
        => Compute(components, scores, null);

    /// <summary>نفس الحساب، بسلم الكلية (كل كلية سلمها مختلف — FacultyScale).</summary>
    public static GradeResult Compute(IEnumerable<Models.GradeComponent> components, IReadOnlyDictionary<int, decimal?> scores, string? facultyCode)
    {
        decimal total = 0m;
        decimal weightSum = 0m;

        foreach (var component in components)
        {
            weightSum += component.Weight;
            if (scores.TryGetValue(component.Id, out var score) && score.HasValue)
            {
                var ratio = component.MaxScore == 0m ? 0m : score.Value / component.MaxScore;
                total += ratio * component.Weight;
            }
        }

        var percent = weightSum == 0m ? 0m : total / weightSum * 100m;
        var (letter, points) = FacultyScale.Grade(percent, facultyCode);

        return new GradeResult
        {
            Total = Math.Round(total, 2),
            Percent = Math.Round(percent, 1),
            Letter = letter,
            Points = points
        };
    }

    public static (string Letter, decimal Points) Letter(decimal percent) => percent switch
    {
        >= 90m => ("A", 4.0m),
        >= 85m => ("A-", 3.7m),
        >= 80m => ("B+", 3.3m),
        >= 75m => ("B", 3.0m),
        >= 70m => ("C+", 2.7m),
        >= 65m => ("C", 2.3m),
        >= 60m => ("D", 2.0m),
        _ => ("F", 0.0m)
    };
}
