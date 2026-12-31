using Microsoft.Extensions.Configuration;
using System.Text;
using ChoThongMinh.Contracts;
using ChoThongMinh.ScaleAgent;

namespace ChoThongMinh.Tests;

public class ScaleReaderTests
{
    [Fact]
    public void Installer_fills_the_real_scale_json()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, ScaleConfig.Fill(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "scale.json")), @"\\.\COM12", "4800", "http://192.168.1.10:5080", "khoa", "MFk+/w=="));
            var s = new ConfigurationBuilder().AddJsonFile(file).Build().Get<ScaleSettings>()!;
            Assert.Equal((@"\\.\COM12", 4800, "http://192.168.1.10:5080", "khoa", "MFk+/w==", "http://localhost:5081"), (s.Port, s.Baud, s.Server, s.Key, s.PublicKey, s.Listen)); Assert.Equal(["http://192.168.1.10:5080"], s.Origins);
            // Máy chủ chuyển sang HTTPS: đổi cả trang được phép lẫn máy chủ, không đụng địa chỉ của chính chương trình đọc cân.
            var old = File.ReadAllText(file); Assert.Equal("http://192.168.1.10:5080", ScaleConfig.Origin(old)); File.WriteAllText(file, ScaleConfig.Move(old, "http://192.168.1.10:5080", "https://192.168.1.10:5443"));
            s = new ConfigurationBuilder().AddJsonFile(file).Build().Get<ScaleSettings>()!; Assert.Equal(("https://192.168.1.10:5443", "khoa", "http://localhost:5081"), (s.Server, s.Key, s.Listen)); Assert.Equal(["https://192.168.1.10:5443"], s.Origins);
        }
        finally { File.Delete(file); }
    }

    class Clock : TimeProvider { public long Ms = 1000; public override long TimestampFrequency => 1000; public override long GetTimestamp() => Ms; }
    static (ScaleReader R, Clock C) New(Action<ScaleSettings>? set = null) { var s = new ScaleSettings(); set?.Invoke(s); var c = new Clock(); return (new(s, c), c); }
    static void Send(ScaleReader r, string s) => r.Feed(Encoding.ASCII.GetBytes(s));

    [Theory]
    [InlineData("ST,GS,+  1.235kg\r\n", 1.235, true)] [InlineData("US,NT,-0.010 kg\r\n", -0.010, false)] [InlineData("\u0002ST 0,500 kg\u0003", 0.5, true)]
    [InlineData("ST,GS,+ 735 g\r\n", 0.735, true)] [InlineData("ST,+00012.340kg\n", 12.34, true)] [InlineData("ST,GS,-  0.005kg\r\n", -0.005, true)]
    public void Reads_common_frames(string frame, double kg, bool stable) { var (r, _) = New(); Send(r, frame); Assert.Equal(new ScaleMessage((decimal)kg, stable, null), r.Current); }

    [Theory]
    [InlineData("ST,GS,+  1.235lb\r\n")] [InlineData("ST,GS,+ 99.000kg\r\n")] [InlineData("ST,GS,+  1.2.35kg\r\n")] [InlineData("ST,GS,1.2 3.4kg\r\n")] [InlineData("???\r\n")] [InlineData("OL\r\n")] [InlineData("ST,GS,+  1.235kg")] [InlineData("ST,GS,+ 1.2?5kg\r\n")]
    public void Never_guesses(string frame) { var (r, _) = New(); Send(r, frame); Assert.NotNull(r.Current.Error); Assert.False(r.Current.Stable); }

    [Fact]
    public void Joins_pieces_and_skips_one_broken_frame()
    {
        var (r, _) = New(); foreach (var c in "35kg\r\nST,GS,+  0.250kg\r\nST,G?!\r\n") Send(r, c.ToString());
        Assert.Equal(new(0.25m, true, null), r.Current);
    }

    [Fact]
    public void Works_out_stability_when_the_scale_does_not_say()
    {
        var (r, c) = New();
        foreach (var (w, stable) in new[] { ("0.100", false), ("0.300", false), ("0.500", false), ("0.500", false), ("0.500", false), ("0.500", true), ("0.505", false) }) { Send(r, w + "\r\n"); Assert.Equal((decimal.Parse(w, System.Globalization.CultureInfo.InvariantCulture), stable), (r.Current.Kg, r.Current.Stable)); c.Ms += 200; }
    }

    [Fact]
    public void Old_numbers_and_overload_are_errors_until_a_new_number()
    {
        var (r, c) = New(); Send(r, "ST,GS,+  1.000kg\r\n"); c.Ms += 1400; Assert.Null(r.Current.Error); c.Ms += 200; Assert.NotNull(r.Current.Error); Assert.Equal(0, r.Current.Kg);
        Send(r, "ST,GS,+  1.000kg\r\n"); Assert.Null(r.Current.Error); Send(r, "OL\r\n"); Assert.Contains("quá tải", r.Current.Error); Send(r, "ST,GS,+  1.000kg\r\n"); Assert.Null(r.Current.Error);
    }

    [Fact] public void Custom_pattern_for_odd_scales() { var (r, _) = New(s => s.Pattern = @"^A\d+(?<s>S)?(?<m>D)?W(?<w>\d+)(?<u>g)$"); Send(r, "A01SW00735g\r"); Assert.Equal(new(0.735m, true, null), r.Current); }
}

public class SpokenTests
{
    [Theory]
    [InlineData(0, "không")] [InlineData(10, "mười")] [InlineData(15, "mười lăm")] [InlineData(21, "hai mươi mốt")] [InlineData(105, "một trăm lẻ năm")] [InlineData(110, "một trăm mười")] [InlineData(25000, "hai mươi lăm nghìn")]
    [InlineData(14500, "mười bốn nghìn năm trăm")] [InlineData(20050, "hai mươi nghìn không trăm năm mươi")] [InlineData(1005000, "một triệu không trăm lẻ năm nghìn")] [InlineData(2000000000, "hai tỷ")] [InlineData(1000000001, "một tỷ không trăm lẻ một")]
    public void Numbers(long n, string s) => Assert.Equal(s, Texts.Words(n));

    [Theory]
    [InlineData(0.5, "năm trăm gam")] [InlineData(1.25, "một ký hai trăm năm mươi gam")] [InlineData(2, "hai ký")] [InlineData(0.005, "năm gam")]
    public void Weights(double q, string s) => Assert.Equal(s, Texts.Spoken((decimal)q, Unit.Kilogram));
}
