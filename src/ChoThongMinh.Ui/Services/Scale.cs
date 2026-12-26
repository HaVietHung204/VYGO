using System.Net.WebSockets;
using System.Text.Json;
using ChoThongMinh.Contracts;
using Microsoft.JSInterop;

namespace ChoThongMinh.Ui.Services;

/// <summary>Gross: tổng trên đĩa. Net: đã trừ bì. Stable: số đã đứng yên, mới được tính tiền. Có Error thì không được bán theo cân.</summary>
public record ScaleReading(decimal Gross, decimal Tare, bool Stable, string? Error = null)
{
    public decimal Net => Gross - Tare;
    /// <summary>Đĩa trống. Cân thật hiếm khi về đúng 0 nên chừa vài gam.</summary>
    public bool Empty => Error is null && Net < 0.01m;
}

/// <summary>Mọi loại cân đều qua đây, màn hình không cần biết là cân nào.</summary>
public interface IScale
{
    ScaleReading Reading { get; }
    event Action? Changed;
    void Tare();
}

public class SimulatedScale : IScale
{
    decimal _target; int _run;
    public ScaleReading Reading { get; private set; } = new(0, 0, true);
    public event Action? Changed;
    public decimal Target => _target;
    void Set(ScaleReading r) { Reading = r; Changed?.Invoke(); }
    public void Tare() { if (Reading.Stable) Set(Reading with { Tare = Reading.Gross }); }

    /// <summary>Số nhảy vài nhịp rồi mới đứng yên, giống cân thật.</summary>
    public async Task Put(decimal kg)
    {
        _target = Math.Clamp(Math.Round(kg / 0.005m) * 0.005m, 0, 30); var run = ++_run; var from = Reading.Gross;
        for (var i = 1; i <= 5; i++)
        {
            Set(Reading with { Gross = Math.Round((from + (_target - from) * i / 5) / 0.005m) * 0.005m, Stable = false });
            await Task.Delay(70); if (run != _run) return;
        }
        await Task.Delay(250); if (run == _run) Set(Reading with { Gross = _target, Stable = true });
    }
}

/// <summary>Cân thật, đọc qua chương trình ChoThongMinh.ScaleAgent chạy trên cùng máy.</summary>
public class AgentScale : IScale
{
    static readonly Uri Url = new("ws://localhost:5081/ws"); CancellationTokenSource? _stop;
    public ScaleReading Reading { get; private set; } = new(0, 0, false, "Đang nối với cân…");
    public event Action? Changed;
    void Set(ScaleReading r) { if (r == Reading) return; Reading = r; Changed?.Invoke(); }
    public void Tare() { if (Reading.Stable) Set(Reading with { Tare = Math.Max(0, Reading.Gross) }); }

    public void Start() { Stop(); _stop = new(); _ = Run(_stop.Token); }
    public void Stop() { _stop?.Cancel(); _stop = null; }

    async Task Run(CancellationToken ct)
    {
        var buf = new byte[2048];
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ws = new ClientWebSocket(); await ws.ConnectAsync(Url, ct);
                while (true)
                {
                    // Chương trình đọc cân luôn nhắn ít nhất hai lần mỗi giây; im lâu hơn là đã treo.
                    var got = ws.ReceiveAsync(buf, ct);
                    if (await Task.WhenAny(got, Task.Delay(2000, ct)) != got) break;
                    var r = await got; if (r.MessageType != WebSocketMessageType.Text || !r.EndOfMessage) break;
                    if (JsonSerializer.Deserialize<ScaleMessage>(buf.AsSpan(0, r.Count), JsonSerializerOptions.Web) is not { } m) break;
                    // Mất kết nối vẫn giữ số trừ bì, để rổ đang nằm trên cân không bị tính tiền.
                    Set(new(m.Kg, Reading.Tare, m.Error is null && m.Stable, m.Error));
                }
            }
            catch (Exception e) when (e is WebSocketException or JsonException or OperationCanceledException or InvalidOperationException) { }
            if (ct.IsCancellationRequested) return;
            Set(new(0, Reading.Tare, false, "Chưa nối được với cân. Hãy mở chương trình đọc cân trên máy này."));
            try { await Task.Delay(1500, ct); } catch (OperationCanceledException) { return; }
        }
    }
}

/// <summary>Chọn cân giả lập hoặc cân thật, nhớ lựa chọn trên máy này. Cân thật mất kết nối thì báo lỗi, không tự quay về cân giả lập.</summary>
public class ScaleSwitch : IScale
{
    readonly SimulatedScale _sim = new(); readonly AgentScale _real = new(); readonly IJSRuntime _js; bool _loaded;
    public ScaleSwitch(IJSRuntime js) { _js = js; _sim.Changed += () => { if (!IsReal) Changed?.Invoke(); }; _real.Changed += () => { if (IsReal) Changed?.Invoke(); }; }
    public bool IsReal { get; private set; }
    public SimulatedScale? Simulated => IsReal ? null : _sim;
    IScale Now => IsReal ? _real : _sim;
    public ScaleReading Reading => Now.Reading;
    public event Action? Changed;
    public void Tare() => Now.Tare();

    public async Task Load()
    {
        if (_loaded) return;
        _loaded = true;
        try { if (await _js.InvokeAsync<string?>("localStorage.getItem", "ctm_can") == "that") Set(true); } catch (JSException) { }
    }
    public async Task Use(bool real) { Set(real); try { await _js.InvokeVoidAsync("localStorage.setItem", "ctm_can", real ? "that" : "gia"); } catch (JSException) { } }
    void Set(bool real) { IsReal = real; if (real) _real.Start(); else _real.Stop(); Changed?.Invoke(); }
}
