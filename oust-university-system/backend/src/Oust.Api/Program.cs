//
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Oust.Api.Data;
using Oust.Api.Data.Excel;
using Oust.Api.Hubs;
using Oust.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

// ------------------------------- طبقة البيانات: ملف Excel واحد -------------------------------
// مفيش SQL Server ولا EF: الجداول بتتحمّل من ملف .xlsx عند التشغيل وبتتحفظ فيه عند أي تعديل.
builder.Services.AddSingleton<ExcelEncryption>();
builder.Services.AddSingleton<ExcelDataContext>();
builder.Services.AddHostedService<ExcelAutoSaveService>();

// ------------------------------- المصادقة والتوكن -------------------------------
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtOptions = new JwtOptions
{
    Key = jwtSection["Key"] ?? "OUST-dev-signing-key-change-before-production-1234567890",
    Issuer = jwtSection["Issuer"] ?? "oust-api",
    Audience = jwtSection["Audience"] ?? "oust-client",
    ExpiryHours = int.TryParse(jwtSection["ExpiryHours"], out var hours) ? hours : 12
};

builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<LoginSessionService>();
builder.Services.AddSingleton<LoginThrottle>();

// ------------------------------- المستشار الذكي -------------------------------
builder.Services.AddScoped<RuleBasedAdvisorService>();
builder.Services.AddScoped<ExternalAiAdvisorService>();
builder.Services.AddScoped<AiAdvisorRouter>();
builder.Services.AddScoped<IAiAdvisorService, RuleBasedAdvisorService>();

// ------- خدمات مبنية على بنيات البيانات المكتوبة بأيدينا (DataStructures) -------
builder.Services.AddSingleton<ChatHistoryCache>();
builder.Services.AddSingleton<GradeUndoService>();
builder.Services.AddSingleton<AdvisorRequestQueue>();
builder.Services.AddSingleton<SectionWaitingList>();
builder.Services.AddSingleton<SessionDirectory>();
builder.Services.AddSingleton<MetricsService>();
builder.Services.AddHostedService<AdvisorQueueWorker>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromMinutes(2)
        };

        // SignalR بيبعت التوكن في query string لأن الـWebSocket مش بيسمح بـheaders.
        options.Events = new JwtBearerEvents
        {
            // توكن اتلغى بالخروج ما يبقاش شغال: بنتأكد إن الجلسة لسه مفتوحة في LoginSessions
            OnTokenValidated = context =>
            {
                var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value
                          ?? context.Principal?.FindFirst("jti")?.Value;
                if (string.IsNullOrEmpty(jti)) return Task.CompletedTask;
                var sessions = context.HttpContext.RequestServices.GetRequiredService<LoginSessionService>();
                if (!sessions.IsActive(jti))
                {
                    // الجلسة اتقفلت: يا إما خروج، يا إما الحساب اتفتح في مكان تاني.
                    context.HttpContext.Items["session_closed"] = sessions.WasReplaced(jti) ? "replaced" : "closed";
                    context.Fail("الجلسة اتقفلت — سجّل الدخول تاني.");
                }
                return Task.CompletedTask;
            },
            // رد واضح للواجهة: 401 مع كود يفرّق بين «الحساب مفتوح في جلسة أخرى» و«انتهت صلاحية الجلسة».
            OnChallenge = context =>
            {
                if (context.AuthenticateFailure == null) return Task.CompletedTask;
                context.HandleResponse();
                var reason = context.HttpContext.Items["session_closed"] as string ?? "unauthorized";
                var message = reason == "replaced"
                    ? "هذا الحساب مفتوح في جلسة أخرى. تم إنهاء هذه الجلسة، يرجى تسجيل الدخول مرة أخرى."
                    : "انتهت صلاحية الجلسة. يرجى تسجيل الدخول مرة أخرى.";
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                return context.Response.WriteAsync(
                    System.Text.Json.JsonSerializer.Serialize(new { message, code = reason }));
            },
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/hubs/chat"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ------------------------------- CORS للواجهة -------------------------------
var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("web", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
    });
});

var app = builder.Build();

// ------------------------------- هيدرات أمان لكل رد -------------------------------
// الـAPI بيرجّع JSON بس، فالهيدرات دي بتقفل تصنيف المحتوى والتضمين في إطار،
// وبتفرض HTTPS، وبتمنع أي سكربت أو ستايل من بره في ردود الـAPI.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
    headers["Cross-Origin-Resource-Policy"] = "same-site";
    // الخدمة ورا بروكسي Railway، فالطلب بيوصل HTTP والـscheme الأصلي في X-Forwarded-Proto.
    var forwardedProto = context.Request.Headers["X-Forwarded-Proto"].ToString();
    if (context.Request.IsHttps || string.Equals(forwardedProto, "https", StringComparison.OrdinalIgnoreCase))
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    await next();
});


