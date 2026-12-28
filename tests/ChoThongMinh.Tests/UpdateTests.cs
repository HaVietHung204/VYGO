using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using ChoThongMinh.Contracts;
using ChoThongMinh.ScaleAgent;
using ChoThongMinh.Ui.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace ChoThongMinh.Tests;

/// <summary>Chạy chương trình đọc cân thật trong một thư mục tạm, với một máy chủ giả phát bản mới.</summary>
public class KeeperTests
{
    static readonly string Built = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/ChoThongMinh.ScaleAgent/bin", new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name, "net10.0"));
    static int FreePort() { using var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); return ((IPEndPoint)l.LocalEndpoint).Port; }
    static void Copy(string from, string to) { foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) { var t = Path.Combine(to, Path.GetRelativePath(from, f)); Directory.CreateDirectory(Path.GetDirectoryName(t)!); File.Copy(f, t); } }
    static (ReleaseInfo Info, byte[] App) Open(string pack)
    {
        using var z = System.IO.Compression.ZipFile.OpenRead(pack); using var i = z.GetEntry("release.json")!.Open(); using var a = z.GetEntry("app.zip")!.Open(); var ms = new MemoryStream(); a.CopyTo(ms);
        return (JsonSerializer.Deserialize<ReleaseInfo>(i, JsonSerializerOptions.Web)!, ms.ToArray());
    }

    [Fact]
    public async Task Updates_when_good_and_goes_back_when_broken()
    {
        var dir = Directory.CreateTempSubdirectory("ctm-can-").FullName; string root = Path.Combine(dir, "may"), src = Path.Combine(dir, "goc"), broken = Path.Combine(dir, "hong"); Process? keeper = null;
        try
        {
            Copy(Built, root); Copy(Built, src); Copy(Built, broken); File.WriteAllText(Path.Combine(broken, "ChoThongMinh.ScaleAgent.dll"), "hỏng");
            string key = Path.Combine(dir, "a.pem"), pub = Release.NewKey(key), other = Path.Combine(dir, "b.pem"); Release.NewKey(other);
            var packs = new[] { Release.Pack(src, "1.1.0", Release.Platform, key, dir), Release.Pack(broken, "1.2.0", Release.Platform, key, dir), Release.Pack(src, "1.3.0", Release.Platform, other, dir), Release.Pack(src, "1.10.0", Release.Platform, key, dir) }.Select(Open).ToList();

            int server = FreePort(), listen = FreePort(); var offer = 0; ScaleHeartbeat? last = null;
            var b = WebApplication.CreateBuilder(); b.Logging.ClearProviders(); b.WebHost.UseUrls($"http://127.0.0.1:{server}"); await using var app = b.Build();
            app.MapPost("/api/v1/scale-agent/heartbeat", (ScaleHeartbeat h) => { last = h; var i = packs[offer].Info; return new ScaleHeartbeatReply(new(new Guid(offer, 0, 0, new byte[8]), i.Version, i.Sha256, i.Signature, 1)); });
            app.MapGet("/api/v1/scale-agent/releases/{id:guid}", (Guid id) => Results.Bytes(packs[id.ToByteArray()[0]].App));
            await app.StartAsync();
            File.WriteAllText(Path.Combine(root, "scale.json"), JsonSerializer.Serialize(new { Port = "KHONG-CO", Listen = $"http://127.0.0.1:{listen}", Server = $"http://127.0.0.1:{server}", Key = "k", PublicKey = pub, PollSeconds = 1, IdleSeconds = 1, TrialSeconds = 4 }));
            keeper = Process.Start(new ProcessStartInfo(Path.Combine(root, "ChoThongMinh.ScaleAgent" + (OperatingSystem.IsWindows() ? ".exe" : ""))) { UseShellExecute = false })!;

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            async Task<string?> Running() { try { return (await http.GetFromJsonAsync<AgentHealth>($"http://127.0.0.1:{listen}/health"))!.Version; } catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return null; } }
            async Task Until(string version, string note)
            {
                for (var t = Stopwatch.StartNew(); ; await Task.Delay(200)) { if (last?.Version == version && last.Note?.Contains(note) == true && await Running() == version) return; Assert.True(t.Elapsed.TotalSeconds < 40, $"Đợi {version} \"{note}\", đang là {last?.Version} \"{last?.Note}\""); }
            }
            await Until("1.1.0", "Đã lên bản 1.1.0"); Assert.Contains("KHONG-CO", last!.Error);
            offer = 1; await Until("1.1.0", "Đã quay về bản 1.1.0");
            offer = 2; await Until("1.1.0", "Không nhận bản 1.3.0: chữ ký");
            offer = 3; await Until("1.10.0", "Đã lên bản 1.10.0"); // 1.10 lớn hơn 1.9, không so như chữ
            Assert.False(Directory.Exists(Path.Combine(root, "versions", "1.2.0"))); Assert.False(File.Exists(Path.Combine(root, "version.txt")));

            // Chương trình giữ chết ngang thì chương trình đọc cân cũng phải tắt, nếu không cổng cân bị giữ mãi.
            keeper.Kill(); await keeper.WaitForExitAsync();
            for (var t = Stopwatch.StartNew(); await Running() is not null; await Task.Delay(200)) Assert.True(t.Elapsed.TotalSeconds < 10, "Chương trình đọc cân còn chạy mồ côi");
        }
        finally { if (keeper is { HasExited: false }) keeper.Kill(true); await Task.Delay(300); Directory.Delete(dir, true); }
    }

    [Fact]
    public void Signature_covers_version_platform_and_content()
    {
        var dir = Directory.CreateTempSubdirectory("ctm-ky-").FullName;
        try
        {
            var key = Path.Combine(dir, "k.pem"); var pub = Release.NewKey(key); Assert.Throws<IOException>(() => Release.NewKey(key));
            var i = Open(Release.Pack(Built, "2.0.1", Release.Platform, key, dir)).Info;
            Assert.True(Release.Verify(pub, i.Version, i.Platform, i.Sha256, i.Signature));
            Assert.False(Release.Verify(pub, "2.0.2", i.Platform, i.Sha256, i.Signature)); Assert.False(Release.Verify(pub, i.Version, "win-arm64", i.Sha256, i.Signature)); Assert.False(Release.Verify(pub, i.Version, i.Platform, new string('0', 64), i.Signature)); Assert.False(Release.Verify("", i.Version, i.Platform, i.Sha256, i.Signature));
            foreach (var v in new[] { "2", "../x", "1.2.0 ", "01.2.0" }) Assert.Throws<IOException>(() => Release.Pack(Built, v, Release.Platform, key, dir));
        }
        finally { Directory.Delete(dir, true); }
    }
}

