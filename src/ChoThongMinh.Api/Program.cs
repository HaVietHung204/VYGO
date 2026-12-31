using System.Threading.RateLimiting;
using ChoThongMinh.Api;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using ChoThongMinh.Core.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Scalar.AspNetCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;
// Bản đã đóng gói: mọi tệp nằm cạnh chương trình, mở từ đâu cũng phải tìm thấy.
var packed = File.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html"));
var builder = WebApplication.CreateBuilder(packed ? new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory } : new WebApplicationOptions { Args = args });
builder.Host.UseWindowsService(o => o.ServiceName = "ChoThongMinh");
// Cài đặt riêng của máy nằm cạnh chương trình, hoặc trong thư mục dữ liệu khi cài bằng bộ cài.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables().AddCommandLine(args);
if (builder.Configuration["DataDir"] is { Length: > 0 } own) builder.Configuration.AddJsonFile(Path.GetFullPath(Path.Combine(own, "appsettings.Local.json"), builder.Environment.ContentRootPath), optional: true).AddEnvironmentVariables().AddCommandLine(args);
var cfg = builder.Configuration;

// Đo AI trên thư mục ảnh rồi thoát, không cần cơ sở dữ liệu: dotnet run --project src/ChoThongMinh.Api -- --measure đường-dẫn-thư-mục-ảnh
if (cfg["measure"] is { Length: > 0 } photos) return await Measure.Run(photos, Path.Combine(Path.GetFullPath(cfg["DataDir"] ?? "App_Data", builder.Environment.ContentRootPath), "models"), cfg);

// Trình diễn: --demo true, hoặc --demo new để xóa chợ trình diễn cũ và tạo lại.
var demo = cfg["Demo"] is "true" or "True" or "new"; var listen = cfg["Listen"] is { Length: > 0 } l ? l : demo ? "http://localhost:5090" : null; if (listen is not null) builder.WebHost.UseUrls(listen);

var dataDir = Path.GetFullPath(cfg["DataDir"] ?? "App_Data", builder.Environment.ContentRootPath); var modelsDir = Path.Combine(dataDir, "models");
if (demo && !dataDir.EndsWith("demo")) dataDir = Path.Combine(dataDir, "demo");
var filesDir = Path.Combine(dataDir, "files");
Directory.CreateDirectory(filesDir);
// Dữ liệu gửi lên thường chỉ vài KB; chỗ nào nhận ảnh, âm thanh thì tự đặt mức riêng.
builder.WebHost.ConfigureKestrel(o => { o.AddServerHeader = false; o.Limits.MaxRequestBodySize = 1024 * 1024; });
// HTTPS trong mạng nội bộ: Https:Port là cổng, 0 là tắt.
if (cfg.GetValue("Https:Port", 0) is > 0 and var secure)
{
    try
    {
        var https = new LocalHttps(dataDir, secure); https.Site(); builder.Services.AddSingleton(https);
        builder.WebHost.UseUrls($"{listen ?? cfg["urls"] ?? "http://localhost:5080"};https://0.0.0.0:{secure}").ConfigureKestrel(o => o.ConfigureHttpsDefaults(h => h.ServerCertificateSelector = (_, _) => https.Site()));
    }
    // Không lập được chứng chỉ thì vẫn bán được trên máy chủ; /api/v1/https báo tắt để bộ cài và người dùng biết.
    catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or IOException or UnauthorizedAccessException) { Console.Error.WriteLine("Không bật được HTTPS: " + e.Message); }
}

var conn = cfg.GetConnectionString("Main");
if (string.IsNullOrEmpty(conn)) throw new InvalidOperationException("Thiếu ConnectionStrings:Main. Xem README.md.");
if (demo) { conn = DemoData.Connection(conn); await DemoData.Prepare(conn, cfg["Demo"] == "new"); }
var backup = new BackupOptions(conn, Path.GetFullPath(cfg["Backup:Folder"] is { Length: > 0 } bf ? bf : "backups", dataDir), filesDir, !demo && cfg.GetValue("Backup:Enabled", true), cfg.GetValue("Backup:Keep", 14), cfg["Backup:ToolsDir"]);
// Khôi phục rồi thoát: dotnet run --project src/ChoThongMinh.Api -- --restore đường-dẫn.zip
if (cfg["restore"] is { Length: > 0 } zip)
{
    try { await new BackupService(backup, LoggerFactory.Create(l => l.AddConsole()).CreateLogger<BackupService>()).Restore(zip, default); Console.WriteLine("Đã khôi phục xong. Chạy lại chương trình như bình thường."); return 0; }
    catch (Exception e) when (e is IOException or InvalidDataException or MySql.Data.MySqlClient.MySqlException) { Console.Error.WriteLine("Không khôi phục được: " + e.Message); return 1; }
}
builder.Services.AddSingleton(backup).AddSingleton<BackupService>().AddHostedService(s => s.GetRequiredService<BackupService>());
builder.Services.AddDbContext<AppDb>(o => o.UseMySQL(conn));

