using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

/// <summary>Gợi ý giảm giá hàng tươi cuối ngày. Chỉ gợi ý; giá đổi khi người bán bấm.</summary>
public class MarkdownService(AppDb db, Access access)
{
    const int LookBack = 14, MinDays = 3;

    public async Task<MarkdownListDto> Suggest(Guid stallId, int offset, DateTime? at = null)
    {
        await access.RequireMember(stallId);
        if (Math.Abs(offset) > 14 * 60) throw AppException.Invalid("bad_offset", "Múi giờ không đúng.");
        var now = (at ?? DateTime.UtcNow).AddMinutes(offset); var from = now.Date.AddDays(-LookBack).AddMinutes(-offset); var today = now.Date.AddMinutes(-offset);
        var days = (await db.Sales.Where(s => s.StallId == stallId && s.Status == SaleStatus.Completed && s.CreatedAt >= from && s.CreatedAt < today).Select(s => s.CreatedAt).ToListAsync())
            .Select(t => t.AddMinutes(offset).Date).Distinct().Count();
        var sold = (await db.SaleItems.Where(i => i.Sale.StallId == stallId && i.Sale.Status == SaleStatus.Completed && i.Sale.CreatedAt >= from && i.Sale.CreatedAt < today).Select(i => new { i.StallProductId, i.Sale.CreatedAt, i.Quantity }).ToListAsync())
            .Where(i => i.CreatedAt.AddMinutes(offset).TimeOfDay >= now.TimeOfDay).GroupBy(i => i.StallProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var products = await db.StallProducts.AsNoTracking().Where(p => p.StallId == stallId && p.IsActive && p.Fresh && p.Availability != Availability.OutOfStock).OrderBy(p => p.Name).ToListAsync();
        var owner = await access.IsOwner(stallId); var list = new List<MarkdownDto>();
        foreach (var p in products.Where(p => p.PriceBefore is null || p.PriceBeforeAt < today))
        {
            var tracked = p.StockMode == StockMode.Quantity && p.Quantity > 0;
            decimal? expected = tracked && days >= MinDays ? Math.Round(sold.GetValueOrDefault(p.Id) / days, 3) : null;
            var damaged = p.DamagedAt >= today;
            var price = Price(p.Price, expected is { } e ? (p.Quantity - e) / p.Quantity : 0, damaged);
            if (price < p.Price) list.Add(new(p.Id, p.Name, p.Unit, p.Price, price, tracked ? p.Quantity : null, expected, damaged, owner && price < p.CostPrice));
        }
        return new(days, list);
    }

    /// <summary>
    /// left: phần hàng dự kiến còn dư, từ 0 đến 1. Dư từ 1/4 thì giảm 10%, từ 60% thì giảm 20%; dập héo giảm thêm 10%.
    /// Các mức này là quy tắc đặt trước, chưa học từ dữ liệu bán.
    /// </summary>
    public static decimal Price(decimal price, decimal left, bool damaged)
    {
        var off = (left >= 0.6m ? 20 : left >= 0.25m ? 10 : 0) + (damaged ? 10 : 0);
        var step = price >= 10_000 ? 500 : 100;
        return off == 0 ? price : Math.Max(0, Math.Floor(price * (100 - off) / 100 / step) * step) is > 0 and var v ? v : price;
    }

    public async Task Apply(Guid stallId, ApplyMarkdownRequest r)
    {
        var p = (await Load(stallId, [r.ProductId]))[0];
        if (r.Price != decimal.Truncate(r.Price)) throw AppException.Invalid("bad_price", "Giá phải là số đồng chẵn.");
        if (r.Price >= p.Price) throw AppException.Conflict("not_lower", $"Giá giảm phải thấp hơn {Texts.Money(p.Price)}.");
        var old = p.PriceBefore ?? p.Price;
        ProductService.ChangePrice(db, access.UserId, p, r.Price); p.Version++;
        (p.PriceBefore, p.PriceBeforeAt) = (old, DateTime.UtcNow);
        await db.SaveChangesAsync();
    }

    public async Task End(Guid stallId, EndMarkdownsRequest r)
    {
        foreach (var p in await Load(stallId, r.ProductIds.Distinct().ToList()))
        {
            if (r.Restore && p.PriceBefore is { } old) { ProductService.ChangePrice(db, access.UserId, p, old); p.Version++; }
            (p.PriceBefore, p.PriceBeforeAt) = (null, null);
        }
        await db.SaveChangesAsync();
    }

    public async Task SetDamaged(Guid stallId, Guid productId, bool damaged) { (await Load(stallId, [productId]))[0].DamagedAt = damaged ? DateTime.UtcNow : null; await db.SaveChangesAsync(); }

    async Task<List<StallProduct>> Load(Guid stallId, List<Guid> ids)
    {
        await access.RequireMember(stallId);
        var list = await db.StallProducts.Where(p => p.StallId == stallId && p.IsActive && ids.Contains(p.Id)).ToListAsync();
        return list.Count == ids.Count ? list : throw AppException.NotFound("món hàng");
    }
}
