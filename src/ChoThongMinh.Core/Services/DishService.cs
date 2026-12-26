using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

/// <summary>Gợi ý món nấu từ hàng đang bán thật trong chợ, kèm lượng mua và tiền theo giá hôm nay.</summary>
public class DishService(AppDb db, ProductService products)
{
    // Lượng cho 4 người, theo đơn vị của danh mục chuẩn. Tên | cách nấu | nguyên liệu:lượng
    static readonly (string Name, string HowTo, (string Name, decimal Qty)[] Items)[] Recipes = new[]
    {
        "Canh chua cá lóc|Nấu cá với cà chua, nêm chua ngọt, cho rau vào sau cùng.|Cá lóc:0.8;Cà chua:0.3;Hành lá:1;Ớt:0.02;Tỏi:0.02",
        "Cá điêu hồng sốt cà|Chiên cá vàng hai mặt, rưới sốt cà chua và tỏi phi.|Cá điêu hồng:1;Cà chua:0.4;Hành lá:1;Tỏi:0.03",
        "Cá basa kho tiêu|Ướp cá với nước mắm, đường, kho lửa nhỏ đến khi sệt.|Cá basa:0.8;Hành lá:1;Tỏi:0.03;Ớt:0.02",
        "Thịt ba chỉ kho trứng|Thắng đường, kho thịt mềm rồi cho trứng luộc vào.|Thịt ba chỉ:0.6;Trứng vịt:6;Tỏi:0.03;Ớt:0.02",
        "Đậu hũ nhồi thịt sốt cà|Nhồi thịt bằm vào đậu hũ, chiên sơ, om với cà chua.|Đậu hũ:6;Thịt nạc vai:0.3;Cà chua:0.4;Hành lá:1",
        "Thịt bò xào cà chua hành tây|Xào bò nhanh trên lửa lớn, để riêng, xào rau rồi trộn lại.|Thịt bò:0.4;Cà chua:0.3;Hành tây:0.3;Tỏi:0.03",
        "Canh sườn khoai tây cà rốt|Hầm sườn mềm rồi cho khoai tây, cà rốt vào nấu chín.|Sườn non:0.5;Khoai tây:0.4;Cà rốt:0.3;Hành lá:1",
        "Khổ qua xào trứng|Xào khổ qua chín tới, đổ trứng vào đảo đều.|Khổ qua:0.5;Trứng gà:4;Tỏi:0.02;Hành lá:1",
        "Canh khổ qua nhồi thịt|Nhồi thịt bằm vào khổ qua, hầm mềm.|Khổ qua:0.8;Thịt nạc vai:0.3;Hành lá:1",
        "Rau muống xào tỏi|Phi thơm tỏi, xào rau lửa lớn.|Rau muống:2;Tỏi:0.04",
        "Gà kho gừng|Ướp gà với gừng, kho lửa vừa đến khi thấm.|Gà ta:1;Gừng:0.06;Tỏi:0.03;Ớt:0.02",
        "Tôm rim thịt ba chỉ|Rim thịt ra mỡ rồi cho tôm vào rim mặn ngọt.|Tôm thẻ:0.4;Thịt ba chỉ:0.3;Tỏi:0.03;Hành lá:1",
        "Canh bí đỏ thịt bằm|Nấu thịt bằm trước, cho bí vào nấu mềm.|Bí đỏ:0.7;Thịt nạc vai:0.2;Hành lá:1",
        "Canh cải ngọt thịt bằm|Nấu thịt bằm sôi, cho cải vào vừa chín tới.|Cải ngọt:0.5;Thịt nạc vai:0.2;Gừng:0.02",
        "Mực xào dưa leo cà chua|Xào mực nhanh, cho dưa leo và cà chua vào đảo đều.|Mực:0.5;Dưa leo:0.3;Cà chua:0.2;Hành tây:0.2;Tỏi:0.03",
        "Bắp cải luộc chấm trứng|Luộc bắp cải, dầm trứng luộc với nước mắm.|Bắp cải:0.7;Trứng vịt:2;Ớt:0.01",
        "Trứng chiên cà chua|Xào cà chua mềm, đổ trứng vào chiên.|Trứng gà:4;Cà chua:0.3;Hành lá:1",
    }.Select(r => r.Split('|')).Select(r => (r[0], r[1], r[2].Split(';').Select(i => i.Split(':')).Select(i => (i[0], decimal.Parse(i[1], System.Globalization.CultureInfo.InvariantCulture))).ToArray())).ToArray();
    public static IEnumerable<string> IngredientNames => Recipes.SelectMany(r => r.Items.Select(i => i.Name)).Distinct();

    /// <summary>have: mã sản phẩm của các món đang có trong hóa đơn. stallId: ưu tiên hàng của quầy này.</summary>
    public async Task<List<DishDto>> Suggest(Guid marketId, Guid? stallId, int people, decimal? budget, Guid[] have)
    {
        if (people is < 1 or > 50) throw AppException.Invalid("bad_people", "Số người từ 1 đến 50.");
        if (budget is < 0) throw AppException.Invalid("bad_budget", "Số tiền không hợp lệ.");
        var names = IngredientNames.ToList();
        var catalog = await db.CatalogProducts.AsNoTracking().Where(c => names.Contains(c.Name)).ToDictionaryAsync(c => c.Name);
        var ids = catalog.Values.Select(c => c.Id).ToList();
        var selling = (await products.InStock(marketId, ids)).GroupBy(p => p.CatalogProductId!.Value).ToDictionary(g => g.Key, g => g.ToList());
        var inBill = have.Length == 0 ? [] : (await db.StallProducts.Where(p => have.Contains(p.Id) && p.CatalogProductId != null).Select(p => p.CatalogProductId!.Value).ToListAsync()).ToHashSet();

        var result = new List<DishDto>();
        foreach (var (name, how, items) in Recipes)
        {
            var list = new List<DishItemDto>();
            foreach (var (item, qty) in items)
            {
                if (!catalog.TryGetValue(item, out var c)) { list.Add(new(item, qty, Unit.Kilogram, false, null, null)); continue; }
                var q = qty * people / 4;
                q = c.DefaultUnit == Unit.Kilogram ? Math.Max(0.01m, Math.Round(q, 2)) : Math.Ceiling(q);
                var p = selling.GetValueOrDefault(c.Id)?.OrderByDescending(x => x.StallId == stallId).ThenByDescending(x => x.Unit == c.DefaultUnit).ThenBy(x => x.Price).First();
                list.Add(new(item, q, c.DefaultUnit, inBill.Contains(c.Id), p, p is not null && p.Unit == c.DefaultUnit ? SaleMath.Amount(q, p.Price) : null));
            }
            // Món có nguyên liệu không ai bán thì bỏ, trừ khi khách đã có một phần trong hóa đơn.
            var got = list.Count(i => i.InBill);
            if (got == 0 && list.Any(i => i.Product is null)) continue;
            result.Add(new(name, how, people, list.All(i => i.Cost is not null) ? list.Sum(i => i.Cost) : null, got, list));
        }
        return result.Where(d => budget is null || d.Cost is { } c && c <= budget)
            // Nguyên liệu chính đứng đầu danh sách; khách đang mua nó thì gợi ý trước.
            .OrderByDescending(d => d.Items[0].InBill).ThenByDescending(d => (double)d.Have / d.Items.Count).ThenBy(d => d.Items.Count(i => i.Product is null)).ThenBy(d => d.Cost ?? decimal.MaxValue).Take(12).ToList();
    }
}
