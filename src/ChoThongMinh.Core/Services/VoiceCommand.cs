using System.Globalization;
using System.Text.RegularExpressions;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Core.Services;

/// <summary>Hiểu câu như "cà chua hai lăm nghìn". Dùng quy tắc, không dùng AI, để cùng một câu luôn ra cùng kết quả.</summary>
public static partial class VoiceCommand
{
    static readonly Dictionary<string, int> Digit = new() { ["không"] = 0, ["một"] = 1, ["mốt"] = 1, ["hai"] = 2, ["ba"] = 3, ["bốn"] = 4, ["tư"] = 4, ["năm"] = 5, ["lăm"] = 5, ["nhăm"] = 5, ["sáu"] = 6, ["bảy"] = 7, ["bẩy"] = 7, ["tám"] = 8, ["chín"] = 9 };
    static readonly HashSet<string> Thousand = ["nghìn", "ngàn", "k"], Ten = ["mươi", "chục"], Odd = ["lẻ", "linh"],
        Weight = ["kg", "ký", "kí", "cân", "lạng", "gam", "gram", "g"], Counted = ["bó", "cái", "gói", "hộp", "lít", "chai", "con", "quả", "trái", "củ"],
        Filler = ["giá", "bán", "lấy", "cho", "là", "đồng", "đ", "nhé", "nha", "ạ", "tôi", "em", "anh", "chị", "cô", "thêm", "món", "nửa"];
    [GeneratedRegex(@"(?<![\d.,])([1-9])[,\s]+(?=(\d)[.,]\d{3}(?!\d))\2")] private static partial Regex Broken();
    [GeneratedRegex(@"(?<!\d)([2-9])0\s*[-/]\s*([1-9])\.?000(?!\d)")] private static partial Regex Tens();
    [GeneratedRegex(@"\d+(?:[.,]\d+)*|\p{L}+")] private static partial Regex Token();

    public static VoiceCommandDto Parse(string text, IReadOnlyList<(Guid Id, string Name, string Aliases)> products)
    {
        // Máy nghe hay viết "hai lăm nghìn" thành "2, 5.000" và "hai mươi hai nghìn" thành "20/2000".
        var words = Split(Broken().Replace(Tens().Replace(text, "${1}${2}000"), "$1$2")); var plain = words.Select(Texts.Searchable).ToList();
        var best = new List<Guid>(); int score = 0, at = 0, length = 0;
        foreach (var p in products)
        {
            int mine = 0, from = 0, size = 0;
            foreach (var name in new[] { p.Name }.Concat(p.Aliases.Split(',')).Select(Split).Where(n => n.Count > 0))
            {
                var bare = name.Select(Texts.Searchable).ToList();
                for (var i = 0; i + name.Count <= words.Count; i++)
                {
                    var exact = Enumerable.Range(0, name.Count).All(k => words[i + k] == name[k]);
                    // "mười" bỏ dấu giống "muối": từ chỉ số thì phải đúng dấu mới tính là tên món.
                    if (!exact && !Enumerable.Range(0, name.Count).All(k => plain[i + k] == bare[k] && (words[i + k] == name[k] || !IsNumber(words[i + k])))) continue;
                    var s = name.Count * 2 + (exact ? 1 : 0);
                    if (s > mine) (mine, from, size) = (s, i, name.Count);
                }
            }
            if (mine == 0 || mine < score) continue;
            if (mine > score) { best.Clear(); (score, at, length) = (mine, from, size); }
            best.Add(p.Id);
        }
        var sure = score > 0;
        if (!sure) (best, at, length) = Near(words, products);
        words.RemoveRange(at, length);
        // Tên món bị rút ra có thể làm hai số dính nhau, nên đọc từng phía.
        var (price, count) = Numbers(words[..at]); var (p2, c2) = Numbers(words[at..]);
        return new(text, best, p2 ?? price, c2 ?? count, sure);
    }

    static List<string> Split(string s) => Token().Matches(s.Normalize().ToLower(CultureInfo.GetCultureInfo("vi-VN"))).Select(m => m.Value).ToList();
    static bool IsNumber(string w) => char.IsAsciiDigit(w[0]) || Digit.ContainsKey(w) || Thousand.Contains(w) || Ten.Contains(w) || Odd.Contains(w) || w is "mười" or "trăm" or "triệu" or "rưỡi";

