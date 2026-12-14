using Oust.Api.Data.Excel;

namespace Oust.Api.Services;

/// <summary>
/// الحفظ في ملف Excel بيحصل في الخلفية: أي تغيير بيعلّم الملف "متغيّر"،
/// والخدمة دي بتكتبه كل ثانيتين (أو عند إغلاق التطبيق). كده الطلبات مش بتستنى كتابة 16 ميجا.
/// </summary>
public sealed class ExcelAutoSaveService : BackgroundService
{
    private readonly ExcelDataContext _db;
    private readonly ILogger<ExcelAutoSaveService> _logger;
    // كل ما الفترة تقصر، كل ما الحفظ ياخد القفل أكتر ويوقف الطلبات اللي بتقرأ في نفس اللحظة.
    // 10 ثواني: تغييرات المستخدم بتتحفظ بسرعة كفاية، والقفل بيتاخد أقل بـ5 مرات.
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10); // أقصى مدة انتظار لو مفيش أي تغيير

    public ExcelAutoSaveService(ExcelDataContext db, ILogger<ExcelAutoSaveService> logger)
    {
        _db = db;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // بنستنى إشارة تغيير، ومعاها مهلة قصيرة عشان الكتابة ما تبقاش لكل طلب.
                // النتيجة: أقصى وقت ممكن يضيع في انهيار مفاجئ بقى أقل من ثانية بدل 10 ثواني.
                var signalled = await _db.SaveSignal.WaitAsync(Interval, stoppingToken);
                if (signalled) await Task.Delay(TimeSpan.FromMilliseconds(700), stoppingToken);
                if (_db.AutoSavePaused || !_db.HasPendingChanges) continue;
                // الحفظ على خيط مستقل: كتابة 19 ميجا مش بتاكل خيط من thread pool الطلبات
                await Task.Factory.StartNew(() => _db.Flush(), CancellationToken.None,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "فشل حفظ ملف البيانات في الخلفية");
            }
        }

        try
        {
            if (!_db.AutoSavePaused && _db.HasPendingChanges) _db.Flush();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "فشل حفظ ملف البيانات عند الإغلاق");
        }
    }
}