var jwt = new JwtIssuer(cfg, dataDir);
builder.Services.AddSingleton<IAccessTokenIssuer>(jwt);
builder.Services.AddSingleton(new ReleaseFolder(Path.Combine(dataDir, "scale-releases"))).AddSingleton(new AppVersionDto(WebBuild.Read(), demo ? DemoData.Info : null));
builder.Services.AddSingleton<IFileStore>(new DiskFileStore(filesDir));
builder.Services.AddScoped<CurrentUser>().AddScoped<Access>().AddScoped<SampleData>().AddScoped<DemoData>().AddScoped<AuthService>().AddScoped<MarketService>()
    .AddScoped<StallService>().AddScoped<CatalogService>().AddScoped<ProductService>().AddScoped<StockService>()
    .AddScoped<SaleService>().AddScoped<RecognitionService>().AddScoped<DishService>().AddScoped<AssistantService>()
    .AddScoped<OrderService>().AddScoped<SpeechService>().AddScoped<ReportService>().AddScoped<MarkdownService>().AddScoped<ScaleFleetService>().AddSingleton<SharedLearning>();
var aiModel = cfg["Ai:Model"] ?? "gemma4:12b";
builder.Services.AddHttpClient("ollama", c => { c.BaseAddress = new Uri((cfg["Ai:OllamaUrl"] ?? "http://localhost:11434").TrimEnd('/') + "/"); c.Timeout = TimeSpan.FromSeconds(cfg.GetValue("Ai:TimeoutSeconds", 90)); });
builder.Services.AddScoped<IAssistantModel>(s => new OllamaModel(s.GetRequiredService<IHttpClientFactory>().CreateClient("ollama"), aiModel, s.GetRequiredService<ILogger<OllamaModel>>()));
builder.Services.AddSingleton<IImageEmbedder>(new DinoEmbedder(modelsDir));

builder.Services.AddSingleton<ISpeechModel>(new WhisperSpeech(modelsDir));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new() { ValidIssuer = JwtIssuer.Issuer, ValidAudience = JwtIssuer.Issuer, IssuerSigningKey = jwt.Key, ClockSkew = TimeSpan.FromSeconds(30) };
});
builder.Services.AddExceptionHandler<ErrorHandler>().AddProblemDetails();
builder.Services.AddOpenApi("v1");
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(cfg.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));
var authLimit = cfg.GetValue("RateLimit:AuthPerMinute", 20);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("auth", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "?", _ => new() { PermitLimit = authLimit, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("ai", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "?", _ => new() { PermitLimit = cfg.GetValue("RateLimit:AiPerMinute", 40), Window = TimeSpan.FromMinutes(1) }));
    // Chặn một máy gọi dồn dập. Tệp của trang web không tính, vì lần đầu mở tải vài trăm tệp.
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c => c.Request.Path.StartsWithSegments("/api")
        ? RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "?", _ => new() { PermitLimit = cfg.GetValue("RateLimit:AllPerMinute", 1200), Window = TimeSpan.FromMinutes(1) }) : RateLimitPartition.GetNoLimiter(""));
    o.OnRejected = async (c, ct) => await c.HttpContext.Response.WriteAsJsonAsync(new { status = 429, code = "too_many_requests", detail = "Bạn thao tác quá nhanh. Hãy đợi một phút." }, ct);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Vừa bật máy thì MySQL có thể chưa sẵn sàng.
    if (Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService()) for (var i = 0; i < 10 && !await scope.ServiceProvider.GetRequiredService<AppDb>().Database.CanConnectAsync(); i++) await Task.Delay(2000);
    if (cfg.GetValue("Database:AutoMigrate", true)) await scope.ServiceProvider.GetRequiredService<AppDb>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<SampleData>().SeedCatalog();
    if (cfg.GetValue("migrate", false)) { Console.WriteLine("Đã tạo bảng dữ liệu."); return 0; } // bộ cài chạy trước khi mở dịch vụ
    if (demo) { Console.WriteLine("Đang chuẩn bị chợ trình diễn…"); await scope.ServiceProvider.GetRequiredService<DemoData>().Fill(DateTime.UtcNow); }
}

