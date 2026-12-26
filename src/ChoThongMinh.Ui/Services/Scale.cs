namespace ChoThongMinh.Ui.Services;

/// <summary>Gross: tổng trên đĩa. Net: đã trừ bì. Stable: số đã đứng yên, mới được tính tiền.</summary>
public record ScaleReading(decimal Gross, decimal Tare, bool Stable) { public decimal Net => Gross - Tare; }

/// <summary>Mọi loại cân đều qua đây. Có cân thật thì viết thêm một lớp đọc cổng RS232, màn hình không phải sửa.</summary>
public interface IScale
{
    ScaleReading Reading { get; }
    event Action? Changed;
    void Tare();
    /// <summary>true: hiện thanh kéo để giả làm hàng trên cân.</summary>
    bool IsSimulated { get; }
}

public class SimulatedScale : IScale
{
    decimal _target; int _run;
    public ScaleReading Reading { get; private set; } = new(0, 0, true);
    public event Action? Changed;
    public bool IsSimulated => true;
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
