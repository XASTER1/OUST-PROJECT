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
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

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
                await Task.Delay(Interval, stoppingToken);
                if (!_db.AutoSavePaused && _db.HasPendingChanges) _db.Flush();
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
