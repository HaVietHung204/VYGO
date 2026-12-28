using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

/// <summary>Danh mục chuẩn ban đầu và chợ mẫu để thử. Giá mẫu chỉ là số minh họa.</summary>
public class SampleData(AppDb db)
{
    // tên | tên gọi khác | đơn vị | giá minh họa
    static readonly (string Category, string Items)[] Data =
    [
        ("Rau, củ, quả", "Cà chua|tomato|1|25000;Rau muống||3|10000;Cải ngọt|cải xanh|1|18000;Bắp cải|cải bắp|1|15000;Dưa leo|dưa chuột|1|18000;Cà rốt||1|20000;Khoai tây||1|25000;Hành tây||1|22000;Hành lá||3|5000;Bí đỏ|bí ngô|1|18000;Khổ qua|mướp đắng|1|25000;Ớt||1|50000;Chanh||1|25000;Tỏi||1|60000;Gừng||1|40000"),
        ("Trái cây", "Chuối||1|20000;Cam||1|35000;Xoài||1|40000;Dưa hấu||1|18000;Thanh long||1|25000"),
        ("Thịt", "Thịt ba chỉ|ba rọi|1|140000;Thịt nạc vai||1|130000;Sườn non|sườn heo|1|170000;Thịt bò||1|260000;Gà ta|thịt gà|1|130000"),
        ("Cá, hải sản", "Cá lóc|cá quả|1|110000;Cá điêu hồng|cá diêu hồng|1|70000;Cá basa||1|60000;Tôm sú||1|250000;Tôm thẻ||1|180000;Mực||1|220000"),
        ("Trứng, đậu", "Trứng gà|hột gà|2|3500;Trứng vịt|hột vịt|2|4000;Đậu hũ|đậu phụ, tàu hũ|2|4000"),
        ("Đồ khô, gia vị", "Gạo||1|20000;Nước mắm||7|45000;Đường||1|25000;Muối||4|6000;Dầu ăn||7|50000;Bún khô||4|25000"),
    ];

    public static Dictionary<string, decimal> Prices() => Data.SelectMany(d => d.Items.Split(';')).Select(x => x.Split('|')).ToDictionary(x => x[0], x => decimal.Parse(x[3]));

    public async Task SeedCatalog()
    {
        if (await db.Categories.AnyAsync()) return;
        var order = 0;
        foreach (var (cat, items) in Data)
        {
            var c = new Category { Name = cat, SortOrder = ++order, Fresh = order <= 4 };
            db.Categories.Add(c);
            foreach (var i in items.Split(';').Select(x => x.Split('|')))
                db.CatalogProducts.Add(new() { Category = c, CategoryId = c.Id, Name = i[0], Aliases = i[1], SearchText = Texts.Searchable($"{i[0]} {i[1]}"), DefaultUnit = (Unit)int.Parse(i[2]) });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Thêm vào ngữ cảnh, người gọi tự lưu.</summary>
    public async Task AddMarket(User owner)
    {
        var market = new Market { Code = "CHO-MAU", Name = "Chợ mẫu", Address = "Dữ liệu thử" };
        db.Markets.Add(market);
        var catalog = await db.CatalogProducts.Include(p => p.Category).ToListAsync();
        var price = Prices();
        foreach (var (code, name, zone, cats) in new[] { ("A01", "Rau củ Cô Ba", "Khu A", "Rau, củ, quả;Trái cây"), ("B05", "Thịt cá Chú Tư", "Khu B", "Thịt;Cá, hải sản;Trứng, đậu") })
        {
            var s = new Stall { MarketId = market.Id, Market = market, Code = code, Name = name, Zone = zone, Description = "Quầy mẫu", Status = StallStatus.Active, IsOpen = true };
            db.Stalls.Add(s);
            db.UserRoles.Add(new() { UserId = owner.Id, User = owner, Role = Role.StallOwner, StallId = s.Id, MarketId = market.Id });
            foreach (var p in catalog.Where(p => cats.Split(';').Contains(p.Category.Name)))
                db.StallProducts.Add(new() { MarketId = market.Id, StallId = s.Id, CategoryId = p.CategoryId, CatalogProductId = p.Id, Name = p.Name, Fresh = p.Category.Fresh, SearchText = p.SearchText, Unit = p.DefaultUnit, Price = price[p.Name] });
        }
    }
}
