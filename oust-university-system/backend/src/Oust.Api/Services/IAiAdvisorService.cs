using Oust.Api.Dtos;

namespace Oust.Api.Services;

/// <summary>
/// عقد المستشار الذكي. أي مزوّد (محلي أو خارجي) لازم ينفّذ الواجهة دي،
/// فالتبديل بينهم بيحصل من الإعدادات بدون تغيير في الكود اللي بيستخدمه.
/// </summary>
public interface IAiAdvisorService
{
    string Name { get; }

    Task<AdvisorReply> AskAsync(AdvisorContext context, string message, CancellationToken cancellationToken = default);
}
