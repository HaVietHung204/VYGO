using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.ScaleAgent;

/// <summary>Trạng thái của chương trình đọc cân đang chạy. IdleSeconds: số cân đã đứng yên bao lâu.</summary>
public record AgentHealth(string Version, string? Error, double IdleSeconds);

/// <summary>
/// Chương trình giữ: luôn đứng ngoài, mở chương trình đọc cân và thay bản mới. Bản mới không chạy hoặc không đọc được cân thì mở lại bản cũ.
/// Bản cài đầu tiên nằm ở thư mục gốc và không bao giờ bị ghi đè, nên luôn còn một bản để quay về.
/// </summary>
public sealed class Keeper(ScaleSettings cfg, string root, string configFile)
{
    class Memory { public string Current { get; set; } = ""; public string Previous { get; set; } = ""; public List<string> Bad { get; set; } = []; public string? Note { get; set; } }

    readonly string _versions = Path.Combine(root, "versions"), _stateFile = Path.Combine(root, "versions", "state.json"), _factory = Release.VersionOf(root);
    readonly HttpClient _local = new() { Timeout = TimeSpan.FromSeconds(3) }, _server = new() { Timeout = TimeSpan.FromMinutes(10) };
    Memory _m = new(); Process? _child; string? _ready; readonly List<DateTime> _crashes = [];

    string Dir(string version) => version == _factory ? root : Path.Combine(_versions, version);
    static void Log(string s) => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {s}");

    public async Task Run(CancellationToken ct)
    {
        Directory.CreateDirectory(_versions); Load();
        if (cfg.Server != "") { _server.BaseAddress = new Uri(cfg.Server.TrimEnd('/') + "/"); _server.DefaultRequestHeaders.Add("X-Scale-Key", cfg.Key); }
        var asked = DateTime.MinValue;
        try
        {
            Start(_m.Current);
            while (true)
            {
                await Task.Delay(1000, ct);
                if (_child!.HasExited) { await Crashed(ct); continue; }
                if (cfg.Server != "" && DateTime.UtcNow - asked >= TimeSpan.FromSeconds(cfg.PollSeconds)) { asked = DateTime.UtcNow; await Ask(ct); }
                if (_ready is { } v && await Health(ct) is { } h && h.IdleSeconds >= cfg.IdleSeconds) { _ready = null; await Switch(v, h.Error is null, ct); asked = DateTime.MinValue; }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        finally { await Stop(); }
    }

    // ---- Chương trình đọc cân ----
    void Start(string version)
    {
        var info = new ProcessStartInfo(Path.Combine(Dir(version), Release.Exe + (OperatingSystem.IsWindows() ? ".exe" : ""))) { UseShellExecute = false, RedirectStandardInput = true };
        info.ArgumentList.Add("--child"); info.ArgumentList.Add(configFile);
        _child = Process.Start(info)!; Log($"Chạy bản {version}");
    }

    /// <summary>Đóng đầu vào là lời nhắn tắt. Chương trình giữ có bị tắt ngang thì đầu vào cũng tự đóng, nên không để lại chương trình mồ côi giữ cổng cân.</summary>
    async Task Stop()
    {
        if (_child is null) return;
        try
        {
            if (!_child.HasExited) { _child.StandardInput.Close(); using var limit = new CancellationTokenSource(5000); try { await _child.WaitForExitAsync(limit.Token); } catch (OperationCanceledException) { _child.Kill(true); await _child.WaitForExitAsync(); } }
        }
        catch (Exception e) when (e is InvalidOperationException or IOException) { }
        _child.Dispose(); _child = null;
    }

    async Task<AgentHealth?> Health(CancellationToken ct)
    {
        try { return await _local.GetFromJsonAsync<AgentHealth>(cfg.Listen.TrimEnd('/') + "/health", ct); }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is TaskCanceledException && !ct.IsCancellationRequested) { return null; }
    }

    async Task Crashed(CancellationToken ct)
    {
        Log("Chương trình đọc cân bị tắt, đang mở lại."); await Stop();
        _crashes.RemoveAll(t => DateTime.UtcNow - t > TimeSpan.FromMinutes(5)); _crashes.Add(DateTime.UtcNow);
        if (_crashes.Count >= 3 && _m.Current != _factory) { _crashes.Clear(); Back($"bản {_m.Current} bị tắt 3 lần trong 5 phút"); }
        await Task.Delay(1000, ct); TryStart();
    }

    /// <summary>Tệp của bản đang dùng có thể bị xóa hoặc bị chặn: khi đó lùi về bản trước, cuối cùng là bản cài đầu tiên.</summary>
    void TryStart()
    {
        while (true)
        {
            try { Start(_m.Current); return; }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException && _m.Current != _factory) { Back("không mở được: " + e.Message); }
        }
    }

    void Back(string why)
    {
        var bad = _m.Current; _m.Bad.Add(bad); _m.Current = _m.Previous != "" && _m.Previous != bad && Directory.Exists(Dir(_m.Previous)) ? _m.Previous : _factory; _m.Previous = _factory;
        _m.Note = $"Đã quay về bản {_m.Current}: {why}."; Save(); Log(_m.Note);
    }

