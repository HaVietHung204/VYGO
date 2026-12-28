using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace ChoThongMinh.Core.Services;

/// <summary>AI hiểu chữ và ảnh. Trả về JSON đúng khuôn schema.</summary>
public interface IAssistantModel { Task<string> Ask(string system, string user, byte[]? jpeg, object schema, CancellationToken ct); }

/// <summary>Chạy AI ngay trên máy qua Ollama; câu nói và ảnh không rời khỏi máy.</summary>
public class OllamaModel(HttpClient http, string model, ILogger<OllamaModel> log) : IAssistantModel
{
    public async Task<string> Ask(string system, string user, byte[]? jpeg, object schema, CancellationToken ct)
    {
        var body = new
        {
            model, stream = false, think = false, format = schema, keep_alive = "1h", options = new { temperature = 0.2, num_ctx = 8192, num_predict = 1500 },
            messages = new object[] { new { role = "system", content = system }, jpeg is null ? new { role = "user", content = user } : new { role = "user", content = user, images = new[] { Convert.ToBase64String(jpeg) } } }
        };
        try
        {
            using var r = await http.PostAsJsonAsync("api/chat", body, ct);
            if (r.StatusCode == HttpStatusCode.NotFound) throw new AppException(503, "ai_not_ready", $"Máy chủ chưa tải mô hình AI. Chạy lệnh: ollama pull {model}");
            if (!r.IsSuccessStatusCode) { log.LogWarning("Ollama trả {Status}: {Body}", (int)r.StatusCode, await r.Content.ReadAsStringAsync(ct)); throw new AppException(503, "ai_failed", "AI đang gặp lỗi. Hãy thử lại."); }
            return (await r.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("message").GetProperty("content").GetString() ?? "";
        }
        catch (HttpRequestException) { throw new AppException(503, "ai_not_ready", "Chưa bật Ollama trên máy chủ. Mở Ollama rồi thử lại."); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw new AppException(503, "ai_slow", "AI trả lời quá lâu. Hãy thử lại."); }
    }
}

public class AssistantService(AppDb db, Access access, DishService dishes, IAssistantModel ai)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    record Reply(string? Message, int? People, decimal? Budget, List<string>? Avoid, List<string>? Seen, List<ReplyDish>? Dishes);
    record ReplyDish(string? Name, string? HowTo, List<ReplyItem>? Items);
    record ReplyItem(string? Name, decimal Quantity);
    public record Look(string? What, string? Item, int? Count, string? Condition, bool Damaged);

    static T Parse<T>(string s)
    {
        try { return JsonSerializer.Deserialize<T>(s, Json) ?? throw new JsonException(); }
        catch (JsonException) { throw new AppException(503, "ai_failed", "AI trả lời không rõ. Hãy hỏi lại."); }
    }
    static string Cut(string? s, int n) => (s = (s ?? "").Trim()).Length > n ? s[..n] : s;

    /// <summary>Đọc được ảnh mới gửi cho AI, và thu nhỏ để trả lời nhanh.</summary>
    static byte[]? Shrink(byte[]? image)
    {
        if (image is null) return null;
        using var codec = SKCodec.Create(new MemoryStream(image));
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > 40_000_000) throw AppException.Invalid("bad_image", "Ảnh không đọc được hoặc quá lớn.");
        using var src = SKBitmap.Decode(codec) ?? throw AppException.Invalid("bad_image", "Ảnh không đọc được.");
        var k = Math.Min(1f, 896f / Math.Max(src.Width, src.Height));
        using var small = src.Resize(new SKImageInfo(Math.Max(1, (int)(src.Width * k)), Math.Max(1, (int)(src.Height * k))), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var data = small.Encode(SKEncodedImageFormat.Jpeg, 88);
        return data.ToArray();
    }

