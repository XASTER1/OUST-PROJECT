using Oust.Api.Dtos;

namespace Oust.Api.Services;

/// <summary>
/// بيختار المزوّد المناسب: المحلي افتراضيًا، والخارجي لو الإعدادات مفعّلاها وفيه مفتاح.
/// </summary>
public class AiAdvisorRouter
{
    private readonly RuleBasedAdvisorService _local;
    private readonly ExternalAiAdvisorService _external;
    private readonly IConfiguration _configuration;

    public AiAdvisorRouter(RuleBasedAdvisorService local, ExternalAiAdvisorService external, IConfiguration configuration)
    {
        _local = local;
        _external = external;
        _configuration = configuration;
    }

    public string ActiveProvider =>
        _configuration.GetValue<bool>("Ai:UseExternal") && !string.IsNullOrWhiteSpace(_configuration["Ai:ApiKey"])
            ? "external"
            : "rule-based";

    public Task<AdvisorReply> AskAsync(AdvisorContext context, string message, CancellationToken cancellationToken = default) =>
        ActiveProvider == "external"
            ? _external.AskAsync(context, message, cancellationToken)
            : _local.AskAsync(context, message, cancellationToken);
}