// ------------------------------- تهيئة ملف البيانات -------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ExcelDataContext>();
    var passwords = scope.ServiceProvider.GetRequiredService<PasswordService>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    if (app.Configuration.GetValue("Excel:Seed", true))
    {
        ExcelSeeder.SeedIfEmpty(db, passwords, app.Configuration, logger);
    }

    logger.LogInformation("قاعدة البيانات جاهزة: {Users} مستخدم، {Enrollments} تسجيل، الملف {Path}",
        db.Users.Count(), db.Enrollments.Count(), db.FilePath);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("web");
app.UseAuthentication();

// كل تعديل بيتكتب في شيت Data بمعرفة مين عمله — الـmiddleware دي بتحدد الفاعل من التوكن.
app.Use(async (context, next) =>
{
    var db = context.RequestServices.GetRequiredService<ExcelDataContext>();
    var identity = context.User?.Identity;
    if (identity != null && identity.IsAuthenticated)
    {
        var idClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        db.ActorUserId = int.TryParse(idClaim, out var id) ? id : null;
        db.ActorRole = context.User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
    }
    else
    {
        db.ActorUserId = null;
        db.ActorRole = "Anonymous";
    }
    await next();
});

app.UseAuthorization();

// ------- ردود الـAPI فيها بيانات مستخدم: ممنوع أي كاش -------
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        return Task.CompletedTask;
    });
    await next();
});

// ------- KPIs: بنقيس كل طلب (زمن الاستجابة + الكود) وبنعرضها في /metrics -------
app.Use(async (context, next) =>
{
    var metrics = context.RequestServices.GetRequiredService<MetricsService>();
    var watch = System.Diagnostics.Stopwatch.StartNew();
    await next();
    watch.Stop();
    metrics.Record(context.Request.Path.Value ?? "/", watch.Elapsed.TotalMilliseconds, context.Response.StatusCode);
});

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapGet("/api/health", (AiAdvisorRouter ai, ExcelDataContext db) => Results.Ok(new
{
    status = "ok",
    service = "oust-api",
    aiProvider = ai.ActiveProvider,
    dataStore = new
    {
        engine = "excel",
        file = Path.GetFileName(db.FilePath),
        users = db.Users.Count(),
        courses = db.Courses.Count(),
        sections = db.Sections.Count(),
        enrollments = db.Enrollments.Count(),
        loginSessions = db.LoginSessions.Count(),
        lastSavedAt = db.LastSavedAt,
        lastSaveError = db.LastSaveError,
        pendingChanges = db.PendingChanges,
        fileBytes = File.Exists(db.FilePath) ? new FileInfo(db.FilePath).Length : 0
    },
    time = DateTime.UtcNow
}));

// ------- /metrics: مؤشرات الأداء (KPIs) — عدد الطلبات، زمن الاستجابة، معدل الأخطاء -------
app.MapGet("/metrics", (MetricsService metrics, SessionDirectory sessions, ChatHistoryCache chatCache, AdvisorRequestQueue queue) => Results.Ok(new
{
    service = "oust-api",
    http = metrics.Snapshot(),
    sessions = new
    {
        active = sessions.Count,
        buckets = sessions.BucketCount,
        loadFactor = Math.Round(sessions.LoadFactor, 3),
        rehashCount = sessions.RehashCount
    },
    chatCache = new { rooms = chatCache.RoomCount, capacityPerRoom = ChatHistoryCache.CapacityPerRoom },
    advisorQueue = new { capacity = queue.Capacity, pending = queue.Pending, processed = queue.Processed }
})).RequireAuthorization(policy => policy.RequireRole("Admin"));


app.Run();

// إعادة بناء الخدمة بعد تغيير كلمة مرور الإدارة (PR تحقق فقط).

// إعادة بناء لاختبار ثبات البيانات بعد إعادة التشغيل.

// إعادة بناء للتأكد إن حذف الحساب المؤقت اتحفظ.

// إعادة تشغيل بعد فشل حفظ (OutOfMemory) عشان الخدمة تقرأ آخر ملف سليم من الفوليوم.

// إعادة تشغيل بعد إعادة تقسيم السكاشن للتحقق من الربط بعد التحميل من الملف.

// إعادة تشغيل بعد إعادة التقسيم للتأكد من اللي اتحفظ فعلًا.

// إعادة تشغيل بعد ربط المعيدين، عشان نقرأ التوزيع من الملف نفسه.

// إعادة تشغيل عشان الذاكرة ترجع للملف المحفوظ بعد فشل الحفظ.

// إعادة تشغيل للتحقق من ملف 13 ميجا اللي اتكتب بالكاتب الجديد.