[Collection("app")]
public class FleetTests(AppFixture app)
{
    static byte[] Pack(string version, string platform, byte[] content, string? sha = null)
    {
        var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            using (var s = z.CreateEntry("release.json").Open()) JsonSerializer.Serialize(s, new ReleaseInfo(version, platform, sha ?? Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(content)), "ky"), JsonSerializerOptions.Web);
            using var a = z.CreateEntry("app.zip").Open(); a.Write(content);
        }
        return ms.ToArray();
    }
    static Task<HttpResponseMessage> Upload(Session s, byte[] b) { var q = new HttpRequestMessage(HttpMethod.Post, "api/v1/scales/releases") { Content = new MultipartFormDataContent { { new ByteArrayContent(b), "file", "a.zip" } } }; q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Auth.AccessToken); return s.Http.SendAsync(q); }
    async Task<HttpResponseMessage> Agent(HttpMethod m, string url, string key, object? body = null) { var q = new HttpRequestMessage(m, "api/v1/scale-agent/" + url) { Content = body is null ? null : JsonContent.Create(body) }; q.Headers.Add("X-Scale-Key", key); return await app.Admin.Http.SendAsync(q); }
    async Task<ScaleOfferDto?> Beat(string key, string version, string platform) => (await (await Agent(HttpMethod.Post, "heartbeat", key, new ScaleHeartbeat { Version = version, Platform = platform })).Read<ScaleHeartbeatReply>()).Update;

    [Fact]
    public async Task Pilot_first_then_everyone()
    {
        var p = "t-" + Guid.NewGuid().ToString("N")[..8]; byte[] content = [1, 2, 3, 4];
        var a = await app.Admin.Post<ScaleKeyDto>("scales", new SaveScaleDeviceRequest { Name = "Cân thử", Pilot = true }); var b = await app.Admin.Post<ScaleKeyDto>("scales", new SaveScaleDeviceRequest { Name = "Cân thường" });
        Assert.True((await Upload(app.Admin, Pack("1.2.0", p, content))).IsSuccessStatusCode); Assert.Equal(HttpStatusCode.Conflict, (await Upload(app.Admin, Pack("1.2.0", p, content))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(app.Admin, Pack("1.3.0", p, content, new string('a', 64)))).StatusCode); Assert.Equal(HttpStatusCode.BadRequest, (await Upload(app.Admin, [1, 2, 3])).StatusCode);
        Assert.Null(await Beat(a.Key, "1.0.0", p));

        var r = (await app.Admin.Get<List<ScaleReleaseDto>>("scales/releases")).Single(x => x.Platform == p); var stage = $"scales/releases/{r.Id}/stage";
        await app.Admin.Fails(HttpStatusCode.Conflict, HttpMethod.Put, stage, new SetReleaseStageRequest { Stage = ReleaseStage.All }, "not_tried");
        await app.Admin.Ok(HttpMethod.Put, stage, new SetReleaseStageRequest { Stage = ReleaseStage.Pilot });
        Assert.Equal("1.2.0", (await Beat(a.Key, "1.0.0", p))!.Version); Assert.Null(await Beat(b.Key, "1.0.0", p)); Assert.Null(await Beat(a.Key, "1.10.0", p));
        Assert.Equal(HttpStatusCode.NotFound, (await Agent(HttpMethod.Get, $"releases/{r.Id}", b.Key)).StatusCode);

        Assert.Null(await Beat(a.Key, "1.2.0", p)); await app.Admin.Ok(HttpMethod.Put, stage, new SetReleaseStageRequest { Stage = ReleaseStage.All });
        Assert.Equal(r.Id, (await Beat(b.Key, "1.0.0", p))!.Id); Assert.Equal(content, await (await Agent(HttpMethod.Get, $"releases/{r.Id}", b.Key)).Content.ReadAsByteArrayAsync());
        await app.Admin.Ok(HttpMethod.Put, stage, new SetReleaseStageRequest { Stage = ReleaseStage.Held }); Assert.Null(await Beat(b.Key, "1.0.0", p));

        var d = (await app.Admin.Get<List<ScaleDeviceDto>>("scales")).Single(x => x.Id == a.Id); Assert.Equal(("1.2.0", p), (d.Version, d.Platform)); Assert.NotNull(d.SeenAt);
        var changed = await app.Admin.Post<ScaleKeyDto>($"scales/{a.Id}/key", new { });
        foreach (var bad in new[] { a.Key, "", "x" }) Assert.Equal(HttpStatusCode.Unauthorized, (await Agent(HttpMethod.Post, "heartbeat", bad == "" ? " " : bad, new ScaleHeartbeat())).StatusCode);
        Assert.Null(await Beat(changed.Key, "1.2.0", p));
        var (owner, _) = await app.NewStall(); await owner.Fails(HttpStatusCode.Forbidden, HttpMethod.Get, "scales", null, "forbidden"); await owner.Fails(HttpStatusCode.Forbidden, HttpMethod.Put, stage, new SetReleaseStageRequest { Stage = ReleaseStage.All }, "forbidden");
        Assert.Equal(HttpStatusCode.Forbidden, (await Upload(owner, Pack("9.0.0", p, content))).StatusCode);
    }

    class NoJs : IJSRuntime { public ValueTask<T> InvokeAsync<T>(string id, object?[]? a) => new(default(T)!); public ValueTask<T> InvokeAsync<T>(string id, CancellationToken c, object?[]? a) => new(default(T)!); }
    class Phone : IAppHost { public string? Token; public Task<string?> GetToken() => Task.FromResult(Token); public Task SetToken(string? t) { Token = t; return Task.CompletedTask; } public void ChangeServer() { } }

    /// <summary>App không có cookie: mã phiên phải nằm trong kho của điện thoại và dùng lại được khi mở app lần sau.</summary>
    [Fact]
    public async Task Phone_app_keeps_its_session_without_cookies()
    {
        var phone = new Phone(); var js = new LocalStore(new NoJs()); Ui.Services.Api New() => new(app.CreateClient(new() { HandleCookies = false }), js, phone);
        var api = New(); await api.Start(); Assert.Null(api.User);
        await api.SignIn("login", new LoginRequest { Phone = "0900000001", Password = "matkhau123" }); Assert.NotNull(phone.Token);
        var again = New(); await again.Start(); Assert.Equal("0900000001", again.User!.Phone); Assert.NotEmpty(await again.Get<List<MarketDto>>("markets"));
        Assert.Equal("http://localhost/files/a.jpg", again.Image("/files/a.jpg")); Assert.Null(again.Image(null));
        await again.SignOut(); Assert.Null(phone.Token); var third = New(); await third.Start(); Assert.Null(third.User);
    }
}
