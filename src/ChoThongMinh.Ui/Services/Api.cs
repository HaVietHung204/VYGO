using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Ui.Services;

public class ApiException(int status, string code, string message) : Exception(message) { public int Status => status; public string Code => code; }

/// <summary>Phần chỉ app điện thoại mới có. Bản web không đăng ký lớp nào: trình duyệt tự giữ phiên trong cookie.</summary>
public interface IAppHost
{
    /// <summary>Mã phiên, cất trong kho bảo mật của điện thoại.</summary>
    Task<string?> GetToken();
    Task SetToken(string? token);
    /// <summary>Mở màn hình nhập địa chỉ máy chủ.</summary>
    void ChangeServer();
}

/// <summary>Nơi duy nhất gọi máy chủ, dùng chung cho web và app.</summary>
public class Api(HttpClient http, LocalStore store, IAppHost? app = null)
{
    const string Me = "ctm_toi"; string? _token; DateTime _expires; Task<bool>? _refreshing;
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Địa chỉ máy chủ, không có gạch chéo cuối.</summary>
    public string Server => http.BaseAddress!.GetLeftPart(UriPartial.Authority);
    public bool IsApp => app is not null;
    public void ChangeServer() => app?.ChangeServer();
    /// <summary>Địa chỉ ảnh. App không nằm trên máy chủ nên phải ghi đủ.</summary>
    public string? Image(string? path) => path is null || app is null ? path : Server + path;
    async Task<RefreshRequest> Token() => new() { RefreshToken = app is null ? null : await app.GetToken() };
    public MeDto? User { get; private set; }
    public bool Ready { get; private set; }
    /// <summary>Khác null khi máy chủ chạy ở chế độ trình diễn.</summary>
    public DemoDto? Demo { get; private set; }
    public event Action? Changed;

    public bool IsAdmin => User?.Roles.Any(r => r.Role == Role.SystemAdmin) == true;
    public bool IsManager => IsAdmin || User?.Roles.Any(r => r.Role == Role.MarketManager) == true;

    /// <summary>Khôi phục phiên từ cookie khi mở trang. Mất mạng thì dùng tên và quyền đã nhớ, để màn hình cân vẫn mở được; máy chủ vẫn kiểm tra lại khi có mạng.</summary>
    public async Task Start() { if (!Ready) { try { Demo = (await Get<AppVersionDto>("version", 5)).Demo; } catch (ApiException) { } try { await Refresh(); } catch (ApiException) { User = await store.Get<MeDto>(Me); } Ready = true; Changed?.Invoke(); } }

    Task<bool> Refresh() => _refreshing ??= DoRefresh();
    async Task<bool> DoRefresh()
    {
        try
        {
            var t = await Token(); if (IsApp && t.RefreshToken is null) { await Set(null); return false; }
            var r = await Raw(HttpMethod.Post, "auth/refresh", JsonContent.Create(t));
            if (r.StatusCode == HttpStatusCode.Unauthorized) { await Set(null); return false; }
            if (!r.IsSuccessStatusCode) throw await Error(r);
            await Set(await r.Content.ReadFromJsonAsync<AuthResponse>(Json)); return true;
        }
        finally { _refreshing = null; }
    }

    async Task Set(AuthResponse? r) { if (app is not null) await app.SetToken(r?.RefreshToken); _token = r?.AccessToken; _expires = r?.AccessTokenExpiresAt ?? default; User = r?.User; if (User is null) await store.Remove(Me); else await store.Set(Me, User); Changed?.Invoke(); }

    async Task<HttpResponseMessage> Raw(HttpMethod m, string url, HttpContent? body, int seconds = 20)
    {
        var q = new HttpRequestMessage(m, "api/v1/" + url) { Content = body };
        if (!IsApp) q.Headers.Add("X-Client", "web");
        if (_token is not null) q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try { return await http.SendAsync(q, limit.Token); }
        catch (HttpRequestException) { throw new ApiException(0, "offline", "Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại."); }
        // Phải bắt riêng: Blazor lặng lẽ bỏ qua việc bị hủy, màn hình sẽ kẹt ở trạng thái đang chờ.
        catch (TaskCanceledException) { throw new ApiException(0, "timeout", "Máy chủ trả lời quá lâu. Hãy thử lại."); }
    }

