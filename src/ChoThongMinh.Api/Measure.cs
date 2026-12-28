using System.Diagnostics;
using System.Net;
using System.Text;
using ChoThongMinh.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChoThongMinh.Api;

/// <summary>Kết quả với một mức dạy. Right: tự chọn đúng. Wrong: tự chọn sai. Asked: không chắc, để người bán chọn trong 3 món. Missed: 3 món gợi ý đều sai.</summary>
public record MeasureRow(int Taught, int Items, int Tests, int Right, int Wrong, int Asked, int Missed);

/// <summary>Đo AI nhận món trên ảnh của chính người dùng. Mỗi thư mục con là một món, ảnh nằm bên trong.</summary>
public static class Measure
{
    const int Rounds = 20; static readonly int[] Levels = [1, 3, 5, 10]; static readonly string[] Types = [".jpg", ".jpeg", ".png", ".webp"];

    public static List<MeasureRow> Score(IReadOnlyDictionary<string, List<float[]>> photos, Dictionary<(string Is, string Said), int>? confused = null)
    {
        var rows = new List<MeasureRow>();
        foreach (var n in Levels)
        {
            var use = photos.Where(p => p.Value.Count > n).ToList(); if (use.Count < 2) continue;
            int right = 0, wrong = 0, asked = 0, missed = 0; var rnd = new Random(n); // cố định để đo lại ra cùng số
            for (var k = 0; k < Rounds; k++)
            {
                // Mỗi lượt bốc ngẫu nhiên ảnh để dạy; chỉ thử trên ảnh chưa dạy.
                var mixed = use.Select(p => (p.Key, V: p.Value.OrderBy(_ => rnd.Next()).ToList())).ToList(); var learned = mixed.ToDictionary(p => p.Key, p => p.V.Take(n).ToList());
                foreach (var (name, v) in mixed) foreach (var x in v.Skip(n))
                {
                    var (ranked, sure) = RecognitionService.Rank(x, learned, true);
                    if (sure && ranked[0].Key == name) right++;
                    else if (sure) { wrong++; if (confused is not null) confused[(name, ranked[0].Key)] = confused.GetValueOrDefault((name, ranked[0].Key)) + 1; }
                    else if (ranked.Take(3).Any(r => r.Key == name)) asked++; else missed++;
                }
            }
            rows.Add(new(n, use.Count, right + wrong + asked + missed, right, wrong, asked, missed));
        }
        return rows;
    }

    /// <summary>Đặt lên cân một món chưa dạy bao giờ: AI phải biết là không chắc. Wrong: AI vẫn tự chọn bừa. Right: cùng mức thận trọng đó, món đã dạy được tự chọn đúng.</summary>
    public static (int Tests, int Wrong, int Right) Strangers(IReadOnlyDictionary<string, List<float[]>> photos)
    {
        int tests = 0, wrong = 0, right = 0; if (photos.Count < 3) return (0, 0, 0);
        foreach (var (name, v) in photos)
        {
            var others = photos.Where(p => p.Key != name).ToDictionary(p => p.Key, p => p.Value);
            foreach (var x in v)
            {
                tests++; if (RecognitionService.Rank(x, others, false).Sure) wrong++;
                var rest = v.Where(y => y != x).ToList(); if (rest.Count == 0) continue;
                var (ranked, sure) = RecognitionService.Rank(x, others.Append(new(name, rest)), false); if (sure && ranked[0].Key == name) right++;
            }
        }
        return (tests, wrong, right);
    }

    public static async Task<int> Run(string folder, string models, IConfiguration cfg)
    {
        folder = Path.GetFullPath(folder);
        if (!Directory.Exists(folder)) { Console.Error.WriteLine("Không thấy thư mục " + folder); return 1; }
        var files = Directory.GetDirectories(folder).Order().Select(d => (Name: Path.GetFileName(d), Files: Directory.GetFiles(d).Where(f => Types.Contains(Path.GetExtension(f).ToLowerInvariant())).Order().ToList())).Where(d => d.Files.Count > 0).ToList();
        if (files.Count < 2) { Console.Error.WriteLine("Cần ít nhất 2 thư mục con, mỗi thư mục một món, bên trong là ảnh của món đó. Ảnh .jpg, .png hoặc .webp; ảnh .heic của iPhone phải đổi sang .jpg."); return 1; }

        using var ai = new DinoEmbedder(models); var photos = new Dictionary<string, List<float[]>>(); var ms = new List<double>(); var bad = new List<string>(); var total = files.Sum(f => f.Files.Count); var done = 0;
        try
        {
            await ai.Embed(await File.ReadAllBytesAsync(files[0].Files[0]), default); // lần đầu phải mở mô hình, không tính giờ
        }
        catch (AppException e) when (e.Code == "ai_not_ready") { Console.Error.WriteLine(e.Message); return 1; }
        catch (AppException) { /* Ảnh hỏng, vòng dưới sẽ ghi lại. */ }
        foreach (var (name, list) in files)
        {
            var v = new List<float[]>();
            foreach (var f in list)
            {
                if (++done % 25 == 0) Console.WriteLine($"Đã xem {done}/{total} ảnh");
                var data = await File.ReadAllBytesAsync(f); var t = Stopwatch.GetTimestamp();
                try { v.Add(await ai.Embed(data, default)); ms.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds); } catch (AppException e) when (e.Code == "bad_image") { bad.Add(Path.GetRelativePath(folder, f)); }
            }
            if (v.Count > 0) photos[name] = v;
        }
        var confused = new Dictionary<(string Is, string Said), int>(); var rows = Score(photos, confused); var (tests, wrong, right) = Strangers(photos); var twins = photos.Values.Sum(Twins);
        if (rows.Count == 0) { Console.Error.WriteLine("Chưa đủ ảnh: cần ít nhất 2 món, mỗi món từ 2 ảnh. Nên có từ 10 ảnh mỗi món."); return 1; }
        var look = await Look(files, cfg);

