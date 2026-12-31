using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;
using MySql.Data.MySqlClient;

// Bộ cài cho Windows. Bấm đúp thì hỏi từng bước. Cài hàng loạt thì trả lời sẵn bằng tham số:
//   CaiDat.exe --viec may-chu --mysql-pass ... --mang khong
//   CaiDat.exe --viec may-can --cong COM3 --toc-do 9600 --may-chu http://192.168.1.10:5080
//   CaiDat.exe --viec go
if (!OperatingSystem.IsWindows()) { Console.Error.WriteLine("Bộ cài này chỉ chạy trên Windows."); return 1; }
return new Setup(args).Run();

class SetupException(string m) : Exception(m);

[SupportedOSPlatform("windows")]
class Setup
{
    const string Server = "ChoThongMinh", Scale = "ChoThongMinhCan", ServerExe = "ChoThongMinh.Api.exe", ScaleExe = "ChoThongMinh.ScaleAgent.exe", DbUser = "ctm_may_chu", DemoUser = "ctm_trinh_dien";
    // Mã nhóm người dùng cố định, đúng với Windows mọi ngôn ngữ: hệ thống, quản trị, dịch vụ, người dùng.
    const string System_ = "*S-1-5-18", Admins = "*S-1-5-32-544", Service = "*S-1-5-19", Users = "*S-1-5-32-545";
    readonly Dictionary<string, string> _given = []; readonly bool _quiet; readonly string _here = AppContext.BaseDirectory;
    readonly string _apps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ChoThongMinh"), _data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ChoThongMinh");

    public Setup(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8; Console.InputEncoding = Encoding.UTF8;
        for (var i = 0; i + 1 < args.Length; i += 2) _given[args[i].TrimStart('-')] = args[i + 1];
        _quiet = _given.ContainsKey("viec");
    }

    public int Run()
    {
        Console.WriteLine("Cài đặt Chợ thông minh\n"); var code = 0;
        try
        {
            if (!Environment.IsPrivilegedProcess) throw new SetupException("Hãy bấm chuột phải vào CaiDat.exe và chọn Run as administrator.");
            if (!_quiet) Console.WriteLine("  1. Máy chủ: chạy web, dữ liệu và AI\n  2. Máy cân: đọc cân thật cắm vào máy này\n  3. Cả hai trên một máy\n  4. Gỡ khỏi máy này\n");
            switch (Ask("viec", "Chọn số", "3"))
            {
                case "1" or "may-chu": InstallServer(); break;
                case "2" or "may-can": InstallScale(); break;
                case "3" or "ca-hai": InstallServer(); InstallScale(); break;
                case "4" or "go": Remove(); break;
                default: throw new SetupException("Không có lựa chọn này.");
            }
        }
        catch (Exception e) when (e is SetupException or IOException or UnauthorizedAccessException or MySqlException) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine("\nChưa cài được: " + e.Message); Console.ResetColor(); code = 1; }
        if (!_quiet) { Console.WriteLine("\nBấm Enter để đóng."); Console.ReadLine(); }
        return code;
    }

    string Ask(string key, string question, string def = "", bool secret = false)
    {
        if (_given.TryGetValue(key, out var v)) return v;
        if (_quiet) return def;
        Console.Write(question + (def != "" ? $" [{def}]" : "") + ": ");
        if (!secret) return Console.ReadLine()?.Trim() is { Length: > 0 } s ? s : def;
        var b = new StringBuilder(); ConsoleKeyInfo k;
        while ((k = Console.ReadKey(true)).Key != ConsoleKey.Enter) if (k.Key == ConsoleKey.Backspace) { if (b.Length > 0) b.Length--; } else if (k.KeyChar >= ' ') b.Append(k.KeyChar);
        Console.WriteLine(); return b.ToString();
    }
    static void Step(string s) => Console.WriteLine("- " + s);

    // ---- Máy chủ ----
    void InstallServer()
    {
        var app = Path.Combine(_apps, "MayChu"); var data = Path.Combine(_data, "MayChu"); var demo = Path.Combine(_data, "TrinhDien"); var config = Path.Combine(data, "appsettings.Local.json");
        var from = Payload("may-chu", ServerExe);
        Protect(data, $"{Service}:(OI)(CI)M"); Protect(demo, $"{Users}:(OI)(CI)M");
        if (!File.Exists(config)) Database(config, Path.Combine(demo, "appsettings.Local.json")); else { Step("Giữ nguyên dữ liệu và cài đặt của lần cài trước"); AddHttps(config); }
        var was = StopService(Server);
        try { Replace(from, app); } catch when (was) { Tool("sc.exe", ["start", Server]); throw; }

        Step("Tạo bảng dữ liệu");
        if (Exec(Path.Combine(app, ServerExe), ["--DataDir", data, "--migrate", "true"], out var log) != 0) throw new SetupException("Không tạo được bảng dữ liệu.\n" + Tail(log));
        Step("Đặt chương trình tự chạy khi bật máy");
        CreateService(Server, "Chợ thông minh", $"\"{Path.Combine(app, ServerExe)}\" --DataDir \"{data}\"", MySqlService());
        using var json = JsonDocument.Parse(File.ReadAllText(config)); var listen = json.RootElement.GetProperty("Listen").GetString()!; var port = listen[(listen.LastIndexOf(':') + 1)..]; var tls = json.RootElement.TryGetProperty("Https", out var h) ? h.GetProperty("Port").GetInt32() : 0;
        Tool("netsh.exe", ["advfirewall", "firewall", "delete", "rule", "name=" + Server], false);
        if (listen.Contains("0.0.0.0")) { Step("Mở tường lửa cho mạng riêng"); Tool("netsh.exe", ["advfirewall", "firewall", "add", "rule", "name=" + Server, "dir=in", "action=allow", "protocol=TCP", "localport=" + port + (tls > 0 ? "," + tls : ""), "profile=private"], false); }
        Tool("sc.exe", ["start", Server]);
        var url = $"http://localhost:{port}"; Step("Chờ máy chủ chạy"); WaitFor(url + "/health", "Máy chủ chưa trả lời. Xem lỗi trong Event Viewer, mục Windows Logs, Application.");

        Link("Chợ thông minh", url);
        Command("Chợ thông minh - Trình diễn", $"\"{Path.Combine(app, ServerExe)}\" --DataDir \"{demo}\" --demo true");
        Command("Chợ thông minh - Trình diễn (làm lại từ đầu)", $"\"{Path.Combine(app, ServerExe)}\" --DataDir \"{demo}\" --demo new", false);
        Console.WriteLine($"\nXong. Mở {url} để dùng, lần đầu trang sẽ yêu cầu tạo tài khoản quản trị.\nDữ liệu, ảnh và bản sao lưu nằm ở {data}.");
        if (tls > 0 && !HttpsOn(url)) Console.WriteLine("Chú ý: HTTPS chưa bật được, nên camera và micro ở máy khác chưa dùng được. Máy này vẫn dùng bình thường. Hãy chụp màn hình này gửi người lập trình.");
        else if (tls > 0) Console.WriteLine($"Điện thoại và máy khác cần cài chứng chỉ một lần. Mở {url}/ket-noi để xem địa chỉ và cách làm.");
        if (!_quiet) try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { }
    }

    /// <summary>Tạo cơ sở dữ liệu và hai tài khoản MySQL riêng. Mật khẩu root chỉ dùng ở bước này, không lưu lại.</summary>
    void Database(string config, string demoConfig)
    {
        Console.WriteLine("\nCần MySQL 8.4 hoặc 8.0 đang chạy trên máy này. Chưa có thì cài ở https://dev.mysql.com/downloads/installer rồi chạy lại.");
        for (var tries = 1; ; tries++)
        {
            var port = uint.TryParse(Ask("mysql-port", "Cổng MySQL", "3306"), out var n) ? n : 3306;
            var admin = new MySqlConnectionStringBuilder { Server = "127.0.0.1", Port = port, UserID = Ask("mysql-user", "Tài khoản quản trị MySQL", "root"), Password = Ask("mysql-pass", "Mật khẩu của tài khoản đó", "", true) };
            try
            {
                using var c = new MySqlConnection(admin.ConnectionString); c.Open();
                var name = Ask("csdl", "Tên cơ sở dữ liệu", "chothongminh"); if (name.Length is 0 or > 50 || !name.All(x => char.IsAsciiLetterOrDigit(x) || x == '_')) throw new SetupException("Tên cơ sở dữ liệu chỉ gồm chữ không dấu, số và dấu gạch dưới.");
                using (var q = new MySqlCommand("select count(*) from information_schema.tables where table_schema=@n", c)) { q.Parameters.AddWithValue("@n", name); if (Convert.ToInt64(q.ExecuteScalar()) > 0 && !Yes("dung-du-lieu-cu", $"{name} đã có dữ liệu. Dùng tiếp dữ liệu đó?")) throw new SetupException("Hãy chạy lại và chọn tên cơ sở dữ liệu khác."); }
                var lan = Yes("mang", "Cho điện thoại và máy cân khác trong mạng dùng máy chủ này?"); string main = Password(), demo = Password(); var web = Ask("cong-web", "Cổng web", "5080");
                Step("Tạo cơ sở dữ liệu"); Sql($"create database if not exists `{name}` character set utf8mb4 collate utf8mb4_0900_ai_ci");
                Account(DbUser, main, name); Account(DemoUser, demo, name + "_demo");
                string Conn(string user, string pass, string db) => new MySqlConnectionStringBuilder { Server = "127.0.0.1", Port = port, Database = db, UserID = user, Password = pass }.ConnectionString;
                Write(config, new { ConnectionStrings = new { Main = Conn(DbUser, main, name) }, Listen = $"http://{(lan ? "0.0.0.0" : "localhost")}:{web}", Https = new { Port = lan ? int.TryParse(Ask("cong-https", "Cổng HTTPS", "5443"), out var tls) ? tls : 5443 : 0 } });
                Write(demoConfig, new { ConnectionStrings = new { Main = Conn(DemoUser, demo, name + "_demo") } });
                return;

                void Sql(string s) { using var q = new MySqlCommand(s, c); q.ExecuteNonQuery(); }
                void Account(string user, string pass, string db)
                {
                    foreach (var host in new[] { "localhost", "127.0.0.1" })
                    {
                        Sql($"create user if not exists '{user}'@'{host}' identified by '{pass}'"); Sql($"alter user '{user}'@'{host}' identified by '{pass}'");
                        Sql($"grant all on `{db.Replace("_", "\\_")}`.* to '{user}'@'{host}'"); // dấu gạch dưới trong lệnh này là ký tự thay thế, phải chặn
                    }
                }
            }
            catch (MySqlException e) when (!_quiet && tries < 3) { Console.WriteLine($"Không vào được MySQL: {e.Message} Thử lại."); }
        }
    }
    /// <summary>Bản cài trước chưa có HTTPS thì bật thêm, nếu máy chủ đó đã mở cho máy khác dùng.</summary>
    static void AddHttps(string config)
    {
        var j = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(config))!.AsObject(); if (j.ContainsKey("Https") || j["Listen"]?.ToString().Contains("0.0.0.0") != true) return;
        Step("Bật HTTPS cho máy khác trong mạng"); j["Https"] = new System.Text.Json.Nodes.JsonObject { ["Port"] = 5443 }; Write(config, j);
    }
    static string Password() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "aA1!"; // đủ loại ký tự cho máy bật kiểm tra mật khẩu
    static void Write(string file, object o) => File.WriteAllText(file, JsonSerializer.Serialize(o, new JsonSerializerOptions { WriteIndented = true }));
    bool Yes(string key, string question) => Ask(key, question + " (co/khong)", "khong").ToLowerInvariant() is "co" or "có" or "c" or "y" or "yes";

    static string? MySqlService()
    {
        using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services");
        return k?.GetSubKeyNames().Where(n => n.StartsWith("MySQL", StringComparison.OrdinalIgnoreCase) && !n.Contains("Router", StringComparison.OrdinalIgnoreCase)).OrderDescending().FirstOrDefault();
    }

    // ---- Máy cân ----
    void InstallScale()
    {
        var app = Path.Combine(_apps, "MayCan"); var data = Path.Combine(_data, "MayCan"); var config = Path.Combine(data, "scale.json"); var from = Payload("may-can", ScaleExe);
        Protect(data, $"{Service}:(OI)(CI)R");
        if (File.Exists(config))
        {
            Step("Giữ nguyên scale.json của lần cài trước"); var text = File.ReadAllText(config);
            try { if (ScaleConfig.Origin(text) is { } was && Secure(was) is var now && now != was) File.WriteAllText(config, ScaleConfig.Move(text, was, now)); }
            catch (SetupException e) { Step("Chưa chuyển sang HTTPS được, giữ địa chỉ cũ. " + e.Message); }
        }
        else
        {
            var ports = Ports(); Console.WriteLine($"\nCác cổng COM trên máy: {(ports.Length > 0 ? string.Join(", ", ports) : "chưa thấy, hãy cắm cân vào")}");
            var port = Ask("cong", "Cân ở cổng nào", ports.FirstOrDefault() ?? "COM3"); var baud = Ask("toc-do", "Tốc độ theo tài liệu của cân", "9600"); var server = Ask("may-chu", "Địa chỉ máy chủ", "http://localhost:5080").TrimEnd('/'); if (!server.Contains("://")) server = "http://" + server; server = Secure(server);
            var key = Ask("khoa-can", "Khóa của cân, lấy ở trang Quản trị, thẻ Cân (để trống thì không tự cập nhật)"); var pub = key == "" ? "" : Ask("khoa-cong-khai", "Khóa công khai để kiểm bản cập nhật");
            if (!int.TryParse(baud, out _)) throw new SetupException("Tốc độ phải là một số, ví dụ 9600.");
            File.WriteAllText(config, ScaleConfig.Fill(File.ReadAllText(Path.Combine(from, "scale.json")), port, baud, server, key, pub));
        }
        StopService(Scale); Replace(from, app);
        var versions = Path.Combine(app, "versions"); Directory.CreateDirectory(versions); Tool("icacls.exe", [versions, "/grant", $"{Service}:(OI)(CI)M"], false);
        Step("Đặt chương trình đọc cân tự chạy khi bật máy");
        CreateService(Scale, "Chợ thông minh - Đọc cân", $"\"{Path.Combine(app, ScaleExe)}\" --config \"{config}\"", null);
        Tool("sc.exe", ["start", Scale]); WaitFor("http://localhost:5081/health", "Chương trình đọc cân chưa trả lời. Xem lỗi trong Event Viewer, mục Windows Logs, Application.");
        Link("Kiểm tra cân", "http://localhost:5081");
        Console.WriteLine($"\nXong. Mở http://localhost:5081 để xem cân gửi gì. Số sai thì sửa {config} rồi khởi động lại máy.");
    }
    /// <summary>Máy chủ ở máy khác và có HTTPS thì cài chứng chỉ của nó vào máy này rồi dùng địa chỉ HTTPS. Người cài phải đối chiếu mã trước.</summary>
    string Secure(string server)
    {
        if (!Uri.TryCreate(server, UriKind.Absolute, out var u)) throw new SetupException("Địa chỉ máy chủ không đúng, ví dụ http://192.168.1.10:5080.");
        if (u.IsLoopback || u.Scheme == "https") return server;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            using var info = JsonDocument.Parse(http.GetStringAsync(server + "/api/v1/https").GetAwaiter().GetResult()); if (!info.RootElement.GetProperty("on").GetBoolean()) return server;
            using var root = X509CertificateLoader.LoadCertificate(http.GetByteArrayAsync(server + "/chung-chi.crt").GetAwaiter().GetResult());
            var print = root.GetCertHashString(HashAlgorithmName.SHA256); var to = $"https://{u.Host}:{info.RootElement.GetProperty("port").GetInt32()}";
            // Kiểm bằng đúng chứng chỉ vừa tải trước khi cài: sai địa chỉ hay sai máy thì dừng, không để lại gì trên máy này.
            using (var check = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, cert, _, _) => cert is not null && cert.MatchesHostname(u.Host) && Issued(cert, root) }) { Timeout = TimeSpan.FromSeconds(10) }) check.GetStringAsync(to + "/health").GetAwaiter().GetResult();
            using var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine); store.Open(OpenFlags.ReadWrite);
            if (store.Certificates.Find(X509FindType.FindByThumbprint, root.Thumbprint, false).Count == 0)
            {
                Console.WriteLine($"\nMã SHA-256 của chứng chỉ máy chủ:\n{string.Join(" ", print.Chunk(4).Select(c => new string(c)))}\nTrên máy chủ mở http://localhost:{u.Port}/ket-noi và so với mã ở đó.");
                var same = _quiet ? Ask("van-tay", "").Replace(" ", "").Equals(print, StringComparison.OrdinalIgnoreCase) : Yes("van-tay-khop", "Hai mã giống hệt nhau?");
                if (!same) throw new SetupException("Chưa xác nhận được chứng chỉ của máy chủ. Cài tự động thì thêm --van-tay với mã ở trang đó.");
                Step("Cài chứng chỉ của máy chủ"); store.Add(root);
            }
            return to;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or CryptographicException) { throw new SetupException($"Không nối được máy chủ {server}. Kiểm tra máy chủ đã bật và hai máy cùng mạng. {e.GetBaseException().Message}"); }
    }
    static bool Issued(X509Certificate2 cert, X509Certificate2 root)
    {
        using var c = new X509Chain(); c.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust; c.ChainPolicy.CustomTrustStore.Add(root); c.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck; return c.Build(cert);
    }
    static string[] Ports() { using var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"); return k is null ? [] : k.GetValueNames().Select(n => k.GetValue(n)?.ToString() ?? "").Where(p => p != "").Order().ToArray(); }

    // ---- Gỡ ----
    void Remove()
    {
        foreach (var s in new[] { Server, Scale }) if (Exists(s)) { Step("Gỡ dịch vụ " + s); StopService(s); Tool("sc.exe", ["delete", s]); }
        Tool("netsh.exe", ["advfirewall", "firewall", "delete", "rule", "name=" + Server], false);
        foreach (var d in Places()) foreach (var f in new[] { "Chợ thông minh.url", "Chợ thông minh - Trình diễn.cmd", "Chợ thông minh - Trình diễn (làm lại từ đầu).cmd", "Kiểm tra cân.url" }) File.Delete(Path.Combine(d, f));
        foreach (var d in new[] { "MayChu", "MayCan" }.Select(d => Path.Combine(_apps, d)).Where(Directory.Exists)) Directory.Delete(d, true);
        using (var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine)) { store.Open(OpenFlags.ReadWrite); foreach (var c in store.Certificates.Where(c => c.Subject.StartsWith("CN=Cho thong minh ") && c.Subject == c.Issuer)) { Step("Bỏ chứng chỉ của máy chủ"); store.Remove(c); } }
        if (Directory.Exists(_apps) && !Directory.EnumerateFileSystemEntries(_apps).Any()) Directory.Delete(_apps);
        Console.WriteLine($"\nĐã gỡ chương trình. Dữ liệu vẫn còn: cơ sở dữ liệu trong MySQL và thư mục {_data}. Cài lại sẽ dùng tiếp.");
    }

    // ---- Việc chung ----
    string Payload(string name, string exe) { var d = Path.Combine(_here, name); return File.Exists(Path.Combine(d, exe)) ? d : throw new SetupException($"Thiếu thư mục {name}. Hãy giải nén cả tệp zip rồi chạy CaiDat.exe trong đó."); }

    /// <summary>Chép sang thư mục mới rồi mới đổi tên, để đứt giữa chừng thì bản cũ còn nguyên.</summary>
    static void Replace(string from, string to)
    {
        Step("Chép chương trình vào " + to); string next = to + ".moi", old = to + ".cu";
        foreach (var d in new[] { next, old }) if (Directory.Exists(d)) Directory.Delete(d, true);
        Directory.CreateDirectory(next);
        foreach (var d in Directory.GetDirectories(from, "*", SearchOption.AllDirectories)) Directory.CreateDirectory(Path.Combine(next, Path.GetRelativePath(from, d)));
        foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) File.Copy(f, Path.Combine(next, Path.GetRelativePath(from, f)));
        try { if (Directory.Exists(to)) Directory.Move(to, old); }
        catch (IOException) { throw new SetupException("Chương trình cũ đang mở. Hãy đóng cửa sổ trình diễn rồi chạy lại."); }
        Directory.Move(next, to);
        try { if (Directory.Exists(old)) Directory.Delete(old, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Lần cài sau dọn tiếp. */ }
    }

    /// <summary>Thư mục dữ liệu có mật khẩu MySQL và khóa ký phiên, người dùng thường của máy không được đọc.</summary>
    static void Protect(string dir, string grant) { Directory.CreateDirectory(dir); Tool("icacls.exe", [dir, "/inheritance:r", "/grant:r", $"{System_}:(OI)(CI)F", $"{Admins}:(OI)(CI)F", grant]); }

    static bool Exists(string service) { using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + service); return k is not null; }
    static bool StopService(string name)
    {
        if (!Exists(name)) return false;
        Step("Dừng " + name); Tool("sc.exe", ["stop", name], false);
        for (var i = 0; i < 40; i++) { Exec("sc.exe", ["query", name], out var s); if (s.Contains("STOPPED") || !s.Contains("STATE")) return true; Thread.Sleep(1000); }
        throw new SetupException($"Dịch vụ {name} không dừng. Hãy khởi động lại máy rồi chạy lại.");
    }
    static void CreateService(string name, string title, string command, string? needs)
    {
        // Chạy bằng tài khoản dịch vụ ít quyền, không dùng quyền hệ thống.
        if (Exists(name)) return; // cài đè: đường dẫn và cách chạy không đổi
        Tool("sc.exe", ["create", name, "binPath=", command, "start=", "auto", "obj=", @"NT AUTHORITY\LocalService", "DisplayName=", title, .. needs is null ? Array.Empty<string>() : ["depend=", needs]]);
        Tool("sc.exe", ["failure", name, "reset=", "86400", "actions=", "restart/10000/restart/10000/restart/60000"], false);
    }
    static bool HttpsOn(string url) { using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) }; try { using var j = JsonDocument.Parse(http.GetStringAsync(url + "/api/v1/https").GetAwaiter().GetResult()); return j.RootElement.GetProperty("on").GetBoolean(); } catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { return false; } }
    static void WaitFor(string url, string fail)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        for (var i = 0; i < 60; i++) { try { if (http.GetAsync(url).GetAwaiter().GetResult().IsSuccessStatusCode) return; } catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { } Thread.Sleep(1000); }
        throw new SetupException(fail);
    }

    static string[] Places() => [Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)];
    static void Link(string name, string url) { foreach (var d in Places().Where(Directory.Exists)) File.WriteAllText(Path.Combine(d, name + ".url"), $"[InternetShortcut]\r\nURL={url}\r\n"); }
    static void Command(string name, string line, bool desktop = true) { foreach (var d in Places().Skip(desktop ? 0 : 1).Where(Directory.Exists)) File.WriteAllText(Path.Combine(d, name + ".cmd"), $"@echo off\r\nchcp 65001 >nul\r\n{line}\r\nif errorlevel 1 pause\r\n"); }

    static void Tool(string exe, string[] args, bool must = true) { if (Exec(exe, args, out var log) != 0 && must) throw new SetupException($"Lệnh {exe} {args[0]} báo lỗi:\n{Tail(log)}"); }
    static string Tail(string s) => s.Trim() is { Length: > 1500 } t ? "…" + t[^1500..] : s.Trim();
    static int Exec(string exe, string[] args, out string log)
    {
        var info = new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true }; foreach (var a in args) info.ArgumentList.Add(a);
        using var p = Process.Start(info)!; var err = p.StandardError.ReadToEndAsync(); log = p.StandardOutput.ReadToEnd() + err.Result; p.WaitForExit(); return p.ExitCode;
    }
}