    /// <summary>Khách nói tự do, gửi ảnh, hoặc cả hai: ảnh món muốn nấu, ảnh tủ lạnh, tờ giấy đi chợ.</summary>
    public async Task<AssistantReplyDto> Ask(Guid marketId, Guid? stallId, string? text, byte[]? image, Guid[] have, CancellationToken ct)
    {
        await access.RequireUser();
        text = (text ?? "").Trim();
        if (text.Length == 0 && image is null) throw AppException.Invalid("empty", "Hãy nói bạn muốn gì hoặc gửi một tấm ảnh.");
        if (text.Length > 500) throw AppException.Invalid("too_long", "Câu hỏi dài quá 500 chữ.");
        var jpeg = Shrink(image);
        var goods = await dishes.Load(marketId, stallId, have);
        var selling = goods.Selling.ToList();
        if (selling.Count == 0) throw AppException.Conflict("nothing_on_sale", "Chợ chưa có quầy nào đang mở bán.");

        var system = $$"""
            Bạn là người tư vấn đi chợ ở Việt Nam. Trả lời bằng tiếng Việt, ngắn gọn, lịch sự, xưng "em".
            Nhiệm vụ: từ lời khách và ảnh (nếu có), đề xuất một bữa ăn từ 1 đến 3 món quen thuộc của người Việt.
            Quy tắc:
            - items chỉ dùng nguyên liệu trong danh sách đang bán, đúng tên, quantity là tổng lượng cần mua cho đủ số người, theo đúng đơn vị ghi trong danh sách.
            - Không đưa gia vị nhà nào cũng có (muối, đường, nước mắm, dầu ăn) và gạo vào items, trừ khi khách hỏi.
            - Lượng vừa phải: mỗi người khoảng 0.1 đến 0.15 kg thịt cá, 0.1 đến 0.15 kg rau củ mỗi món.
            - avoid: mọi nguyên liệu trong danh sách mà khách dị ứng, kiêng hoặc không ăn được. Khách không ăn cay hoặc có trẻ nhỏ thì avoid có Ớt. Không món nào được chứa thứ trong avoid.
            - people: số người ăn, khách không nói thì 4. budget: số tiền khách nói, tính bằng đồng (200 nghìn = 200000), không nói thì null.
            - seen: những thứ nhìn thấy trong ảnh; không có ảnh thì để trống. Ảnh là món đã nấu thì đề xuất đúng món đó. Ảnh là nguyên liệu khách đang có thì nấu món dùng chúng.
            - howTo: cách nấu trong một hai câu. message: một hai câu nói với khách, không nhắc giá tiền.
            - Khách hỏi chuyện không liên quan nấu ăn, đi chợ thì dishes để trống và message nói mình chỉ giúp chọn món.
            Đang bán hôm nay (tên, đơn vị, giá):
            {{string.Join("\n", selling.Select(c => $"{c.Name}, {c.Unit.Name()}, {c.Price:0}"))}}
            """;
        var names = selling.Select(c => c.Name).ToArray();
        var item = new { type = "object", properties = new { name = new { type = "string", @enum = names }, quantity = new { type = "number" } }, required = new[] { "name", "quantity" } };
        var schema = new
        {
            type = "object",
            properties = new
            {
                seen = new { type = "array", items = new { type = "string" }, maxItems = 12 },
                people = new { type = "integer" }, budget = new { type = new[] { "integer", "null" } },
                avoid = new { type = "array", items = new { type = "string", @enum = names } },
                dishes = new { type = "array", maxItems = 3, items = new { type = "object", properties = new { name = new { type = "string" }, howTo = new { type = "string" }, items = new { type = "array", maxItems = 8, items = item } }, required = new[] { "name", "howTo", "items" } } },
                message = new { type = "string" }
            },
            required = new[] { "seen", "people", "budget", "avoid", "dishes", "message" }
        };
        var bought = goods.InBill.ToList();
        var user = (text.Length > 0 ? text : "Khách chỉ gửi ảnh, không nói gì. Hãy đề xuất theo ảnh.") + (bought.Count > 0 ? $"\n(Khách đã mua: {string.Join(", ", bought)}. Ưu tiên món dùng các thứ này.)" : "");
        var r = Parse<Reply>(await ai.Ask(system, user, jpeg, schema, ct));

        // Từ đây không tin AI: tự lọc món phải tránh, tự tính tiền.
        var people = Math.Clamp(r.People ?? 4, 1, 50);
        var budget = r.Budget is > 0 and <= 1_000_000_000 ? decimal.Truncate(r.Budget.Value) : (decimal?)null;
        var avoid = (r.Avoid ?? []).Where(names.Contains).Distinct().ToList();
        var list = new List<DishDto>(); var over = new List<string>(); decimal total = 0;
        foreach (var d in (r.Dishes ?? []).Take(3))
        {
            var items = (d.Items ?? []).Where(i => i.Name is not null && names.Contains(i.Name) && i.Quantity > 0).DistinctBy(i => i.Name).Take(8).Select(i => goods.Item(i.Name!, i.Quantity, people)).ToList();
            if (string.IsNullOrWhiteSpace(d.Name) || items.Count == 0 || items.Any(i => avoid.Contains(i.Name))) continue;
            decimal? cost = items.All(i => i.Cost is not null) ? items.Sum(i => i.Cost) : null;
            if (budget is not null && (cost is null || total + cost > budget)) { over.Add(Cut(d.Name, 100)); continue; }
            total += cost ?? 0;
            list.Add(new(Cut(d.Name, 100), Cut(d.HowTo, 500), people, cost, items.Count(i => i.InBill), items));
        }
        var note = over.Count > 0 ? $"Đã bỏ {string.Join(", ", over)} vì vượt số tiền khách đưa." : null;
        return new(Cut(r.Message, 500), people, budget, avoid, (r.Seen ?? []).Select(s => Cut(s, 60)).Where(s => s != "").Take(12).ToList(), list, list.All(d => d.Cost is not null) ? total : null, note);
    }

