using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ChoThongMinh.Api;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using static System.Net.Http.HttpMethod;

namespace ChoThongMinh.Tests;

[Collection("app")]
public class SecurityTests(AppFixture app)
{
    static readonly string[] Open = ["GET auth/setup", "POST auth/setup", "POST auth/register", "POST auth/login", "POST auth/refresh", "POST auth/logout", "GET https", "GET version", "GET markets", "GET markets/{id:guid}/stalls", "GET markets/{id:guid}/products",
        "GET markets/{id:guid}/dishes", "GET stalls/{id:guid}", "GET stalls/{id:guid}/products", "GET catalog/categories", "GET catalog/products", "POST scale-agent/heartbeat", "GET scale-agent/releases/{id:guid}"];

    /// <summary>Đi qua mọi địa chỉ API. Thêm địa chỉ mới mà quên kiểm quyền thì bài này báo.</summary>
    [Fact]
    public async Task Every_endpoint_refuses_strangers_unless_listed_as_open()
    {
        var (o, stall) = await app.NewStall(); var product = (await app.NewProduct(o, stall)).Product.Id; var stranger = await app.NewUser(); var http = app.CreateClient(); var seen = 0; var bad = new List<string>();
        foreach (var e in app.Services.GetRequiredService<IEnumerable<Microsoft.AspNetCore.Routing.EndpointDataSource>>().SelectMany(s => s.Endpoints).OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>())
        {
            if (e.RoutePattern.RawText is not { } t || !t.StartsWith("/api/v1/") || e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()?.HttpMethods is not [var m]) continue;
            var name = $"{m} {t[8..].TrimEnd('/')}"; if (Open.Contains(name)) continue;
            seen++;
            var url = t.Replace(t.StartsWith("/api/v1/products") ? "{id:guid}" : "\0", product.ToString()).Replace("{id:guid}", (t.StartsWith("/api/v1/stalls") ? stall : t.StartsWith("/api/v1/markets") ? app.MarketId : Guid.NewGuid()).ToString()).Replace("{productId:guid}", product.ToString());
            url = System.Text.RegularExpressions.Regex.Replace(url, @"\{\w+:guid\}", Guid.NewGuid().ToString()) + "?from=2026-01-01&to=2026-01-02&amount=1000";
            HttpRequestMessage Q()
            {
                var q = new HttpRequestMessage(new(m), url); if (m == "GET") return q;
                var body = e.Metadata.GetMetadata<Microsoft.AspNetCore.Http.Metadata.IAcceptsMetadata>();
                if (body?.ContentTypes.Contains("multipart/form-data") == true || t.EndsWith("/assistant")) q.Content = new MultipartFormDataContent { { new ByteArrayContent([1]), "file", "a.jpg" }, { new StringContent("x"), "text" } };
                else if (body?.RequestType is { } type) q.Content = JsonContent.Create(Sample(type), type);
                return q;
            }
            var none = await http.SendAsync(Q()); if (none.StatusCode != HttpStatusCode.Unauthorized) bad.Add($"{name}, chưa đăng nhập: {(int)none.StatusCode} {await none.Content.ReadAsStringAsync()}");
            // Người đã đăng nhập nhưng không thuộc quầy: mọi địa chỉ riêng của quầy phải từ chối.
            if (!t.StartsWith("/api/v1/stalls") && !t.StartsWith("/api/v1/products") && !t.StartsWith("/api/v1/users") && !t.StartsWith("/api/v1/backups") && !t.StartsWith("/api/v1/scales")) continue;
            var other = Q(); other.Headers.Authorization = new AuthenticationHeaderValue("Bearer", stranger.Auth.AccessToken); var r = await http.SendAsync(other);
            if (r.StatusCode != HttpStatusCode.Forbidden) bad.Add($"{name}, người lạ: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad)); Assert.True(seen > 60, $"Chỉ thấy {seen} địa chỉ");
    }

    /// <summary>Tạo dữ liệu hợp lệ vừa đủ để qua bước kiểm tra dữ liệu, tới được bước kiểm tra quyền.</summary>
    static object Sample(Type t)
    {
        var o = Activator.CreateInstance(t.IsAbstract ? typeof(object) : t, t.GetConstructor([]) is null ? t.GetConstructors()[0].GetParameters().Select(p => p.ParameterType == typeof(string) ? "1" : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray() : [])!;
        foreach (var p in t.GetProperties().Where(p => p.CanWrite))
            if (p.PropertyType == typeof(string) && p.GetValue(o) is null or "") p.SetValue(o, p.Name.Contains("Phone") ? "0912345678" : p.Name.Contains("Password") ? "matkhau123" : "VCB1");
            else if (p.PropertyType == typeof(decimal)) p.SetValue(o, 1m);
            else if (p.PropertyType.IsEnum) p.SetValue(o, Enum.GetValues(p.PropertyType).GetValue(0));
            else if (p.PropertyType.IsGenericType && p.GetValue(o) is System.Collections.IList { Count: 0 } l) l.Add(p.PropertyType.GetGenericArguments()[0] is var a && a.IsValueType ? Activator.CreateInstance(a) : Sample(a));
        return o;
    }

    [Fact]
    public async Task Pages_only_run_their_own_code()
    {
        var r = await app.CreateClient().GetAsync("health"); var csp = r.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval';", csp); Assert.Contains("frame-ancestors 'none'", csp); Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task First_setup_trusts_only_the_person_at_the_server()
    {
        var body = new SetupRequest { FullName = "Kẻ lạ", Phone = "0911111111", Password = "matkhau123" };
        async Task<string> Try(Action<HttpRequestMessage> change) { var q = new HttpRequestMessage(Post, "api/v1/auth/setup") { Content = JsonContent.Create(body) }; change(q); return await (await app.CreateClient().SendAsync(q)).Content.ReadAsStringAsync(); }
        Assert.Contains("already_setup", await Try(_ => { }));
        Assert.Contains("local_only", await Try(q => q.Headers.Host = "trang-la.example"));
        Assert.Contains("local_only", await Try(q => q.Headers.Add("X-Forwarded-For", "203.0.113.9")));
    }

    [Fact]
    public async Task Pending_stall_cannot_be_used_to_look_up_people()
    {
        var o = await app.NewUser(); var victim = await app.NewUser("Tên bí mật");
        var s = await o.Post<StallDetailDto>($"markets/{app.MarketId}/stalls", new SaveStallRequest { Code = Guid.NewGuid().ToString("N")[..10], Name = "Quầy dò tên" });
        await o.Fails(HttpStatusCode.Conflict, Post, $"stalls/{s.Stall.Id}/members", new AddMemberRequest { Phone = victim.Auth.User.Phone }, "stall_not_active");
    }

    [Fact]
    public void Photos_lose_hidden_data_but_keep_their_direction()
    {
        // Ảnh ngang 40x20, nửa trái đỏ, kèm thông tin ẩn "phải xoay 90 độ" và một đoạn chữ thay cho vị trí GPS.
        using var b = new SKBitmap(40, 20); using (var c = new SKCanvas(b)) { c.Clear(SKColors.Blue); using var p = new SKPaint { Color = SKColors.Red }; c.DrawRect(0, 0, 20, 20, p); }
        using var d = b.Encode(SKEncodedImageFormat.Jpeg, 95); var jpg = d.ToArray();
        byte[] exif = [.. "Exif\0\0MM\0*"u8, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0, .. "GPS-10.7769"u8]; var n = exif.Length + 2;
        byte[] raw = [0xFF, 0xD8, 0xFF, 0xE1, (byte)(n >> 8), (byte)n, .. exif, .. jpg[2..]];
        Assert.True(raw.AsSpan().IndexOf("GPS-10.7769"u8) > 0);

        var clean = Photos.Clean(raw, 1200);
        Assert.True(clean.AsSpan().IndexOf("GPS-10.7769"u8) < 0); Assert.True(clean.AsSpan().IndexOf("Exif"u8) < 0);
        using var r = SKBitmap.Decode(clean); Assert.Equal((20, 40), (r.Width, r.Height));
        Assert.True(r.GetPixel(10, 5).Red > 200 && r.GetPixel(10, 5).Blue < 60); Assert.True(r.GetPixel(10, 35).Blue > 200 && r.GetPixel(10, 35).Red < 60);
        using var small = SKBitmap.Decode(Photos.Clean(raw, 10)); Assert.Equal((5, 10), (small.Width, small.Height));
    }

    [Fact]
    public void Local_certificate_works_at_home_and_nowhere_else()
    {
        var dir = Directory.CreateTempSubdirectory("ctm-https-").FullName;
        try
        {
            using var a = new LocalHttps(dir, 5443); var site = a.Site();
            Assert.True(site.HasPrivateKey); Assert.True(site.MatchesHostname("localhost")); Assert.True(site.MatchesHostname("127.0.0.1")); Assert.True(site.NotAfter < DateTime.Now.AddDays(398)); Assert.Same(site, a.Site());
            foreach (var ip in LocalHttps.Addresses()) Assert.True(site.MatchesHostname(ip.ToString()));
            Assert.True(Trusted(a.Root, site)); Assert.False(X509CertificateLoader.LoadCertificate(a.Root.RawData).HasPrivateKey);
            // Khởi động lại vẫn dùng gốc cũ, để không phải cài lại lên từng máy.
            using (var again = new LocalHttps(dir, 5443)) Assert.Equal(a.Fingerprint, again.Fingerprint);
            if (!OperatingSystem.IsWindows()) Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Path.Combine(dir, "https", "goc.pfx")));
            // Lộ khóa gốc cũng không giả được trang ngoài Internet.
            Assert.True(Trusted(a.Root, Forge(a.Root, s => s.AddIpAddress(IPAddress.Parse("192.168.1.20")))));
            Assert.False(Trusted(a.Root, Forge(a.Root, s => s.AddDnsName("nganhang.example")))); Assert.False(Trusted(a.Root, Forge(a.Root, s => s.AddIpAddress(IPAddress.Parse("203.0.113.9")))));
        }
        finally { Directory.Delete(dir, true); }
    }
    static bool Trusted(X509Certificate2 root, X509Certificate2 cert)
    {
        using var c = new X509Chain(); c.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust; c.ChainPolicy.CustomTrustStore.Add(root); c.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck; return c.Build(cert);
    }
    static X509Certificate2 Forge(X509Certificate2 root, Action<SubjectAlternativeNameBuilder> names)
    {
        var key = RSA.Create(2048); var q = new CertificateRequest("CN=x", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); var s = new SubjectAlternativeNameBuilder(); names(s);
        q.CertificateExtensions.Add(s.Build()); return q.Create(root, DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddDays(1), [1, 2, 3]);
    }
}