        ms.Sort(); double At(double p) => ms[Math.Min(ms.Count - 1, (int)(ms.Count * p))];
        var speed = $"Một nửa số ảnh xong trong {At(0.5):0} ms, 95% xong trong {At(0.95):0} ms, chạy bằng CPU ({Environment.ProcessorCount} luồng).";
        var notes = new List<string>();
        if (photos.Values.Min(v => v.Count) < 10) notes.Add($"Có món chỉ có {photos.Values.Min(v => v.Count)} ảnh. Nên có từ 10 ảnh mỗi món, số đo mới đáng tin.");
        if (twins > 0) notes.Add($"Có {twins} ảnh gần như giống hệt ảnh khác cùng món. Ảnh chụp liền nhau làm kết quả đẹp hơn thực tế; hãy chụp vào lúc khác, đặt hàng kiểu khác.");
        if (bad.Count > 0) notes.Add($"Không đọc được {bad.Count} ảnh: {string.Join(", ", bad.Take(5))}{(bad.Count > 5 ? "…" : "")}");

        Console.WriteLine($"\n{photos.Count} món, {photos.Values.Sum(v => v.Count)} ảnh\n");
        foreach (var r in rows) Console.WriteLine($"Dạy {r.Taught} ảnh mỗi món ({r.Items} món): tự chọn đúng {P(r.Right, r.Tests)}, tự chọn sai {P(r.Wrong, r.Tests)}, hỏi lại {P(r.Asked, r.Tests)}, không gợi ý được {P(r.Missed, r.Tests)}");
        if (tests > 0) Console.WriteLine($"Gặp món chưa dạy: chọn bừa {P(wrong, tests)} trong {tests} ảnh. Quầy còn món chưa dạy thì món đã dạy được tự chọn đúng {P(right, tests)}");
        Console.WriteLine($"Tốc độ: {speed}\n{look}"); foreach (var n in notes) Console.WriteLine("Lưu ý: " + n);

