using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChoThongMinh.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;

namespace ChoThongMinh.Tests;

/// <summary>Chạy cả hệ thống trên một cơ sở dữ liệu MySQL tạm, xóa khi xong.</summary>
public class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    readonly string _db = "chothongminh_test_" + Guid.NewGuid().ToString("N")[..12];
    readonly string _dir = Directory.CreateTempSubdirectory("ctm-test-").FullName;
    static string TestServer => Environment.GetEnvironmentVariable("CTM_TEST_MYSQL") ?? "Server=localhost;User=cho;Password=cho_dev_local";
    public readonly FakeAssistant Ai = new(); public readonly FakeSpeech Speech = new();
    static int _phone = 10_000_000;
    public Session Admin = null!; public Guid MarketId, CategoryId;

    class RemoteIp : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((c, n) => { c.Connection.RemoteIpAddress = IPAddress.Parse(c.Request.Headers["X-Test-Ip"].FirstOrDefault() ?? "127.0.0.1"); return n(); });
            next(app);
        };
    }

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseSetting("ConnectionStrings:Main", $"{TestServer};Database={_db}").UseSetting("DataDir", _dir).UseSetting("RateLimit:AuthPerMinute", "100000").UseSetting("Backup:Enabled", "false");
        b.UseEnvironment("Testing");
        b.ConfigureServices(s => s.AddSingleton<IStartupFilter, RemoteIp>().AddSingleton<ChoThongMinh.Core.Services.IImageEmbedder, FakeEmbedder>().AddSingleton<ChoThongMinh.Core.Services.IAssistantModel>(Ai).AddSingleton<ChoThongMinh.Core.Services.ISpeechModel>(Speech));
    }

    public async Task InitializeAsync()
    {
        Exec($"create database {_db} character set utf8mb4 collate utf8mb4_0900_ai_ci");
        // Chốt chặn: không bao giờ chạy kiểm thử trên cơ sở dữ liệu thật.
        Assert.Contains(_db, Services.GetRequiredService<IConfiguration>().GetConnectionString("Main"));
        var http = CreateClient();
        var far = new HttpRequestMessage(HttpMethod.Post, "api/v1/auth/setup") { Content = JsonContent.Create(new SetupRequest { FullName = "Kẻ lạ", Phone = "0911111111", Password = "matkhau123" }) };
        far.Headers.Add("X-Test-Ip", "203.0.113.9");
        Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(far)).StatusCode);
        Admin = new(http, await (await http.PostAsJsonAsync("api/v1/auth/setup", new SetupRequest { FullName = "Quản trị", Phone = "0900000001", Password = "matkhau123", CreateSampleData = true })).Read<AuthResponse>());
        MarketId = (await Admin.Get<List<MarketDto>>("markets"))[0].Id;
        CategoryId = (await Admin.Get<List<CategoryDto>>("catalog/categories"))[0].Id;
    }

    public static string Conn(string db) => $"{TestServer};Database={db}";
    public static void Exec(string sql) { using var c = new MySqlConnection(TestServer); c.Open(); new MySqlCommand(sql, c).ExecuteNonQuery(); }
    async Task IAsyncLifetime.DisposeAsync() { await base.DisposeAsync(); Exec("drop database " + _db); Directory.Delete(_dir, true); }

    public async Task<Session> NewUser(string name = "Người dùng") => await SignUp(name, "09" + Interlocked.Increment(ref _phone));
    public async Task<Session> SignUp(string name, string phone)
    {
        var http = CreateClient();
        return new(http, await (await http.PostAsJsonAsync("api/v1/auth/register", new RegisterRequest { FullName = name, Phone = phone, Password = "matkhau123" })).Read<AuthResponse>());
    }

    /// <summary>Chủ quầy với một quầy đã duyệt và mở bán.</summary>
    public async Task<(Session Owner, Guid Stall)> NewStall(Guid? market = null)
    {
        var o = await NewUser("Chủ quầy");
        var s = await o.Post<StallDetailDto>($"markets/{market ?? MarketId}/stalls", new SaveStallRequest { Code = Guid.NewGuid().ToString("N")[..10], Name = "Quầy thử", BankCode = "VCB", BankAccount = "123456789", BankAccountName = "CHU QUAY" });
        await Admin.Ok(HttpMethod.Put, $"stalls/{s.Stall.Id}/status", new SetStallStatusRequest { Status = StallStatus.Active });
        await o.Ok(HttpMethod.Put, $"stalls/{s.Stall.Id}/open", new SetStallOpenRequest { IsOpen = true });
        return (o, s.Stall.Id);
    }
    public Task<StallProductDto> NewProduct(Session o, Guid stall, string name = "Cà chua bi", decimal price = 25000, StockMode mode = StockMode.Quantity) =>
        o.Post<StallProductDto>($"stalls/{stall}/products", new SaveProductRequest { Name = name, CategoryId = CategoryId, Price = price, CostPrice = 15000, StockMode = mode, LowStockThreshold = 2 });
}

public class Session(HttpClient http, AuthResponse auth)
{
    public AuthResponse Auth => auth; public Guid Id => auth.User.Id; public HttpClient Http => http;
    public Task<HttpResponseMessage> Send(HttpMethod m, string url, object? body = null)
    {
        var q = new HttpRequestMessage(m, "api/v1/" + url) { Content = body is null ? null : JsonContent.Create(body) };
        q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return http.SendAsync(q);
    }
    public async Task<T> Get<T>(string url) => await (await Send(HttpMethod.Get, url)).Read<T>();
    public async Task<T> Post<T>(string url, object body) => await (await Send(HttpMethod.Post, url, body)).Read<T>();
    public async Task Ok(HttpMethod m, string url, object? body = null) { var r = await Send(m, url, body); Assert.True(r.IsSuccessStatusCode, $"{m} {url}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}"); }
    public async Task Fails(HttpStatusCode code, HttpMethod m, string url, object? body = null, string? error = null)
    {
        var r = await Send(m, url, body); var text = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == code, $"{m} {url}: {(int)r.StatusCode} {text}");
        if (error is not null) Assert.Equal(error, JsonDocument.Parse(text).RootElement.GetProperty("code").GetString());
    }
}

public static class HttpExt
{
    public static async Task<T> Read<T>(this HttpResponseMessage r)
    {
        Assert.True(r.IsSuccessStatusCode, $"{r.RequestMessage?.RequestUri}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }
}

[CollectionDefinition("app")] public class AppCollection : ICollectionFixture<AppFixture>;
