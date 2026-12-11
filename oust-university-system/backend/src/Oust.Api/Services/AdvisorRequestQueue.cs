using Oust.Api.DataStructures;
using Oust.Api.Dtos;

namespace Oust.Api.Services;

/// <summary>
/// طابور طلبات المستشار الذكي — طابور دائري بسعة ثابتة، والطلبات بتتنفذ بالترتيب اللي وصلت بيه
/// (عامل خلفي واحد بيسحب من الطابور). لو الطابور مليان بيرفض الطلب بأدب بدل ما يعلّق النظام.
///
/// التعقيد: TryEnqueue O(1) · Dequeue O(1) · المساحة O(capacity)
/// </summary>
public class AdvisorRequestQueue
{
    public sealed class AdvisorJob
    {
        public int Id { get; init; }
        public AdvisorContext Context { get; init; }
        public string Message { get; init; } = string.Empty;
        public TaskCompletionSource<AdvisorReply> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly CircularQueue<AdvisorJob> _queue;
    private readonly SemaphoreSlim _signal = new(0);
    private readonly object _gate = new();
    private int _lastId;
    private long _processed;

    public AdvisorRequestQueue(int capacity = 50) => _queue = new CircularQueue<AdvisorJob>(capacity);

    public int Capacity => _queue.Capacity;

    public int Pending
    {
        get { lock (_gate) return _queue.Count; }
    }

    public long Processed => Interlocked.Read(ref _processed);

    /// <summary>O(1) — بيرجع false لو الطابور مليان (الطلب بيترفض بأدب).</summary>
    public bool TryEnqueue(AdvisorContext context, string message, out AdvisorJob job)
    {
        job = new AdvisorJob
        {
            Id = Interlocked.Increment(ref _lastId),
            Context = context,
            Message = message
        };

        lock (_gate)
        {
            if (!_queue.Enqueue(job)) return false;
        }

        _signal.Release();
        return true;
    }

    public async Task<AdvisorJob> DequeueAsync(CancellationToken cancellationToken)
    {
        await _signal.WaitAsync(cancellationToken);
        lock (_gate)
        {
            _queue.TryDequeue(out var job);
            return job;
        }
    }

    public void MarkProcessed() => Interlocked.Increment(ref _processed);

    public IEnumerable<int> PendingIds()
    {
        lock (_gate) return _queue.Snapshot().Select(job => job.Id).ToList();
    }
}

/// <summary>العامل الخلفي: بيسحب الطلبات واحد ورا التاني وينفّذها، فالترتيب مضمون (FIFO).</summary>
public class AdvisorQueueWorker : BackgroundService
{
    private readonly AdvisorRequestQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AdvisorQueueWorker> _logger;

    public AdvisorQueueWorker(
        AdvisorRequestQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<AdvisorQueueWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            AdvisorRequestQueue.AdvisorJob job;
            try
            {
                job = await _queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var router = scope.ServiceProvider.GetRequiredService<AiAdvisorRouter>();
                var reply = await router.AskAsync(job.Context, job.Message, stoppingToken);
                job.Completion.TrySetResult(reply);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Advisor job {JobId} failed", job.Id);
                job.Completion.TrySetException(exception);
            }
            finally
            {
                _queue.MarkProcessed();
            }
        }
    }
}

/// <summary>
/// قائمة انتظار السكاشن اللي وصلت للحد الأقصى — طابور دائري لكل سكشن (سعة 50).
/// التعقيد: Enqueue/Position O(n) بحجم القائمة (أقصى 50) والمساحة O(sections × capacity)
/// </summary>
public class SectionWaitingList
{
    public const int CapacityPerSection = 50;

    private readonly Dictionary<int, CircularQueue<int>> _sections = new();
    private readonly object _gate = new();

    /// <summary>O(1) — بيرجع رقم الدور (1 = الأول)، أو -1 لو القائمة مليانة، أو 0 لو مسجّل بالفعل.</summary>
    public int Enqueue(int sectionId, int studentId)
    {
        lock (_gate)
        {
            if (!_sections.TryGetValue(sectionId, out var queue))
            {
                queue = new CircularQueue<int>(CapacityPerSection);
                _sections[sectionId] = queue;
            }

            foreach (var existing in queue.Snapshot())
            {
                if (existing == studentId) return 0;
            }

            if (!queue.Enqueue(studentId)) return -1;

            var position = 0;
            foreach (var _ in queue.Snapshot()) position++;
            return position;
        }
    }

    public int Position(int sectionId, int studentId)
    {
        lock (_gate)
        {
            if (!_sections.TryGetValue(sectionId, out var queue)) return -1;
            var position = 0;
            foreach (var existing in queue.Snapshot())
            {
                position++;
                if (existing == studentId) return position;
            }
            return -1;
        }
    }

    public IReadOnlyList<int> Waiting(int sectionId)
    {
        lock (_gate)
        {
            return _sections.TryGetValue(sectionId, out var queue)
                ? queue.Snapshot().ToList()
                : Array.Empty<int>();
        }
    }
}
