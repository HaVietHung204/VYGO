using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Api;

/// <summary>
/// HTTPS cho mạng nội bộ, không cần tên miền. Máy chủ tự lập một chứng chỉ gốc rồi tự cấp chứng chỉ cho địa chỉ của mình;
/// máy nào cài chứng chỉ gốc thì mở được trang an toàn. Địa chỉ mạng đổi hoặc sắp hết hạn thì tự cấp lại, không phải cài lại gốc.
/// </summary>
public sealed class LocalHttps : IDisposable
{
    const string RootFile = "goc.pfx";
    readonly string _dir; readonly Lock _gate = new(); X509Certificate2? _site; string _names = ""; DateTime _checked;
    public X509Certificate2 Root { get; }
    public int Port { get; }

    public LocalHttps(string dataDir, int port)
    {
        Port = port; _dir = Path.Combine(dataDir, "https"); Directory.CreateDirectory(_dir); var file = Path.Combine(_dir, RootFile);
        if (!File.Exists(file))
        {
            using var made = MakeRoot(); var tmp = file + ".tmp";
            // Lộ tệp này là người khác giả được máy chủ, nên chỉ tài khoản chạy chương trình được đọc. Trên Windows bộ cài khóa cả thư mục.
            if (!OperatingSystem.IsWindows()) using (new FileStream(tmp, new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite })) { }
            File.WriteAllBytes(tmp, made.Export(X509ContentType.Pkcs12)); File.Move(tmp, file);
        }
        Root = X509CertificateLoader.LoadPkcs12FromFile(file, null);
    }

    static string Machine => Environment.MachineName.ToLowerInvariant();
    static bool GoodName(string s) => s.Length is > 0 and < 64 && s.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
    static List<string> Names() => GoodName(Machine) ? ["localhost", Machine, Machine + ".local"] : ["localhost"];
    static bool Private(IPAddress ip) { var b = ip.GetAddressBytes(); return b[0] is 10 or 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and <= 31; }

    /// <summary>Địa chỉ của máy trong mạng nội bộ. Card mạng ảo thường không có cổng ra nên xếp sau.</summary>
    public static List<IPAddress> Addresses()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(n => n.GetIPProperties()).OrderByDescending(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
                .SelectMany(p => p.UnicastAddresses).Select(a => a.Address).Where(a => a.AddressFamily == AddressFamily.InterNetwork && Private(a)).Distinct().ToList();
        }
        catch (NetworkInformationException) { return []; }
    }

    static X509Certificate2 MakeRoot()
    {
        using var key = RSA.Create(2048);
        var q = new CertificateRequest($"CN=Cho thong minh {Machine} {DateTime.UtcNow:yyyyMMdd}, O=Cho thong minh", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        q.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true)); q.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        q.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(q.PublicKey, false)); q.CertificateExtensions.Add(OnlyLocal());
        return q.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10));
    }

    /// <summary>Giới hạn chứng chỉ gốc trong địa chỉ mạng nội bộ và tên máy này. Dù lộ khóa, kẻ xấu cũng không giả được trang ngân hàng hay trang khác trên Internet.</summary>
    static X509Extension OnlyLocal()
    {
        var w = new System.Formats.Asn1.AsnWriter(System.Formats.Asn1.AsnEncodingRules.DER); var permitted = new System.Formats.Asn1.Asn1Tag(System.Formats.Asn1.TagClass.ContextSpecific, 0);
        using (w.PushSequence()) using (w.PushSequence(permitted))
        {
            foreach (var n in Names()) using (w.PushSequence()) w.WriteCharacterString(System.Formats.Asn1.UniversalTagNumber.IA5String, n, new(System.Formats.Asn1.TagClass.ContextSpecific, 2));
            foreach (var (ip, mask) in new (byte[], byte[])[] { ([10, 0, 0, 0], [255, 0, 0, 0]), ([172, 16, 0, 0], [255, 240, 0, 0]), ([192, 168, 0, 0], [255, 255, 0, 0]), ([127, 0, 0, 0], [255, 0, 0, 0]) })
                using (w.PushSequence()) w.WriteOctetString([.. ip, .. mask], new(System.Formats.Asn1.TagClass.ContextSpecific, 7));
        }
        return new X509Extension("2.5.29.30", w.Encode(), true);
    }

    /// <summary>Chứng chỉ cho các địa chỉ hiện có của máy. Mỗi phút xem lại một lần xem địa chỉ có đổi không.</summary>
    public X509Certificate2 Site()
    {
        lock (_gate)
        {
            if (_site is not null && DateTime.UtcNow - _checked < TimeSpan.FromMinutes(1)) return _site;
            var ips = Addresses(); var names = string.Join(",", ips.Select(i => i.ToString()).Order()); _checked = DateTime.UtcNow;
            // Bản cũ không hủy ngay: có thể đang có máy bắt tay bằng nó.
            if (_site is null || names != _names || _site.NotAfter < DateTime.Now.AddDays(30)) (_site, _names) = (MakeSite(ips), names);
            return _site;
        }
    }

    X509Certificate2 MakeSite(List<IPAddress> ips)
    {
        using var key = RSA.Create(2048); var q = new CertificateRequest("CN=Cho thong minh", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); var san = new SubjectAlternativeNameBuilder();
        // Máy đổi tên sau khi lập gốc thì tên mới nằm ngoài giới hạn của gốc, bỏ ra để địa chỉ số vẫn dùng được.
        foreach (var n in Root.Subject.Contains($" {Machine} ") ? Names() : ["localhost"]) san.AddDnsName(n);
        foreach (var ip in ips.Append(IPAddress.Loopback)) san.AddIpAddress(ip);
        q.CertificateExtensions.Add(san.Build()); q.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true)); q.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        q.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false)); q.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Root, true, false));
        var end = DateTimeOffset.UtcNow.AddDays(397); if (end > Root.NotAfter) end = Root.NotAfter; // điện thoại từ chối chứng chỉ dài hạn hơn
        using var signed = q.Create(Root, DateTimeOffset.UtcNow.AddDays(-1), end, RandomNumberGenerator.GetBytes(16)); using var pair = signed.CopyWithPrivateKey(key);
        return X509CertificateLoader.LoadPkcs12(pair.Export(X509ContentType.Pkcs12), null); // Windows cần khóa nạp theo cách này mới dùng được cho HTTPS
    }

    public string Fingerprint => Root.GetCertHashString(HashAlgorithmName.SHA256);
    public HttpsInfoDto Info => new(true, Port, Fingerprint, Addresses().Select(a => $"https://{a}:{Port}").ToList());
    public void Dispose() { Root.Dispose(); _site?.Dispose(); }

    /// <summary>Trang hướng dẫn cho máy chưa cài chứng chỉ. Không dùng JavaScript, vì lúc này trang còn đi qua đường không mã hóa.</summary>
    public string Page(string host, int httpPort, bool atServer)
    {
        var home = $"https://{WebUtility.HtmlEncode(host.Contains(':') ? $"[{host}]" : host)}:{Port}/"; static string Group(string s) => string.Join(" ", s.Chunk(4).Select(c => new string(c)));
        return $$"""
            <!DOCTYPE html><html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Nối máy này với chợ</title>
            <style>body{font:17px/1.55 system-ui,sans-serif;color:#0f1a33;background:#fff;max-width:40rem;margin:0 auto;padding:1.5rem 1rem 4rem}h1{font-size:1.6rem;margin:0 0 .5rem}h2{font-size:1.15rem;margin:2rem 0 .5rem}a.b{display:inline-block;background:#1f4fa3;color:#fff;padding:.7rem 1.1rem;border-radius:8px;text-decoration:none;font-weight:600}code{display:block;background:#eef2fb;padding:.7rem;border-radius:8px;overflow-wrap:anywhere;font-size:.95rem}summary{cursor:pointer;font-weight:600;padding:.6rem 0}ol{padding-left:1.3rem;margin:.3rem 0 1rem}li{margin:.3rem 0}</style></head><body>
            <h1>Nối máy này với chợ</h1>
            {{(atServer ? $"<p>Đây là máy chủ, không cần cài gì. Trên điện thoại hoặc máy khác cùng mạng, mở:</p><code>{string.Join("<br>", Addresses().Select(a => $"http://{a}:{httpPort}"))}</code>" : "")}}
            <p>Mỗi máy làm một lần. Sau đó camera, micro và bán khi mất mạng mới dùng được, và mật khẩu được mã hóa trên đường truyền.</p>
            <h2>1. Tải chứng chỉ</h2><p><a class="b" href="/chung-chi.crt">Tải chứng chỉ</a></p>
            <h2>2. Đối chiếu mã</h2>
            <p>Mở trang này ngay trên máy chủ (http://localhost, thêm /ket-noi) và so với mã trong chứng chỉ vừa tải. Khác nhau thì đừng cài.</p>
            <p>SHA-256</p><code>{{Group(Fingerprint)}}</code><p>SHA-1, Windows gọi là Thumbprint</p><code>{{Group(Root.GetCertHashString(HashAlgorithmName.SHA1))}}</code>
            <h2>3. Cài chứng chỉ</h2>
            <details><summary>Windows</summary><ol><li>Bấm đúp tệp vừa tải, chọn <b>Install Certificate</b>.</li><li>Chọn <b>Local Machine</b>, rồi <b>Place all certificates in the following store</b>.</li><li>Bấm <b>Browse</b>, chọn <b>Trusted Root Certification Authorities</b>, bấm <b>Next</b>, <b>Finish</b>.</li><li>Đóng hết cửa sổ trình duyệt rồi mở lại.</li></ol></details>
            <details><summary>Android</summary><ol><li>Mở <b>Cài đặt</b> của máy, tìm chữ <b>chứng chỉ CA</b>.</li><li>Chọn <b>Chứng chỉ CA</b>, bấm <b>Vẫn cài đặt</b>, rồi chọn tệp vừa tải.</li></ol></details>
            <details><summary>iPhone, iPad</summary><ol><li>Mở trang này bằng Safari để tải, chọn <b>Cho phép</b>.</li><li>Vào <b>Cài đặt</b>, <b>Cài đặt chung</b>, <b>VPN và quản lý thiết bị</b>, chọn chứng chỉ rồi bấm <b>Cài đặt</b>.</li><li>Vào <b>Cài đặt chung</b>, <b>Giới thiệu</b>, <b>Cài đặt tin cậy chứng chỉ</b>, bật chứng chỉ này.</li></ol></details>
            <h2>4. Mở chợ</h2><p><a class="b" href="{{home}}">Mở chợ</a></p><p>Trình duyệt báo không an toàn nghĩa là chứng chỉ chưa cài xong. Đừng bấm bỏ qua, hãy làm lại bước 3.</p>
            <p>Chứng chỉ này chỉ dùng được cho địa chỉ trong mạng nội bộ và tên của máy chủ, không dùng được cho trang nào khác trên Internet.</p>
            </body></html>
            """;
    }
}
