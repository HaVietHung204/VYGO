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
var demo = cfg["Demo"] is "true" or "True" or "new"; if (cfg["Listen"] is { Length: > 0 } listen) builder.WebHost.UseUrls(listen); else if (demo) builder.WebHost.UseUrls("http://localhost:5090");

var dataDir = Path.GetFullPath(cfg["DataDir"] ?? "App_Data", builder.Environment.ContentRootPath); var modelsDir = Path.Combine(dataDir, "models");
if (demo && !dataDir.EndsWith("demo")) dataDir = Path.Combine(dataDir, "demo");
var filesDir = Path.Combine(dataDir, "files");
Directory.CreateDirectory(filesDir);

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

app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = c => c.Exception is AppException });
app.Use((c, next) =>
{
    c.Response.Headers.XContentTypeOptions = "nosniff";
    c.Response.Headers["Referrer-Policy"] = "same-origin";
    c.Response.Headers.XFrameOptions = "DENY";
    return next();
});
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
app.MapScalarApiReference("/api-docs", o => o.WithTitle("API Chợ thông minh"));
app.MapGet("/health", async (AppDb db) => await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503)).ExcludeFromDescription();
app.MapApi();
app.MapStaticAssets();
app.MapFallbackToFile("index.html");
if (demo) app.Lifetime.ApplicationStarted.Register(() =>
{
    var url = app.Urls.First().Replace("0.0.0.0", "localhost") + "/dang-nhap"; Console.WriteLine($"Chợ trình diễn đã sẵn sàng ở {url}. Đóng cửa sổ này để tắt.");
    if (OperatingSystem.IsWindows() && Environment.UserInteractive) try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { /* Máy không có trình duyệt mặc định. */ }
});
app.Run();
return 0;

public partial class Program;