        var report = Path.Combine(folder, $"ket-qua-ai-{DateTime.Now:yyyyMMdd-HHmm}.html");
        try { await File.WriteAllTextAsync(report, Html(photos, rows, confused, tests, wrong, right, speed, look, notes)); Console.WriteLine("\nĐã ghi báo cáo: " + report); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine("Không ghi được báo cáo: " + e.Message); return 1; }
        return 0;
    }

    /// <summary>Mô hình đọc ảnh chạy qua Ollama, có card đồ họa thì dùng card. Chỉ thử vài ảnh mỗi món vì mỗi ảnh mất vài giây.</summary>
    static async Task<string> Look(List<(string Name, List<string> Files)> files, IConfiguration cfg)
    {
        var model = cfg["Ai:Model"] ?? "gemma4:12b"; using var http = new HttpClient { BaseAddress = new Uri((cfg["Ai:OllamaUrl"] ?? "http://localhost:11434").TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(180) };
        var ai = new OllamaModel(http, model, NullLogger<OllamaModel>.Instance); var names = files.Select(f => (f.Name, "")).ToList(); var ms = new List<double>(); int right = 0, tests = 0, errors = 0;
        // Lấy đều các món, tối đa 30 ảnh.
        var pick = Enumerable.Range(0, files.Max(f => f.Files.Count)).SelectMany(i => files.Where(f => f.Files.Count > i).Select(f => (f.Name, File: f.Files[i]))).Take(31).ToList();
        foreach (var ((name, file), i) in pick.Select((p, i) => (p, i)))
        {
            var t = Stopwatch.GetTimestamp();
            try
            {
                var r = await AssistantService.See(ai, names, await File.ReadAllBytesAsync(file), default);
                if (i == 0) { Console.WriteLine($"Đang thử mô hình đọc ảnh {model}…"); continue; } // ảnh đầu còn phải nạp mô hình
                ms.Add(Stopwatch.GetElapsedTime(t).TotalSeconds); tests++; if (r.Item == name) right++;
            }
            catch (AppException e) when (e.Code == "ai_not_ready") { return $"Mô hình đọc ảnh: chưa đo. {e.Message}"; }
            catch (AppException) { errors++; if (errors >= 3 && tests == 0) return $"Mô hình đọc ảnh {model}: báo lỗi hoặc trả lời quá lâu, chưa đo được."; }
        }
        if (tests == 0) return $"Mô hình đọc ảnh {model}: chưa đo được.";
        ms.Sort(); return $"Mô hình đọc ảnh {model}, không cần dạy: đúng {right}/{tests} ảnh, một nửa trả lời trong {ms[ms.Count / 2]:0.0} giây{(errors > 0 ? $", lỗi {errors} ảnh" : "")}.";
    }

    static int Twins(List<float[]> v) => v.Where((a, i) => v.Take(i).Any(b => a.Zip(b, (x, y) => x * y).Sum() > 0.985f)).Count();
    static string P(int n, int of) => of == 0 ? "0%" : (100.0 * n / of).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + "%";

    static string Html(Dictionary<string, List<float[]>> photos, List<MeasureRow> rows, Dictionary<(string Is, string Said), int> confused, int tests, int wrong, int right, string speed, string look, List<string> notes)
    {
        string E(string s) => WebUtility.HtmlEncode(s); var b = new StringBuilder();
        b.Append("<!doctype html><html lang=vi><meta charset=utf-8><meta name=viewport content='width=device-width'><title>Kết quả đo AI nhận món</title><style>:root{color-scheme:light dark}body{font:17px/1.6 system-ui,'Segoe UI',sans-serif;max-width:860px;margin:32px auto;padding:0 16px}h2{margin-top:32px}table{border-collapse:collapse;width:100%}th,td{text-align:right;padding:8px;border-bottom:1px solid #8886;font-variant-numeric:tabular-nums}th:first-child,td:first-child{text-align:left}</style>");
        b.Append($"<h1>Kết quả đo AI nhận món</h1><p>Đo ngày {DateTime.Now:dd/MM/yyyy}, {photos.Count} món, {photos.Values.Sum(v => v.Count)} ảnh.</p><h2>Khi quầy đã dạy đủ các món</h2><table><tr><th>Số ảnh đã dạy mỗi món<th>Tự chọn đúng<th>Tự chọn sai<th>Hỏi lại, có món đúng<th>Không gợi ý được</tr>");
        foreach (var r in rows) b.Append($"<tr><td>{r.Taught} ảnh ({r.Items} món)<td>{P(r.Right, r.Tests)}<td>{P(r.Wrong, r.Tests)}<td>{P(r.Asked, r.Tests)}<td>{P(r.Missed, r.Tests)}</tr>");
        b.Append($"</table><p>Mỗi mức đo {Rounds} lượt, mỗi lượt bốc ngẫu nhiên ảnh để dạy và chỉ thử trên ảnh chưa dạy. “Hỏi lại” nghĩa là AI không chắc nên đưa 3 món để người bán chọn.</p>");
        if (tests > 0) b.Append($"<h2>Khi quầy còn món chưa dạy</h2><p>Lúc này AI thận trọng hơn. Đặt một món chưa dạy lên cân, AI chọn bừa {P(wrong, tests)} trong {tests} ảnh; còn lại AI hỏi người bán. Món đã dạy được tự chọn đúng {P(right, tests)}.</p>");
        if (confused.Count > 0)
        {
            b.Append("<h2>Các cặp hay nhầm</h2><table><tr><th>Món thật<th>AI chọn<th>Số lần nhầm</tr>");
            foreach (var c in confused.OrderByDescending(c => c.Value).Take(10)) b.Append($"<tr><td>{E(c.Key.Is)}<td>{E(c.Key.Said)}<td>{c.Value}</tr>");
            b.Append("</table>");
        }
        b.Append($"<h2>Tốc độ</h2><p>Nhận món trên cân: {E(speed)}</p><p>{E(look)}</p>");
        if (notes.Count > 0) { b.Append("<h2>Lưu ý</h2>"); foreach (var n in notes) b.Append($"<p>{E(n)}</p>"); }
        b.Append("<h2>Số ảnh mỗi món</h2><table><tr><th>Món<th>Ảnh</tr>"); foreach (var (k, v) in photos) b.Append($"<tr><td>{E(k)}<td>{v.Count}</tr>");
        return b.Append("</table></html>").ToString();
    }
}