    /// <summary>Nói thiếu tên, hoặc máy nghe lệch vài chữ cái. Kết quả luôn phải hỏi lại người bán.</summary>
    static (List<Guid> Ids, int At, int Length) Near(List<string> words, IReadOnlyList<(Guid Id, string Name, string Aliases)> products)
    {
        var said = words.Where(w => !IsNumber(w) && !Filler.Contains(w) && !Weight.Contains(w) && !Counted.Contains(w)).ToList();
        if (said.Count == 0) return ([], 0, 0);
        var bare = string.Join(' ', said.Select(Texts.Searchable));
        var part = products.Where(p => $" {Texts.Searchable(p.Name)} ".Contains($" {bare} ")).Select(p => p.Id).Take(6).ToList();
        if (part.Count > 0) return (part, 0, 0);
        // Trượt từng tên món dọc câu nói, cho lệch tối đa một phần ba số chữ cái.
        double best = 1; var ids = new List<Guid>(); int at = 0, length = 0;
        foreach (var p in products)
        {
            var name = Texts.Searchable(p.Name); var n = Split(name).Count; if (name.Length < 5) continue;
            for (var i = 0; i + n <= words.Count; i++)
            {
                var piece = words.GetRange(i, n); if (piece.Any(IsNumber)) continue;
                var d = Distance(string.Join(' ', piece.Select(Texts.Searchable)), name); var r = (double)d / name.Length;
                if (d > name.Length / 3 || r > best) continue;
                if (r < best) { ids.Clear(); (best, at, length) = (r, i, n); }
                if (!ids.Contains(p.Id)) ids.Add(p.Id);
            }
        }
        return (ids.Take(6).ToList(), at, length);
    }
    static int Distance(string a, string b)
    {
        var d = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++) { var last = d[0]; d[0] = i; for (var j = 1; j <= b.Length; j++) { var t = d[j]; d[j] = Math.Min(Math.Min(d[j], d[j - 1]) + 1, last + (a[i - 1] == b[j - 1] ? 0 : 1)); last = t; } }
        return d[^1];
    }

    static (decimal? Price, int? Count) Numbers(List<string> w)
    {
        decimal? price = null; int? count = null;
        for (var i = 0; i < w.Count; i++)
        {
            if (!IsNumber(w[i]) || Odd.Contains(w[i])) continue;
            var end = i; while (end < w.Count && IsNumber(w[end])) end++;
            var unit = end < w.Count && (Weight.Contains(w[end]) || Counted.Contains(w[end])); var cut = end;
            // "hai lăm nghìn một ký": số sát đơn vị là số lượng, phần trước là giá.
            if (unit && end - i > 1 && (Digit.ContainsKey(w[end - 1]) || char.IsAsciiDigit(w[end - 1][0])) && (Thousand.Contains(w[end - 2]) || char.IsAsciiDigit(w[end - 2][0]) || w[end - 1] == "một" && w[end - 2] != "mười")) cut = end - 1;
            // "nghìn một ký" bị nghe thành "nghìn một tí": không ai nói "hai mươi nghìn một" để chỉ 20.100.
            else if (!unit && end - i > 1 && w[end - 1] is "một" or "1" && (Thousand.Contains(w[end - 2]) || w[end - 2].Length > 4 && char.IsAsciiDigit(w[end - 2][0]))) cut = end - 1;
            if (!unit || cut < end) price ??= Money(w[i..cut], end < w.Count && cut == end && w[end] is "đồng" or "đ");
            if (unit && Counted.Contains(w[end]) && Value(w[(cut < end ? cut : i)..end]).Value is >= 1 and <= 1000 and var n && n == decimal.Truncate(n)) count ??= (int)n;
            i = end;
        }
        return (price, count);
    }

    static decimal? Money(List<string> w, bool dong)
    {
        var (v, unit) = Value(w);
        // Ở chợ "hai lăm" là hai mươi lăm nghìn.
        if (!unit && v < 1000 && !(dong && v >= 100)) v *= 1000;
        // Giá lẻ dưới 100 đồng chắc chắn là nghe sai: thà không có giá còn hơn giá bậy.
        return v is >= 100 and <= 1_000_000_000 && v % 100 == 0 ? v : null;
    }

    /// <summary>Unit: trong câu đã có chữ nghìn hoặc triệu.</summary>
    static (decimal Value, bool Unit) Value(List<string> w)
    {
        decimal total = 0, group = 0; decimal? d = null; var unit = false; decimal last = 1; var after = 1m; // after: hàng mà một chữ số lẻ đứng sau thuộc về
        foreach (var x in w)
        {
            if (char.IsAsciiDigit(x[0])) { if (d is not null) group += d.Value * 10; d = Read(x); after = 1; }
            else if (Digit.TryGetValue(x, out var n)) { if (d is not null) { group += d.Value * 10; after = 1; } d = n; }
            else if (x == "mười") { group += (d ?? 1) * 10; d = null; after = 1; last = 10; }
            else if (Ten.Contains(x)) { group += (d ?? 1) * 10; d = null; after = 1; last = 10; }
            else if (x == "trăm") { group += (d ?? 1) * 100; d = null; after = 10; last = 100; }
            else if (Odd.Contains(x)) after = 1;
            else if (Thousand.Contains(x) || x == "triệu")
            {
                var size = x == "triệu" ? 1_000_000m : 1000m; group += (d ?? 0) * after; d = null;
                total += (group == 0 ? 1 : group) * size; group = 0; after = size / 10; last = size; unit = true;
            }
            else if (x == "rưỡi") { group += (d ?? 0) * after; if (d is not null) last = 1; d = null; group += last / 2; }
        }
        return (total + group + (d ?? 0) * after, unit);
    }
    static decimal Read(string s)
    {
        var p = s.Split('.', ',');
        if (p.Length > 1 && p.Skip(1).All(x => x.Length == 3)) s = string.Concat(p); else s = p.Length > 1 ? p[0] + "." + p[1] : s;
        return s.Length > 12 ? 0 : decimal.Parse(s, CultureInfo.InvariantCulture);
    }
}
