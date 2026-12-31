using System.Net;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChoThongMinh.Api;

public static class Endpoints
{
    const string Cookie = "ctm_refresh", WebHeader = "X-Client"; const long MaxRelease = 200L * 1024 * 1024;

    public static bool IsLocal(HttpContext c) => c.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip) && c.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
    static bool IsWeb(HttpContext c) => c.Request.Headers[WebHeader] == "web";

    /// <summary>Web giữ mã làm mới trong cookie HttpOnly nên mã JavaScript không đọc được; app nhận trong nội dung trả về.</summary>
    static AuthResponse Send(HttpContext c, AuthResponse r)
    {
        c.Response.Headers.CacheControl = "no-store";
        if (!IsWeb(c)) return r;
        c.Response.Cookies.Append(Cookie, r.RefreshToken!, Options(c, DateTimeOffset.UtcNow.AddDays(30)));
        return r with { RefreshToken = null };
    }
    static CookieOptions Options(HttpContext c, DateTimeOffset? exp) => new() { HttpOnly = true, Secure = c.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth", Expires = exp };
    static string? Token(HttpContext c, RefreshRequest? r) => IsWeb(c) ? c.Request.Cookies[Cookie] : r?.RefreshToken;

    static async Task<byte[]> Bytes(IFormFile f, CancellationToken ct) { using var ms = new MemoryStream(); await f.CopyToAsync(ms, ct); return ms.ToArray(); }

    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1").AddEndpointFilter<ValidationFilter>();

        var auth = api.MapGroup("/auth").WithTags("Tài khoản").RequireRateLimiting("auth");
        auth.MapGet("/setup", async (AuthService s) => new SetupStatusDto(await s.NeedsSetup())).DisableRateLimiting();
        auth.MapPost("/setup", async (SetupRequest r, AuthService s, HttpContext c) =>
        {
            // Chỉ người ngồi tại máy chủ mới tạo được quản trị viên đầu tiên.
            // Tên máy phải là localhost, để trang lạ mở trên máy chủ không mượn trình duyệt gọi vào đây được.
            if (!IsLocal(c)) throw new AppException(403, "local_only", "Chỉ cài đặt lần đầu được ngay trên máy chủ.");
            return Send(c, await s.Setup(r));
        });
        auth.MapPost("/register", async (RegisterRequest r, AuthService s, HttpContext c) => Send(c, await s.Register(r)));
        auth.MapPost("/login", async (LoginRequest r, AuthService s, HttpContext c) => Send(c, await s.Login(r)));
        auth.MapPost("/refresh", async ([FromBody] RefreshRequest? r, AuthService s, HttpContext c) => Send(c, await s.Refresh(Token(c, r)))).DisableRateLimiting();
        auth.MapPost("/logout", async ([FromBody] RefreshRequest? r, AuthService s, HttpContext c) =>
        {
            await s.Logout(Token(c, r));
            c.Response.Cookies.Delete(Cookie, Options(c, null));
            return Results.NoContent();
        }).DisableRateLimiting();
        auth.MapPost("/change-password", async (ChangePasswordRequest r, AuthService s, HttpContext c) => Send(c, await s.ChangePassword(r)));

        var me = api.MapGroup("/me").WithTags("Tài khoản");
        me.MapGet("", (AuthService s) => s.Me());
        me.MapPut("", (UpdateProfileRequest r, AuthService s) => s.UpdateProfile(r));
        me.MapGet("/stalls", (StallService s) => s.Mine());

        var users = api.MapGroup("/users").WithTags("Quản trị người dùng");
        users.MapGet("", (string? q, int? page, int? size, AuthService s) => s.Users(q, page ?? 1, size ?? 50));
        users.MapPut("/{id:guid}/active", async (Guid id, SetActiveRequest r, AuthService s) => { await s.SetActive(id, r.IsActive); return Results.NoContent(); });
        users.MapPost("/{id:guid}/roles", async (Guid id, AssignRoleRequest r, AuthService s) => { await s.AssignRole(id, r, false); return Results.NoContent(); });
        users.MapPost("/{id:guid}/roles/remove", async (Guid id, AssignRoleRequest r, AuthService s) => { await s.AssignRole(id, r, true); return Results.NoContent(); });
        users.MapPost("/{id:guid}/reset-password", (Guid id, AuthService s) => s.ResetPassword(id));

        var backups = api.MapGroup("/backups").WithTags("Sao lưu");
        backups.MapGet("", async (Access a, BackupService s) => { await a.RequireAdmin(); return s.Status(); });
        backups.MapPost("", async (Access a, BackupService s, CancellationToken ct) => { await a.RequireAdmin(); await s.Run(ct); return s.Status(); });

        var scales = api.MapGroup("/scales").WithTags("Máy cân");
        scales.MapGet("", (ScaleFleetService s) => s.Devices());
        scales.MapPost("", (SaveScaleDeviceRequest r, ScaleFleetService s) => s.Add(r));
        scales.MapPut("/{id:guid}", async (Guid id, SaveScaleDeviceRequest r, ScaleFleetService s) => { await s.Update(id, r); return Results.NoContent(); });
        scales.MapPost("/{id:guid}/key", (Guid id, ScaleFleetService s) => s.ChangeKey(id));
        scales.MapDelete("/{id:guid}", async (Guid id, ScaleFleetService s) => { await s.Delete(id); return Results.NoContent(); });
        scales.MapGet("/releases", (ScaleFleetService s) => s.Releases());
        scales.MapPost("/releases", async (IFormFile file, ScaleFleetService s, CancellationToken ct) => { await using var f = file.OpenReadStream(); await s.Upload(f, ct); return Results.NoContent(); })
            .DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(MaxRelease), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaxRelease });
        scales.MapPut("/releases/{id:guid}/stage", async (Guid id, SetReleaseStageRequest r, ScaleFleetService s) => { await s.SetStage(id, r.Stage); return Results.NoContent(); });

        // Chương trình đọc cân gọi, dùng khóa riêng của từng cân thay cho đăng nhập.
        var agent = api.MapGroup("/scale-agent").WithTags("Máy cân");
        agent.MapPost("/heartbeat", (ScaleHeartbeat h, [FromHeader(Name = "X-Scale-Key")] string? key, ScaleFleetService s) => s.Heartbeat(key, h));
        agent.MapGet("/releases/{id:guid}", async (Guid id, [FromHeader(Name = "X-Scale-Key")] string? key, ScaleFleetService s) => Results.File(await s.Download(key, id), "application/zip"));
        api.MapGet("/https", (IServiceProvider s) => s.GetService<LocalHttps>()?.Info ?? new(false, 0, "", [])).WithTags("Hệ thống");
        api.MapGet("/version", (AppVersionDto v) => v).WithTags("Hệ thống");

        var markets = api.MapGroup("/markets").WithTags("Chợ");
        markets.MapGet("", (MarketService s) => s.List());
        markets.MapPost("", (SaveMarketRequest r, MarketService s) => s.Save(null, r));
        markets.MapPut("/{id:guid}", (Guid id, SaveMarketRequest r, MarketService s) => s.Save(id, r));
        markets.MapGet("/{id:guid}/stalls", (Guid id, StallStatus? status, StallService s) => s.List(id, status));
        markets.MapPost("/{id:guid}/stalls", (Guid id, SaveStallRequest r, StallService s) => s.Register(id, r));
        markets.MapGet("/{id:guid}/products", (Guid id, string? q, Guid? categoryId, bool? inStock, int? page, int? size, ProductService s) =>
            s.Search(id, q, categoryId, inStock ?? false, page ?? 1, size ?? 50));

        var stalls = api.MapGroup("/stalls/{id:guid}").WithTags("Quầy");
        stalls.MapGet("", (Guid id, StallService s) => s.Get(id));
        stalls.MapGet("/detail", (Guid id, StallService s) => s.Detail(id));
        stalls.MapPut("", (Guid id, SaveStallRequest r, StallService s) => s.Update(id, r));
        stalls.MapPut("/status", async (Guid id, SetStallStatusRequest r, StallService s) => { await s.SetStatus(id, r); return Results.NoContent(); });
        stalls.MapPut("/open", async (Guid id, SetStallOpenRequest r, StallService s) => { await s.SetOpen(id, r.IsOpen); return Results.NoContent(); });
        stalls.MapGet("/members", (Guid id, StallService s) => s.Members(id));
        stalls.MapPost("/members", async (Guid id, AddMemberRequest r, StallService s) => { await s.AddMember(id, r); return Results.NoContent(); });
        stalls.MapDelete("/members/{userId:guid}", async (Guid id, Guid userId, StallService s) => { await s.RemoveMember(id, userId); return Results.NoContent(); });
        stalls.MapGet("/products", (Guid id, ProductService s) => s.OfStall(id));
        stalls.MapGet("/products/manage", (Guid id, bool? inactive, ProductService s) => s.Manage(id, inactive ?? false));
        stalls.MapPost("/products", (Guid id, SaveProductRequest r, ProductService s) => s.Save(id, null, r));
        stalls.MapPost("/products/daily", async (Guid id, DailyUpdateRequest r, ProductService s) => { await s.DailyUpdate(id, r); return Results.NoContent(); });

        var till = stalls.MapGroup("").WithTags("Cân và hóa đơn");
        till.MapPost("/sales", (Guid id, CreateSaleRequest r, SaleService s) => s.Create(id, r));
        // Khoảng thời gian theo UTC; máy khách tự tính "hôm nay" theo giờ của mình.
        till.MapGet("/sales", (Guid id, DateTimeOffset? from, DateTimeOffset? to, int? page, int? size, SaleService s) => s.List(id, from, to, page ?? 1, size ?? 50));
        till.MapPost("/sales/{saleId:guid}/cancel", (Guid id, Guid saleId, SaleService s) => s.Cancel(id, saleId));
        till.MapGet("/markdowns", (Guid id, int? offset, MarkdownService s) => s.Suggest(id, offset ?? 420));
        till.MapPost("/markdowns", async (Guid id, ApplyMarkdownRequest r, MarkdownService s) => { await s.Apply(id, r); return Results.NoContent(); });
        till.MapPost("/markdowns/end", async (Guid id, EndMarkdownsRequest r, MarkdownService s) => { await s.End(id, r); return Results.NoContent(); });
        till.MapPut("/products/{productId:guid}/damaged", async (Guid id, Guid productId, SetActiveRequest r, MarkdownService s) => { await s.SetDamaged(id, productId, r.IsActive); return Results.NoContent(); });
        stalls.MapGet("/report", (Guid id, DateOnly from, DateOnly to, int? offset, ReportService s) => s.Get(id, from, to, offset ?? 420)).WithTags("Báo cáo");
        till.MapGet("/payment-qr", (Guid id, decimal amount, SaleService s) => s.Qr(id, amount));
        till.MapPost("/recognize", async (Guid id, IFormFile file, RecognitionService s, CancellationToken ct) => await s.Recognize(id, await Bytes(file, ct), ct))
            .DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(5 * 1024 * 1024));
        till.MapPost("/recognize/{productId:guid}/samples", async (Guid id, Guid productId, IFormFile file, RecognitionService s, CancellationToken ct) => { await s.Learn(id, productId, await Bytes(file, ct), ct); return Results.NoContent(); })
            .DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(5 * 1024 * 1024));
        till.MapDelete("/recognize/{productId:guid}/samples", async (Guid id, Guid productId, RecognitionService s) => { await s.Forget(id, productId); return Results.NoContent(); });

        markets.MapGet("/{id:guid}/dishes", (Guid id, Guid? stallId, int? people, decimal? budget, Guid[]? have, DishService s) => s.Suggest(id, stallId, people ?? 4, budget, have ?? [])).WithTags("Gợi ý món ăn");

        // Biểu mẫu: text và file đều không bắt buộc nhưng phải có ít nhất một.
        markets.MapPost("/{id:guid}/assistant", async (Guid id, Guid? stallId, [FromQuery] Guid[]? have, HttpRequest q, AssistantService s, CancellationToken ct) =>
        {
            if (!q.HasFormContentType) throw AppException.Invalid("bad_request", "Dữ liệu gửi lên không đúng.");
            var form = await q.ReadFormAsync(ct); var f = form.Files["file"];
            return await s.Ask(id, stallId, form["text"], f is null ? null : await Bytes(f, ct), have ?? [], ct);
        }).WithTags("Trợ lý AI").RequireRateLimiting("ai").DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(8 * 1024 * 1024));
        till.MapPost("/analyze", async (Guid id, IFormFile file, AssistantService s, CancellationToken ct) => await s.Analyze(id, await Bytes(file, ct), ct))
            .WithTags("Trợ lý AI").RequireRateLimiting("ai").DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(8 * 1024 * 1024));

        till.MapPost("/voice", async (Guid id, IFormFile file, SpeechService s, CancellationToken ct) => await s.Command(id, await Bytes(file, ct), ct))
            .RequireRateLimiting("ai").DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(2 * 1024 * 1024));
        api.MapPost("/speech", async (IFormFile file, SpeechService s, CancellationToken ct) => new SpeechDto(await s.Read(await Bytes(file, ct), ct)))
            .WithTags("Trợ lý AI").RequireRateLimiting("ai").DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(2 * 1024 * 1024));

        var orders = api.MapGroup("/orders").WithTags("Đơn nhiều quầy");
        orders.MapPost("", (CreateOrderRequest r, OrderService s) => s.Create(r));
        orders.MapGet("", (int? page, int? size, OrderService s) => s.Mine(page ?? 1, size ?? 20));
        orders.MapGet("/{id:guid}", (Guid id, OrderService s) => s.Get(id));
        orders.MapPost("/{id:guid}/cancel", (Guid id, Guid? partId, OrderService s) => s.Cancel(id, partId));
        orders.MapGet("/{id:guid}/parts/{partId:guid}/payment-qr", (Guid id, Guid partId, OrderService s) => s.Qr(id, partId));
        var stallOrders = stalls.MapGroup("/orders").WithTags("Đơn nhiều quầy");
        stallOrders.MapGet("", (Guid id, OrderService s) => s.OfStall(id));
        stallOrders.MapPost("/{partId:guid}/pack", async (Guid id, Guid partId, PackOrderRequest r, OrderService s) => { await s.Pack(id, partId, r); return Results.NoContent(); });
        stallOrders.MapPost("/{partId:guid}/reject", async (Guid id, Guid partId, RejectOrderRequest r, OrderService s) => { await s.Reject(id, partId, r.Reason); return Results.NoContent(); });

        var products = api.MapGroup("/products/{id:guid}").WithTags("Sản phẩm, giá, tồn kho");
        products.MapPut("", (Guid id, SaveProductRequest r, ProductService s) => s.Save(null, id, r));
        products.MapPut("/price", async (Guid id, SetPriceRequest r, ProductService s) => { await s.SetPrice(id, r.Price); return Results.NoContent(); });
        products.MapPut("/availability", async (Guid id, SetAvailabilityRequest r, ProductService s) => { await s.SetAvailability(id, r.Availability); return Results.NoContent(); });
        products.MapPut("/active", async (Guid id, SetActiveRequest r, ProductService s) => { await s.SetActive(id, r.IsActive); return Results.NoContent(); });
        products.MapGet("/prices", (Guid id, ProductService s) => s.History(id));
        products.MapGet("/stock", (Guid id, StockService s) => s.List(id));
        products.MapPost("/stock", (Guid id, StockMovementRequest r, StockService s) => s.Record(id, r));
        // Xác thực bằng Bearer nên không cần chống giả mạo biểu mẫu.
        products.MapPost("/image", async (Guid id, IFormFile file, ProductService s, CancellationToken ct) =>
        {
            await using var f = file.OpenReadStream();
            return new { url = await s.SetImage(id, f, ct) };
        }).DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(5 * 1024 * 1024));

        var catalog = api.MapGroup("/catalog").WithTags("Danh mục chuẩn");
        catalog.MapGet("/categories", (CatalogService s) => s.Categories());
        catalog.MapPost("/categories", (SaveCategoryRequest r, CatalogService s) => s.SaveCategory(null, r));
        catalog.MapPut("/categories/{id:guid}", (Guid id, SaveCategoryRequest r, CatalogService s) => s.SaveCategory(id, r));
        catalog.MapGet("/products", (string? q, Guid? categoryId, int? page, int? size, CatalogService s) => s.Products(q, categoryId, page ?? 1, size ?? 50));
        catalog.MapPost("/products", (SaveCatalogProductRequest r, CatalogService s) => s.SaveProduct(null, r));
        catalog.MapPut("/products/{id:guid}", (Guid id, SaveCatalogProductRequest r, CatalogService s) => s.SaveProduct(id, r));

        api.MapFallback(() => { throw AppException.NotFound("địa chỉ API"); });
    }
}