    // ---- Cập nhật ----
    async Task Switch(string version, bool wasReading, CancellationToken ct)
    {
        Log($"Đổi sang bản {version}"); var old = _m.Current; string? why;
        await Stop();
        try { Start(version); why = await Watch(version, wasReading, ct); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { why = "không mở được: " + e.Message; }
        if (why is null)
        {
            (_m.Previous, _m.Current, _m.Note) = (old, version, $"Đã lên bản {version}."); Save(); Log(_m.Note);
            foreach (var d in Directory.GetDirectories(_versions)) if (Path.GetFileName(d) is var n && n != _m.Current && n != _m.Previous) try { Directory.Delete(d, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return;
        }
        await Stop(); _m.Bad.Add(version); _m.Note = $"Bản {version} {why}. Đã quay về bản {old}."; Save(); Log(_m.Note); TryStart();
    }

    /// <summary>Null là ổn. Trước đó đọc được cân thì bản mới cũng phải đọc được.</summary>
    async Task<string?> Watch(string version, bool wasReading, CancellationToken ct)
    {
        var start = Stopwatch.StartNew(); var answered = false; var read = false; string? error = null;
        while (start.Elapsed.TotalSeconds < cfg.TrialSeconds)
        {
            await Task.Delay(500, ct);
            if (_child!.HasExited) return "tự tắt khi vừa mở";
            var h = await Health(ct);
            if (h is not null) { answered = h.Version == version; error = h.Error; read |= h.Error is null; }
            else if (answered) return "bị treo";
        }
        return !answered ? "không trả lời" : wasReading && !read ? $"không đọc được cân ({error})" : null;
    }

    async Task Ask(CancellationToken ct)
    {
        try
        {
            var h = await Health(ct);
            var r = await _server.PostAsJsonAsync("api/v1/scale-agent/heartbeat", new ScaleHeartbeat { Version = _m.Current, Platform = Release.Platform, Error = Cut(h is null ? "Chương trình đọc cân không trả lời." : h.Error), Note = Cut(_m.Note) }, ct);
            if (!r.IsSuccessStatusCode) { Log(r.StatusCode == System.Net.HttpStatusCode.Unauthorized ? "Máy chủ không nhận khóa của cân này. Kiểm tra Key trong scale.json." : $"Máy chủ báo lỗi {(int)r.StatusCode}."); return; }
            if ((await r.Content.ReadFromJsonAsync<ScaleHeartbeatReply>(ct))?.Update is { } u && u.Version != _ready && Release.Newer(u.Version, _m.Current) && !_m.Bad.Contains(u.Version)) await Fetch(u, ct);
        }
        // Mất mạng thì vẫn cân bình thường, lát nữa hỏi lại.
        catch (Exception e) when (e is HttpRequestException or JsonException or IOException or UnauthorizedAccessException || e is TaskCanceledException && !ct.IsCancellationRequested) { Log("Chưa hỏi được máy chủ: " + e.Message); }
    }
    static string? Cut(string? s) => s is { Length: > 300 } ? s[..300] : s;

    async Task Fetch(ScaleOfferDto u, CancellationToken ct)
    {
        // Kiểm chữ ký trước khi tải. Số bản dùng làm tên thư mục nên phải đúng dạng.
        if (!Version.TryParse(u.Version, out var v) || v.ToString() != u.Version || !Release.Verify(cfg.PublicKey, u.Version, Release.Platform, u.Sha256, u.Signature)) { Reject(u, "chữ ký không đúng"); return; }
        Log($"Đang tải bản {u.Version}"); var file = Path.Combine(_versions, "tai-ve.zip"); var tmp = Path.Combine(_versions, "tai-ve");
        await using (var f = File.Create(file)) await using (var s = await _server.GetStreamAsync($"api/v1/scale-agent/releases/{u.Id}", ct)) await s.CopyToAsync(f, ct);
        string sha; await using (var f = File.OpenRead(file)) sha = Convert.ToHexStringLower(await SHA256.HashDataAsync(f, ct));
        // Tải dở thì lần sau tải lại; không đánh dấu hỏng.
        if (sha != u.Sha256) { Log("Tệp tải về không đủ, sẽ tải lại."); File.Delete(file); return; }
        if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        try { ZipFile.ExtractToDirectory(file, tmp); } catch (InvalidDataException) { Reject(u, "gói bị hỏng"); return; }
        File.Delete(file);
        if (Release.VersionOf(tmp) != u.Version) { Directory.Delete(tmp, true); Reject(u, "số bản bên trong gói không khớp"); return; }
        if (!OperatingSystem.IsWindows() && File.Exists(Path.Combine(tmp, Release.Exe))) File.SetUnixFileMode(Path.Combine(tmp, Release.Exe), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        if (Directory.Exists(Dir(u.Version))) Directory.Delete(Dir(u.Version), true);
        Directory.Move(tmp, Dir(u.Version)); _ready = u.Version; Log($"Đã tải xong bản {u.Version}, đợi lúc cân rảnh để đổi.");
    }
    void Reject(ScaleOfferDto u, string why) { _m.Bad.Add(u.Version); _m.Note = $"Không nhận bản {u.Version}: {why}."; Save(); Log(_m.Note); }

    void Load()
    {
        try { if (File.Exists(_stateFile)) _m = JsonSerializer.Deserialize<Memory>(File.ReadAllText(_stateFile)) ?? new(); } catch (JsonException) { _m = new(); }
        // Cài tay một bản mới hơn vào thư mục gốc thì dùng bản đó.
        if (_m.Current == "" || !Directory.Exists(Dir(_m.Current)) || Release.Newer(_factory, _m.Current)) _m.Current = _factory;
    }
    // Ghi ra tệp khác rồi đổi tên: mất điện giữa chừng không làm hỏng tệp trạng thái.
    void Save() { File.WriteAllText(_stateFile + ".tmp", JsonSerializer.Serialize(_m)); File.Move(_stateFile + ".tmp", _stateFile, true); }
}