    static async Task<ApiException> Error(HttpResponseMessage r)
    {
        try
        {
            var e = await r.Content.ReadFromJsonAsync<JsonElement>();
            return new((int)r.StatusCode, e.TryGetProperty("code", out var c) ? c.GetString()! : "", e.GetProperty("detail").GetString()!);
        }
        catch (Exception) { return new((int)r.StatusCode, "", $"Máy chủ báo lỗi {(int)r.StatusCode}."); }
    }

    async Task<HttpResponseMessage> Send(HttpMethod m, string url, Func<HttpContent>? body, int seconds = 20)
    {
        if (User is not null && _expires < DateTime.UtcNow.AddSeconds(20)) await Refresh();
        var r = await Raw(m, url, body?.Invoke(), seconds);
        if (r.StatusCode == HttpStatusCode.Unauthorized && _token is not null && await Refresh()) r = await Raw(m, url, body?.Invoke(), seconds);
        if (!r.IsSuccessStatusCode) throw await Error(r);
        return r;
    }

    public async Task<T> Get<T>(string url, int seconds = 20) => (await (await Send(HttpMethod.Get, url, null, seconds)).Content.ReadFromJsonAsync<T>(Json))!;
    public Task Post(string url, object body, int seconds = 20) => Send(HttpMethod.Post, url, () => JsonContent.Create(body), seconds);
    public async Task<T> Post<T>(string url, object body, int seconds = 20) => (await (await Send(HttpMethod.Post, url, () => JsonContent.Create(body), seconds)).Content.ReadFromJsonAsync<T>(Json))!;
    public Task Put(string url, object body) => Send(HttpMethod.Put, url, () => JsonContent.Create(body));
    public Task Delete(string url) => Send(HttpMethod.Delete, url, null);
    /// <summary>Gửi câu nói, ảnh, hoặc cả hai cho trợ lý AI.</summary>
    public async Task<T> Ask<T>(string url, string text, byte[]? photo) => (await (await Send(HttpMethod.Post, url, () =>
    {
        var f = new MultipartFormDataContent { { new StringContent(text), "text" } };
        if (photo is not null) f.Add(new ByteArrayContent(photo), "file", "anh.jpg");
        return f;
    }, 300)).Content.ReadFromJsonAsync<T>(Json))!;
    public async Task<T> Upload<T>(string url, byte[] data, string name, int seconds = 300) => (await (await Send(HttpMethod.Post, url, () => new MultipartFormDataContent { { new ByteArrayContent(data), "file", name } }, seconds)).Content.ReadFromJsonAsync<T>(Json))!;
    public Task Upload(string url, byte[] data, string name) => Send(HttpMethod.Post, url, () => new MultipartFormDataContent { { new ByteArrayContent(data), "file", name } }, 60);

    /// <summary>Đăng nhập, đăng ký, cài đặt, đổi mật khẩu đều trả về phiên mới.</summary>
    public async Task SignIn(string path, object body) => await Set(await Post<AuthResponse>("auth/" + path, body));
    public async Task SignOut() { try { await Post("auth/logout", await Token()); } finally { await Set(null); } }
    public async Task Reload() { User = await Get<MeDto>("me"); Changed?.Invoke(); }
}

public class Toasts
{
    public string? Text { get; private set; } public bool IsError { get; private set; }
    public event Action? Changed; int _n;
    public async void Show(string text, bool error = false)
    {
        Text = text; IsError = error; var n = ++_n; Changed?.Invoke();
        await Task.Delay(error ? 6000 : 3000);
        if (n == _n) { Text = null; Changed?.Invoke(); }
    }
}
