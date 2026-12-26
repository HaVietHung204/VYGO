using System.Text.Json;
using Microsoft.JSInterop;

namespace ChoThongMinh.Ui.Services;

/// <summary>Kho nhỏ trên máy (localStorage), còn nguyên khi tắt trình duyệt hay mất điện.</summary>
public class LocalStore(IJSRuntime js)
{
    /// <summary>false khi trình duyệt chặn hoặc đã đầy.</summary>
    public async Task<bool> Set(string key, object value) { try { await js.InvokeVoidAsync("localStorage.setItem", key, JsonSerializer.Serialize(value)); return true; } catch (JSException) { return false; } }
    public async Task<T?> Get<T>(string key) where T : class
    {
        try { return await js.InvokeAsync<string?>("localStorage.getItem", key) is { } t ? JsonSerializer.Deserialize<T>(t) : null; }
        catch (Exception e) when (e is JSException or JsonException) { return null; }
    }
    public async Task Remove(string key) { try { await js.InvokeVoidAsync("localStorage.removeItem", key); } catch (JSException) { } }
    public async Task<List<string>> Keys(string prefix)
    {
        var all = new List<string>();
        try { for (var i = 0; await js.InvokeAsync<string?>("localStorage.key", i) is { } k; i++) if (k.StartsWith(prefix)) all.Add(k); } catch (JSException) { }
        return all;
    }
}
