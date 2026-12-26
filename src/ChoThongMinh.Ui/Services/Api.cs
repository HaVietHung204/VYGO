using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Ui.Services;

public class ApiException(int status, string code, string message) : Exception(message) { public int Status => status; public string Code => code; }

/// <summary>Nơi duy nhất gọi máy chủ. App sau này gọi đúng các địa chỉ này.</summary>
public class Api(HttpClient http)
{
    string? _token; DateTime _expires; Task<bool>? _refreshing;
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public MeDto? User { get; private set; }
    public bool Ready { get; private set; }
    public event Action? Changed;

    public bool IsAdmin => User?.Roles.Any(r => r.Role == Role.SystemAdmin) == true;
    public bool IsManager => IsAdmin || User?.Roles.Any(r => r.Role == Role.MarketManager) == true;

    /// <summary>Khôi phục phiên từ cookie khi mở trang.</summary>
    public async Task Start() { if (!Ready) { try { await Refresh(); } catch (ApiException) { } Ready = true; Changed?.Invoke(); } }

    Task<bool> Refresh() => _refreshing ??= DoRefresh();
    async Task<bool> DoRefresh()
    {
        try
        {
            var r = await Raw(HttpMethod.Post, "auth/refresh", JsonContent.Create(new RefreshRequest()));
            if (r.StatusCode == HttpStatusCode.Unauthorized) { Set(null); return false; }
            if (!r.IsSuccessStatusCode) throw await Error(r);
            Set(await r.Content.ReadFromJsonAsync<AuthResponse>(Json)); return true;
        }
        finally { _refreshing = null; }
    }

    void Set(AuthResponse? r) { _token = r?.AccessToken; _expires = r?.AccessTokenExpiresAt ?? default; User = r?.User; Changed?.Invoke(); }

    async Task<HttpResponseMessage> Raw(HttpMethod m, string url, HttpContent? body)
    {
        var q = new HttpRequestMessage(m, "api/v1/" + url) { Content = body };
        q.Headers.Add("X-Client", "web");
        if (_token is not null) q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        try { return await http.SendAsync(q); }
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

    async Task<HttpResponseMessage> Send(HttpMethod m, string url, Func<HttpContent>? body)
    {
        if (_token is not null && _expires < DateTime.UtcNow.AddSeconds(20)) await Refresh();
        var r = await Raw(m, url, body?.Invoke());
        if (r.StatusCode == HttpStatusCode.Unauthorized && _token is not null && await Refresh()) r = await Raw(m, url, body?.Invoke());
        if (!r.IsSuccessStatusCode) throw await Error(r);
        return r;
    }

    public async Task<T> Get<T>(string url) => (await (await Send(HttpMethod.Get, url, null)).Content.ReadFromJsonAsync<T>(Json))!;
    public Task Post(string url, object body) => Send(HttpMethod.Post, url, () => JsonContent.Create(body));
    public async Task<T> Post<T>(string url, object body) => (await (await Send(HttpMethod.Post, url, () => JsonContent.Create(body))).Content.ReadFromJsonAsync<T>(Json))!;
    public Task Put(string url, object body) => Send(HttpMethod.Put, url, () => JsonContent.Create(body));
    public Task Delete(string url) => Send(HttpMethod.Delete, url, null);
    /// <summary>Gửi câu nói, ảnh, hoặc cả hai cho trợ lý AI.</summary>
    public async Task<T> Ask<T>(string url, string text, byte[]? photo) => (await (await Send(HttpMethod.Post, url, () =>
    {
        var f = new MultipartFormDataContent { { new StringContent(text), "text" } };
        if (photo is not null) f.Add(new ByteArrayContent(photo), "file", "anh.jpg");
        return f;
    })).Content.ReadFromJsonAsync<T>(Json))!;
    public async Task<T> Upload<T>(string url, byte[] data, string name) => (await (await Send(HttpMethod.Post, url, () => new MultipartFormDataContent { { new ByteArrayContent(data), "file", name } })).Content.ReadFromJsonAsync<T>(Json))!;
    public Task Upload(string url, byte[] data, string name) => Send(HttpMethod.Post, url, () => new MultipartFormDataContent { { new ByteArrayContent(data), "file", name } });

    /// <summary>Đăng nhập, đăng ký, cài đặt, đổi mật khẩu đều trả về phiên mới.</summary>
    public async Task SignIn(string path, object body) => Set(await Post<AuthResponse>("auth/" + path, body));
    public async Task SignOut() { try { await Post("auth/logout", new RefreshRequest()); } finally { Set(null); } }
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
