using Microsoft.JSInterop;

namespace ChoThongMinh.Ui.Services;

/// <summary>Đọc to tên món, số cân và tiền. Bật tắt nhớ theo từng máy.</summary>
public class Speaker(IJSRuntime js)
{
    IJSObjectReference? _js; bool _loaded;
    public bool On { get; private set; }

    async Task<IJSObjectReference> Module() => _js ??= await js.InvokeAsync<IJSObjectReference>("import", "./_content/ChoThongMinh.Ui/voice.js");
    public async Task Load()
    {
        if (_loaded) return;
        _loaded = true;
        try { On = await js.InvokeAsync<string?>("localStorage.getItem", "ctm_doc") == "co" && await (await Module()).InvokeAsync<bool>("ready"); } catch (JSException) { }
    }
    /// <summary>false khi máy chưa có giọng tiếng Việt.</summary>
    public async Task<bool> Set(bool on)
    {
        if (on && !await (await Module()).InvokeAsync<bool>("ready")) return false;
        On = on; try { await js.InvokeVoidAsync("localStorage.setItem", "ctm_doc", on ? "co" : "khong"); } catch (JSException) { }
        if (on) await Say("Đã bật đọc to.");
        return true;
    }
    public async Task Say(string text) { if (On) try { await (await Module()).InvokeVoidAsync("say", text); } catch (JSException) { /* Không đọc được thì vẫn bán bình thường. */ } }
}
