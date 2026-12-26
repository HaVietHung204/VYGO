using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

/// <summary>Báo cáo bán hàng. Chỉ chủ quầy xem được vì có giá vốn và lãi.</summary>
public class ReportService(AppDb db, Access access)
{
    /// <summary>from, to là ngày theo giờ địa phương, tính cả hai đầu. offset: số phút lệch so với UTC, Việt Nam là 420.</summary>
    public async Task<ReportDto> Get(Guid stallId, DateOnly from, DateOnly to, int offset)
    {
        await access.RequireOwner(stallId);
        var days = to.DayNumber - from.DayNumber + 1;
        if (days is < 1 or > 366 || from.Year is < 2000 or > 2200 || Math.Abs(offset) > 14 * 60) throw AppException.Invalid("bad_range", "Khoảng thời gian tối đa là 366 ngày.");
        DateTime Utc(DateOnly d) => DateTime.SpecifyKind(d.ToDateTime(TimeOnly.MinValue).AddMinutes(-offset), DateTimeKind.Utc);
        DateTime a = Utc(from), b = Utc(to.AddDays(1)), before = Utc(from.AddDays(-days));

        var all = db.Sales.AsNoTracking().Where(s => s.StallId == stallId && s.CreatedAt >= a && s.CreatedAt < b);
        var done = await all.Where(s => s.Status == SaleStatus.Completed).Select(s => new { s.CreatedAt, s.Total, s.Payment }).ToListAsync();
        var byDay = done.GroupBy(s => DateOnly.FromDateTime(s.CreatedAt.AddMinutes(offset))).ToDictionary(g => g.Key, g => (Sum: g.Sum(s => s.Total), Count: g.Count()));
        var items = db.SaleItems.AsNoTracking().Where(i => i.Sale.StallId == stallId && i.Sale.Status == SaleStatus.Completed && i.Sale.CreatedAt >= a && i.Sale.CreatedAt < b);
        var rows = await items.GroupBy(i => new { i.StallProductId, i.Unit, HasCost = i.UnitCost != null })
            .Select(g => new { g.Key.StallProductId, g.Key.Unit, g.Key.HasCost, Name = g.Max(i => i.Name)!, Quantity = g.Sum(i => i.Quantity), Revenue = g.Sum(i => i.Amount), Cost = g.Sum(i => i.Quantity * (i.UnitCost ?? 0)) }).ToListAsync();
        var products = rows.GroupBy(r => (r.StallProductId, r.Unit)).Select(g => new ReportProductDto(g.Key.StallProductId, g.First().Name, g.Key.Unit, g.Sum(r => r.Quantity), g.Sum(r => r.Revenue),
            // Có phần chưa biết giá vốn thì không báo lãi của món, tránh con số nửa vời.
            g.All(r => r.HasCost) ? Math.Round(g.Sum(r => r.Revenue - r.Cost), 0, MidpointRounding.AwayFromZero) : null)).OrderByDescending(p => p.Revenue).ThenBy(p => p.Name).ToList();
        var known = rows.Where(r => r.HasCost).ToList();
        var waste = await db.StockMovements.AsNoTracking().Where(m => m.Type == StockMovementType.Waste && m.CreatedAt >= a && m.CreatedAt < b)
            .Join(db.StallProducts.Where(p => p.StallId == stallId), m => m.StallProductId, p => p.Id, (m, p) => new { p.Id, p.Name, p.Unit, p.CostPrice, m.Change }).ToListAsync();

        return new(done.Sum(s => s.Total), await db.Sales.Where(s => s.StallId == stallId && s.Status == SaleStatus.Completed && s.CreatedAt >= before && s.CreatedAt < a).SumAsync(s => (decimal?)s.Total) ?? 0,
            done.Count, done.Where(s => s.Payment == PaymentMethod.Cash).Sum(s => s.Total), done.Where(s => s.Payment == PaymentMethod.Transfer).Sum(s => s.Total),
            Math.Round(known.Sum(r => r.Revenue - r.Cost), 0, MidpointRounding.AwayFromZero), rows.Where(r => !r.HasCost).Sum(r => r.Revenue),
            await all.CountAsync(s => s.Status == SaleStatus.Cancelled), await items.CountAsync(i => i.SeenAs != null),
            Enumerable.Range(0, days).Select(i => from.AddDays(i)).Select(d => byDay.TryGetValue(d, out var v) ? new ReportDayDto(d, v.Sum, v.Count) : new(d, 0, 0)).ToList(), products,
            waste.GroupBy(w => w.Id).Select(g => { var q = -g.Sum(w => w.Change); var f = g.First(); return new ReportWasteDto(g.Key, f.Name, f.Unit, q, f.CostPrice is { } c ? SaleMath.Amount(q, c) : null); }).OrderByDescending(w => w.Cost ?? 0).ToList());
    }
}