// Đứng sau proxy trên cùng máy thì lấy địa chỉ thật của khách. Mặc định chỉ tin proxy ở chính máy này.
app.UseForwardedHeaders(new() { ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto });
app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = c => c.Exception is AppException or BadHttpRequestException });
app.Use((c, next) =>
{
    c.Response.Headers.XContentTypeOptions = "nosniff";
    c.Response.Headers["Referrer-Policy"] = "same-origin";
    c.Response.Headers.XFrameOptions = "DENY";
    c.Response.Headers["Permissions-Policy"] = "camera=(self), microphone=(self), geolocation=()";
    // Chỉ chạy mã của chính trang này, nên nội dung người dùng gõ vào không thể thành mã. ws://localhost:5081 là chương trình đọc cân.
    if (!c.Request.Path.StartsWithSegments("/api-docs")) c.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self' blob:; connect-src 'self' ws://localhost:5081"
        + (app.Environment.IsDevelopment() ? " ws: http:" : "") + "; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    return next();
});
if (app.Services.GetService<LocalHttps>() is { } tls)
{
    app.MapGet("/chung-chi.crt", () => Results.File(tls.Root.RawData, "application/x-x509-ca-cert", "cho-thong-minh.crt")).ExcludeFromDescription();
    var only = cfg.GetValue("Https:Only", false);
    app.Use(async (c, next) =>
    {
        // Máy khác vào bằng http thì không cho đăng nhập ở đó, mà chỉ cách chuyển sang https.
        var plain = !c.Request.IsHttps && !Endpoints.IsLocal(c); var p = c.Request.Path;
        if (p == "/ket-noi" || plain && HttpMethods.IsGet(c.Request.Method) && c.Request.Headers.Accept.ToString().Contains("text/html") && !p.StartsWithSegments("/api")) { c.Response.ContentType = "text/html; charset=utf-8"; c.Response.Headers.CacheControl = "no-store"; await c.Response.WriteAsync(tls.Page(c.Request.Host.Host.Trim('[', ']'), c.Request.IsHttps ? c.Connection.LocalPort : c.Request.Host.Port ?? 80, Endpoints.IsLocal(c))); }
        else if (only && plain && p.StartsWithSegments("/api") && p != "/api/v1/https") throw new AppException(403, "https_only", $"Máy chủ này chỉ nhận HTTPS, cổng {tls.Port}.");
        else await next();
    });
}
if (app.Environment.IsDevelopment()) app.UseWebAssemblyDebugging();
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(filesDir), RequestPath = "/files" });
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.Use((c, next) =>
{
    if (Guid.TryParse(c.User.FindFirst("sub")?.Value, out var id)) c.RequestServices.GetRequiredService<CurrentUser>().Id = id;
    return next();
});

app.MapOpenApi();
app.MapScalarApiReference("/api-docs", o => { o.Title = "API Chợ thông minh"; o.DefaultFonts = false; });
app.MapGet("/health", async (AppDb db) => await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503)).ExcludeFromDescription();
app.MapApi();
app.MapStaticAssets();
app.MapFallbackToFile("index.html");
if (demo) app.Lifetime.ApplicationStarted.Register(() =>
{
    var url = app.Urls.First(u => u.StartsWith("http:")).Replace("0.0.0.0", "localhost") + "/dang-nhap"; Console.WriteLine($"Chợ trình diễn đã sẵn sàng ở {url}. Đóng cửa sổ này để tắt.");
    if (OperatingSystem.IsWindows() && Environment.UserInteractive) try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { /* Máy không có trình duyệt mặc định. */ }
});
app.Run();
return 0;

public partial class Program;
