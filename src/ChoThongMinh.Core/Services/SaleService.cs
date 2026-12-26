using System.Text;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace ChoThongMinh.Core.Services;

/// <summary>Hóa đơn lập tại cân. Chỉ người của quầy xem được.</summary>
public class SaleService(AppDb db, Access access, StockService stock)
{
    static readonly System.Linq.Expressions.Expression<Func<Sale, SaleDto>> ToDto = s => new SaleDto(s.Id, s.Number, s.CreatedAt, s.Payment, s.Status, s.Total, s.CreatedBy.FullName,
        s.Items.OrderBy(i => i.Position).Select(i => new SaleItemDto(i.StallProductId, i.Name, i.Unit, i.Quantity, i.UnitPrice, i.Amount, i.SeenAs)).ToList());

    public async Task<SaleDto> Create(Guid stallId, CreateSaleRequest r)
    {
        await access.RequireMember(stallId);
        if (r.RequestId == Guid.Empty) throw AppException.Invalid("request_id", "Thiếu mã yêu cầu.");
        if (r.Items.Any(i => i.UnitPrice != decimal.Truncate(i.UnitPrice))) throw AppException.Invalid("bad_price", "Giá phải là số đồng chẵn.");
        if (r.Items.Any(i => i.Quantity != Math.Round(i.Quantity, 3))) throw AppException.Invalid("bad_quantity", "Số lượng tối đa 3 số lẻ.");
        var ids = r.Items.Select(i => i.ProductId).Distinct().ToList();

        await using var tx = await db.Database.BeginTransactionAsync();
        await Lock(stallId, ids);
        if (await db.Sales.AsNoTracking().FirstOrDefaultAsync(s => s.RequestId == r.RequestId) is { } done)
            return done.StallId == stallId ? await Get(done.Id) : throw AppException.Conflict("request_reused", "Mã yêu cầu đã dùng ở quầy khác.");
        var products = await db.StallProducts.AsNoTracking().Where(p => p.StallId == stallId && p.IsActive && ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        if (products.Count != ids.Count) throw AppException.NotFound("một món trong hóa đơn");
        var sale = new Sale
        {
            StallId = stallId, MarketId = products.Values.First().MarketId, RequestId = r.RequestId, Payment = r.Payment, CreatedById = access.UserId,
            Number = (await db.Sales.Where(s => s.StallId == stallId).MaxAsync(s => (int?)s.Number) ?? 0) + 1
        };
        db.Sales.Add(sale);
        var seen = r.Items.Where(i => i.SeenProductId is not null && i.SeenProductId != i.ProductId).Select(i => i.SeenProductId!.Value).Distinct().ToList();
        var seenNames = seen.Count == 0 ? [] : await db.StallProducts.Where(p => p.StallId == stallId && seen.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name);
        var left = products.Values.ToDictionary(p => p.Id, p => p.Quantity);
        foreach (var i in r.Items)
        {
            var p = products[i.ProductId];
            if (p.Unit != Unit.Kilogram && i.Quantity != decimal.Truncate(i.Quantity) && p.Unit != Unit.Liter) throw AppException.Invalid("bad_quantity", $"{p.Name} bán theo {p.Unit.Name()}, số lượng phải chẵn.");
            // Hàng đã nằm trên cân thì vẫn bán được dù sổ kho ghi thiếu; chỉ trừ tới 0.
            var take = p.StockMode == StockMode.Quantity ? Math.Min(i.Quantity, left[p.Id]) : 0;
            if (take > 0) { await stock.Apply(p.Id, new() { Type = StockMovementType.Sale, Quantity = take, Note = $"Hóa đơn {sale.Number}" }); left[p.Id] -= take; }
            sale.Items.Add(new() { SaleId = sale.Id, StallProductId = p.Id, Position = sale.Items.Count, Name = p.Name, Unit = p.Unit, Quantity = i.Quantity, UnitPrice = i.UnitPrice, Amount = SaleMath.Amount(i.Quantity, i.UnitPrice), StockTaken = take, SeenAs = i.SeenProductId is { } sid && sid != p.Id ? seenNames.GetValueOrDefault(sid) : null });
        }
        sale.Total = sale.Items.Sum(i => i.Amount);
        if (r.OrderPartId is { } partId)
        {
            var part = await db.OrderParts.FirstOrDefaultAsync(p => p.Id == partId && p.StallId == stallId) ?? throw AppException.NotFound("đơn hàng");
            if (part.Status is not (OrderPartStatus.New or OrderPartStatus.Packed)) throw AppException.Conflict("order_closed", "Đơn này đã xong hoặc khách đã hủy.");
            // Khách xem đơn thấy đúng những gì đã bán.
            await db.OrderItems.Where(i => i.OrderPartId == partId && i.Packed).ExecuteDeleteAsync();
            db.OrderItems.AddRange(sale.Items.Select(i => new OrderItem { OrderPartId = partId, StallProductId = i.StallProductId, Packed = true, Position = i.Position, Name = i.Name, Unit = i.Unit, Quantity = i.Quantity, UnitPrice = i.UnitPrice, Amount = i.Amount }));
            part.Status = OrderPartStatus.Paid; part.Total = sale.Total; part.SaleId = sale.Id;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await Get(sale.Id);
    }

    /// <summary>Khóa mọi dòng cần dùng trước khi đọc, để số đọc được luôn là số mới nhất.</summary>
    async Task Lock(Guid stallId, List<Guid> products)
    {
        await db.Stalls.Where(s => s.Id == stallId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsOpen, x => x.IsOpen));
        await db.StallProducts.Where(p => p.StallId == stallId && products.Contains(p.Id)).ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, DateTime.UtcNow));
    }

    Task<SaleDto> Get(Guid id) => db.Sales.AsNoTracking().Where(s => s.Id == id).Select(ToDto).FirstAsync();

    public async Task<Page<SaleDto>> List(Guid stallId, DateTimeOffset? from, DateTimeOffset? to, int page, int size)
    {
        await access.RequireMember(stallId);
        DateTime a = (from ?? DateTimeOffset.UnixEpoch).UtcDateTime, b = (to ?? DateTimeOffset.UtcNow.AddDays(1)).UtcDateTime;
        return await db.Sales.AsNoTracking().Where(s => s.StallId == stallId && s.CreatedAt >= a && s.CreatedAt < b).OrderByDescending(s => s.Number).Select(ToDto).ToPage(page, size);
    }

    public async Task<SaleDto> Cancel(Guid stallId, Guid saleId)
    {
        await access.RequireMember(stallId);
        var ids = await db.SaleItems.Where(i => i.SaleId == saleId && i.Sale.StallId == stallId).Select(i => i.StallProductId).Distinct().ToListAsync();
        if (ids.Count == 0) throw AppException.NotFound("hóa đơn");
        await using var tx = await db.Database.BeginTransactionAsync();
        await Lock(stallId, ids);
        var sale = await db.Sales.Include(s => s.Items).ThenInclude(i => i.StallProduct).FirstAsync(s => s.Id == saleId);
        if (sale.Status == SaleStatus.Cancelled) return await Get(saleId);
        foreach (var i in sale.Items.Where(i => i.StockTaken > 0 && i.StallProduct.StockMode == StockMode.Quantity))
            await stock.Apply(i.StallProductId, new() { Type = StockMovementType.Return, Quantity = i.StockTaken, Note = $"Hủy hóa đơn {sale.Number}" });
        sale.Status = SaleStatus.Cancelled;
        // Hủy hóa đơn của đơn đặt thì đơn quay về đã cân, chờ trả tiền.
        if (await db.OrderParts.FirstOrDefaultAsync(p => p.SaleId == saleId) is { } part) { part.Status = OrderPartStatus.Packed; part.SaleId = null; }
        access.Audit("sale.cancel", saleId, $"Hóa đơn {sale.Number}", sale.MarketId);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await Get(saleId);
    }

    public async Task<PaymentQrDto> Qr(Guid stallId, decimal amount)
    {
        await access.RequireMember(stallId);
        if (amount < 1 || amount > 1_000_000_000 || amount != decimal.Truncate(amount)) throw AppException.Invalid("bad_amount", "Số tiền không hợp lệ.");
        var s = await db.Stalls.AsNoTracking().FirstAsync(x => x.Id == stallId);
        return BuildQr(s, amount, "");
    }

    public PaymentQrDto BuildQr(Stall s, decimal amount, string prefix)
    {
        if (s.BankAccount == "" || VietQr.Bank(s.BankCode) is not { } bank) throw AppException.Conflict("no_bank", "Quầy chưa có tài khoản nhận tiền đúng. Chủ quầy vào Thông tin quầy để nhập.");
        var note = prefix + "QUAY " + new string(Texts.Searchable(s.Code).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        if (note.Length > 25) note = note[..25]; // giới hạn của nhiều ngân hàng
        var payload = VietQr.Payload(bank.Bin, s.BankAccount, amount, note);
        using var data = QRCodeGenerator.GenerateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var m = data.ModuleMatrix; var path = new StringBuilder();
        for (var y = 0; y < m.Count; y++) for (var x = 0; x < m.Count; x++) if (m[y][x]) path.Append($"M{x} {y}h1v1h-1z");
        var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {m.Count} {m.Count}\" shape-rendering=\"crispEdges\" role=\"img\" aria-label=\"Mã QR chuyển khoản\"><rect width=\"100%\" height=\"100%\" fill=\"#fff\"/><path d=\"{path}\"/></svg>";
        return new(payload, svg, bank.Name, s.BankAccount, s.BankAccountName, amount, note);
    }
}