    const string Unknown = "không có trong danh sách";

    /// <summary>Nhìn hàng trên cân: là món nào, mấy cái, có dập héo không. Không cần dạy trước.</summary>
    public async Task<PhotoAnalysisDto> Analyze(Guid stallId, byte[] image, CancellationToken ct)
    {
        await access.RequireMember(stallId);
        var products = await db.StallProducts.AsNoTracking().Where(p => p.StallId == stallId && p.IsActive).OrderBy(p => p.Name).Select(p => new { p.Id, p.Name, Aliases = p.CatalogProduct == null ? "" : p.CatalogProduct.Aliases }).ToListAsync(ct);
        if (products.Count == 0) throw AppException.Conflict("no_products", "Quầy chưa có món nào.");
        var r = await See(ai, products.Select(p => (p.Name, p.Aliases)).ToList(), image, ct);
        var p = products.FirstOrDefault(x => x.Name == r.Item);
        return new(p?.Id, p?.Name ?? Cut(r.What, 60), r.Count is > 0 and < 1000 ? r.Count : null, Cut(r.Condition, 300), r.Damaged);
    }

    /// <summary>Phần hỏi AI, tách riêng để bộ đo AI dùng đúng câu hỏi này.</summary>
    public static async Task<Look> See(IAssistantModel ai, List<(string Name, string Aliases)> products, byte[] image, CancellationToken ct)
    {
        var jpeg = Shrink(image);
        var names = products.Select(p => p.Name).Distinct().ToArray();
        var system = $"""
            Bạn nhìn ảnh chụp hàng đặt trên cân ở chợ Việt Nam.
            - what: tên thường gọi của thứ trong ảnh, gọi theo điều nhìn thấy, chưa cần xem danh sách. Ví dụ: cà tím, đu đủ xanh.
            - item: tên trong danh sách món của quầy nếu what đúng là món đó. Quầy không bán đúng món đó thì chọn "{Unknown}", dù có món trông gần giống.
            - count: đếm số trái, củ, con nhìn thấy rõ; không đếm được (rau lá, thịt cắt, chất đống) thì null.
            - damaged: true khi thấy rõ vết dập, thối, héo úa hoặc mốc.
            - condition: một câu ngắn tiếng Việt tả vẻ ngoài: màu, chín hay sống, có dập héo không. Chỉ tả điều nhìn thấy, không kết luận an toàn thực phẩm.
            Danh sách món: {string.Join("; ", products.Select(p => p.Aliases == "" ? p.Name : $"{p.Name} ({p.Aliases})"))}
            """;
        var schema = new
        {
            type = "object",
            properties = new { condition = new { type = "string" }, what = new { type = "string" }, item = new { type = "string", @enum = names.Append(Unknown).ToArray() }, count = new { type = new[] { "integer", "null" } }, damaged = new { type = "boolean" } },
            required = new[] { "condition", "what", "item", "count", "damaged" }
        };
        return Parse<Look>(await ai.Ask(system, "Hãy xem ảnh này.", jpeg, schema, ct));
    }
}
