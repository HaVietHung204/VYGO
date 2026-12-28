using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.ScaleAgent;

public class ScaleSettings
{
    public string Port { get; set; } = ""; public int Baud { get; set; } = 9600; public int DataBits { get; set; } = 8; public string Parity { get; set; } = "None"; public string StopBits { get; set; } = "One";
    public string Ask { get; set; } = ""; public int AskEveryMs { get; set; } = 200; public string Unit { get; set; } = "kg"; public decimal MaxKg { get; set; } = 30; public int StableMs { get; set; } = 600; public string Pattern { get; set; } = "";
    public string[] Origins { get; set; } = []; public string Listen { get; set; } = "http://localhost:5081";
    // Tự cập nhật. Server trống thì chạy như thường, không hỏi máy chủ.
    public string Server { get; set; } = ""; public string Key { get; set; } = ""; public string PublicKey { get; set; } = "";
    public int PollSeconds { get; set; } = 60; public int IdleSeconds { get; set; } = 120; public int TrialSeconds { get; set; } = 60;
}

/// <summary>Biến chuỗi byte từ cân thành số kg. Không chắc thì báo lỗi, không đoán.</summary>
public class ScaleReader(ScaleSettings cfg, TimeProvider time)
{
    // Khung thường gặp: "ST,GS,+  1.235kg", "US,NT,-0.010 kg", "  1.235", "OL".
    static readonly Regex Common = new(@"^\W*(?:(?<s>ST)|(?<m>US))?[\s,]*(?:GS|NT|G|N|TR)?[\s,:]*(?<w>[+-]?\s*\d+(?:[.,]\d+)?)\s*(?<u>kg|g)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    static readonly Regex Over = new(@"^\W*(?:OL|OVER|ERR|E\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    readonly Regex _re = cfg.Pattern == "" ? Common : new(cfg.Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    readonly StringBuilder _line = new(); readonly Lock _lock = new();
    decimal _kg; bool _stable; string? _fault = "Chưa nhận được số từ cân."; long _good, _since, _moved = time.GetTimestamp(); decimal _at; bool _any;
    /// <summary>Số cân không đổi quá 10 g trong bao lâu. Để rổ trên cân cả ngày vẫn tính là rảnh.</summary>
    public double IdleSeconds { get { lock (_lock) return time.GetElapsedTime(_moved).TotalSeconds; } }
    public string LastLine { get; private set; } = "";

    /// <summary>Cân gửi rời từng mẩu, nên ghép tới khi hết dòng.</summary>
    public void Feed(ReadOnlySpan<byte> data)
    {
        lock (_lock) foreach (var b in data)
        {
            if (b is 13 or 10 or 2 or 3) { if (_line.Length > 0) { Line(_line.ToString()); _line.Clear(); } }
            else if (_line.Length < 100) _line.Append(b is >= 32 and < 127 ? (char)b : '?');
        }
    }

    void Line(string s)
    {
        LastLine = s;
        if (Over.IsMatch(s)) { _fault = "Cân báo quá tải hoặc lỗi. Hãy nhấc bớt hàng."; _any = false; return; }
        var now = time.GetTimestamp();
        if (Parse(s) is not { } p)
        {
            // Lẻ tẻ một khung hỏng thì chờ khung sau. Chưa từng đọc được khung nào thì là sai cấu hình.
            if (!_any) _fault = "Cân có gửi nhưng không đọc được số. Kiểm tra tốc độ cổng và Pattern trong scale.json.";
            return;
        }
        if (!_any || p.Kg != _kg) _since = now;
        if (Math.Abs(p.Kg - _at) > 0.01m) (_at, _moved) = (p.Kg, now);
        _kg = p.Kg; _any = true; _good = now; _fault = null;
        // Cân nói "đã đứng" thì tin cân. Cân không nói thì tự xem số có đứng yên đủ lâu không.
        _stable = p.Stable ?? time.GetElapsedTime(_since, now).TotalMilliseconds >= cfg.StableMs;
    }

    (decimal Kg, bool? Stable)? Parse(string s)
    {
        Match m; try { m = _re.Match(s); } catch (RegexMatchTimeoutException) { return null; }
        if (!m.Success || !decimal.TryParse(m.Groups["w"].Value.Replace(" ", "").Replace(',', '.'), NumberStyles.Number & ~NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var v)) return null;
        var unit = (m.Groups["u"].Success ? m.Groups["u"].Value : cfg.Unit).ToLowerInvariant();
        if (unit == "g") v /= 1000; else if (unit != "kg") return null;
        if (Math.Abs(v) > cfg.MaxKg) return null;
        return (v, m.Groups["s"].Success ? true : m.Groups["m"].Success ? false : null);
    }

    public void Fault(string message) { lock (_lock) { _fault = message; _any = false; _line.Clear(); } }

    /// <summary>Số quá 1,5 giây chưa được cân nhắc lại thì không còn tin được.</summary>
    public ScaleMessage Current
    {
        get
        {
            lock (_lock)
            {
                if (_fault is not null) return new(0, false, _fault);
                if (time.GetElapsedTime(_good).TotalMilliseconds > 1500) return new(0, false, "Cân ngừng gửi số. Kiểm tra dây và nguồn của cân.");
                return new(_kg, _stable, null);
            }
        }
    }
}
