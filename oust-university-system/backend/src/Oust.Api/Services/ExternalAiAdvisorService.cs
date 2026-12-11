using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Oust.Api.Dtos;

namespace Oust.Api.Services;

/// <summary>
/// مزوّد خارجي اختياري (أي API متوافق مع OpenAI chat/completions).
/// بيتفعّل بس لو Ai:UseExternal = true و Ai:ApiKey موجود. وأي فشل بيرجع تلقائيًا
/// للمستشار المحلي، فالنظام عمره ما بيقف على مزوّد خارجي.
/// </summary>
public class ExternalAiAdvisorService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly RuleBasedAdvisorService _fallback;
    private readonly ILogger<ExternalAiAdvisorService> _logger;

    public ExternalAiAdvisorService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        RuleBasedAdvisorService fallback,
        ILogger<ExternalAiAdvisorService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _fallback = fallback;
        _logger = logger;
    }

    public async Task<AdvisorReply> AskAsync(AdvisorContext context, string message, CancellationToken cancellationToken)
    {
        var apiKey = _configuration["Ai:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return await _fallback.AskAsync(context, message, cancellationToken);

        try
        {
            var baseUrl = (_configuration["Ai:BaseUrl"] ?? "https://api.openai.com/v1").TrimEnd('/');
            var model = _configuration["Ai:Model"] ?? "gpt-4o-mini";

            var client = _httpClientFactory.CreateClient("ai");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model,
                temperature = 0.3,
                messages = new object[]
                {
                    new { role = "system", content = BuildSystemPrompt(context) },
                    new { role = "user", content = message }
                }
            };

            var response = await client.PostAsJsonAsync($"{baseUrl}/chat/completions", payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI provider returned {Status}. Falling back to the local advisor.", (int)response.StatusCode);
                return await _fallback.AskAsync(context, message, cancellationToken);
            }

            using var document = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
            if (document is null)
                return await _fallback.AskAsync(context, message, cancellationToken);

            var text = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(text))
                return await _fallback.AskAsync(context, message, cancellationToken);

            return new AdvisorReply
            {
                Intent = "external",
                Answer = text.Trim(),
                Bullets = new List<string>(),
                Suggestions = new List<string>
                {
                    "اشرحلي موضوع تاني من مقرراتي", "اقترح مواد الترم الجاي", "في تعارض في جدولي؟"
                }
            };
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "AI provider call failed. Falling back to the local advisor.");
            return await _fallback.AskAsync(context, message, cancellationToken);
        }
    }

    private static string BuildSystemPrompt(AdvisorContext context)
    {
        var builder = new StringBuilder();
        builder.AppendLine("أنت مستشار أكاديمي في جامعة العبور للعلوم والتكنولوجيا (OUST).");
        builder.AppendLine("جاوب بالعربي المصري المبسّط، في نقاط قصيرة، وبدون مقدمات.");
        builder.AppendLine($"الطالب: {context.StudentName} — {context.FacultyName} — الفرقة {context.LevelNumber}.");
        builder.AppendLine($"الحد الأقصى للتحميل: {context.MaxCreditHours} ساعة معتمدة.");
        builder.AppendLine("مقررات فرقته:");
        foreach (var course in context.Courses.Take(30))
        {
            builder.AppendLine($"- {course.Code} {course.NameAr} ({course.CreditHours} ساعات) — محاور: {course.Topics}");
        }
        if (context.EnrolledCodes.Count > 0)
            builder.AppendLine("مسجّل بالفعل في: " + string.Join(", ", context.EnrolledCodes));
        if (context.Grades.Count > 0)
            builder.AppendLine("درجاته: " + string.Join(", ", context.Grades.Select(g => $"{g.CourseName} {g.Percent:F0}%")));
        return builder.ToString();
    }
}
