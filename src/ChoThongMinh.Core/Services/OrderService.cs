using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

/// <summary>Đơn gộp nhiều quầy. Mỗi quầy cân, sửa và thu tiền phần của mình.</summary>
public class OrderService(AppDb db, Access access, SaleService sales)
{
    static OrderLineDto Line(OrderItem i) => new(i.StallProductId, i.Name, i.Unit, i.Quantity, i.UnitPrice, i.Amount);
    static OrderPartDto Part(OrderPart p) => new(p.Id, p.StallId, p.Stall.Code, p.Stall.Name, p.Status, p.Reason, p.Total,
        p.Items.Where(i => !i.Packed).OrderBy(i => i.Position).Select(Line).ToList(), p.Items.Where(i => i.Packed).OrderBy(i => i.Position).Select(Line).ToList());
    static OrderDto Dto(Order o) => new(o.Id, o.Number, o.CreatedAt, o.Market.Name, o.Name, o.Note,
        o.Parts.Where(p => p.Status is not (OrderPartStatus.Rejected or OrderPartStatus.Cancelled)).Sum(p => p.Total), o.Parts.OrderBy(p => p.Stall.Code).Select(Part).ToList());

    IQueryable<Order> Full => db.Orders.AsNoTracking().AsSplitQuery().Include(o => o.Market).Include(o => o.Parts).ThenInclude(p => p.Stall).Include(o => o.Parts).ThenInclude(p => p.Items);

    public async Task<OrderDto> Create(CreateOrderRequest r)
    {
        await access.RequireUser();
        if (r.AtStallId is { } at) await access.RequireMember(at);
        if (r.RequestId == Guid.Empty) throw AppException.Invalid("request_id", "Thiếu mã yêu cầu.");
        var want = r.Items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var ids = want.Keys.ToList(); var me = access.UserId;

        await using var tx = await db.Database.BeginTransactionAsync();
        // Khóa chợ để số đơn không trùng.
        if (await db.Markets.Where(m => m.Id == r.MarketId && m.IsActive).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, m => m.IsActive)) == 0 && !await db.Markets.AnyAsync(m => m.Id == r.MarketId && m.IsActive))
            throw AppException.NotFound("chợ");
        if (await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.RequestId == r.RequestId) is { } done)
            return done.CustomerId == me ? await Load(done.Id) : throw AppException.Conflict("request_reused", "Mã yêu cầu đã được dùng.");
        // Chặn đặt phá: đơn chưa quầy nào làm không được dồn quá nhiều.
        if (await db.Orders.CountAsync(o => o.CustomerId == me && o.Parts.Any(p => p.Status == OrderPartStatus.New)) >= (r.AtStallId is null ? 10 : 200))
            throw AppException.Conflict("too_many_orders", "Bạn có quá nhiều đơn đang chờ. Hãy hủy bớt đơn cũ.");
        var products = await db.StallProducts.AsNoTracking().Include(p => p.Stall).Where(p => p.MarketId == r.MarketId && ids.Contains(p.Id)).ToListAsync();
        if (products.Count != ids.Count) throw AppException.NotFound("một món trong giỏ");
        foreach (var p in products)
        {
            if (!p.IsActive || p.Availability == Availability.OutOfStock) throw AppException.Conflict("sold_out", $"{p.Name} ở quầy {p.Stall.Code} đã hết. Hãy bỏ món này khỏi giỏ.");
            if (p.Stall.Status != StallStatus.Active || !p.Stall.IsOpen) throw AppException.Conflict("stall_closed", $"Quầy {p.Stall.Code}, {p.Stall.Name} đang nghỉ. Hãy bỏ món của quầy này khỏi giỏ.");
            CheckQuantity(p, want[p.Id]);
        }
        var order = new Order
        {
            MarketId = r.MarketId, RequestId = r.RequestId, CustomerId = me, AtStallId = r.AtStallId, Name = r.Name.Trim(), Phone = r.Phone.Trim(), Note = r.Note.Trim(),
            Number = (await db.Orders.Where(o => o.MarketId == r.MarketId).MaxAsync(o => (int?)o.Number) ?? 0) + 1
        };
        foreach (var g in products.GroupBy(p => p.StallId))
        {
            var part = new OrderPart { OrderId = order.Id, StallId = g.Key };
            foreach (var p in g.OrderBy(p => ids.IndexOf(p.Id))) part.Items.Add(Item(part, p, want[p.Id], p.Price, false, part.Items.Count));
            part.Total = part.Items.Sum(i => i.Amount); order.Parts.Add(part);
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await Load(order.Id);
    }

    static void CheckQuantity(StallProduct p, decimal q)
    {
        if (q != Math.Round(q, 3)) throw AppException.Invalid("bad_quantity", "Số lượng tối đa 3 số lẻ.");
        if (p.Unit is not (Unit.Kilogram or Unit.Liter) && q != decimal.Truncate(q)) throw AppException.Invalid("bad_quantity", $"{p.Name} bán theo {p.Unit.Name()}, số lượng phải chẵn.");
    }
    static OrderItem Item(OrderPart part, StallProduct p, decimal q, decimal price, bool packed, int position) =>
        new() { OrderPartId = part.Id, StallProductId = p.Id, Packed = packed, Position = position, Name = p.Name, Unit = p.Unit, Quantity = q, UnitPrice = price, Amount = SaleMath.Amount(q, price) };

    async Task<OrderDto> Load(Guid id) => Dto(await Full.FirstAsync(o => o.Id == id));

    // ---- Người đặt ----
    async Task RequireCustomer(Guid id)
    {
        await access.RequireUser(); var me = access.UserId;
        // Đơn của người khác cũng báo không tìm thấy, để không lộ là có đơn đó.
        if (!await db.Orders.AnyAsync(o => o.Id == id && o.CustomerId == me)) throw AppException.NotFound("đơn hàng");
    }
    public async Task<OrderDto> Get(Guid id) { await RequireCustomer(id); return await Load(id); }

    public async Task<Page<OrderDto>> Mine(int page, int size)
    {
        await access.RequireUser(); var me = access.UserId;
        var ids = await db.Orders.Where(o => o.CustomerId == me && o.AtStallId == null).OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).Select(o => o.Id).ToPage(page, size);
        var list = await Full.Where(o => ids.Items.Contains(o.Id)).ToListAsync();
        return new(ids.Items.Select(i => Dto(list.First(o => o.Id == i))).ToList(), ids.Total, ids.PageNumber, ids.PageSize);
    }

    /// <summary>Hủy những phần quầy chưa làm. Phần đã cân thì khách nói trực tiếp với quầy.</summary>
    public async Task<OrderDto> Cancel(Guid id, Guid? partId)
    {
        await RequireCustomer(id);
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var s in await db.OrderParts.Where(p => p.OrderId == id).Select(p => p.StallId).OrderBy(s => s).ToListAsync()) await LockStall(s);
        var parts = await db.OrderParts.AsNoTracking().Where(p => p.OrderId == id && (partId == null || p.Id == partId) && p.Status == OrderPartStatus.New).Select(p => p.Id).ToListAsync();
        if (await db.OrderParts.Where(p => parts.Contains(p.Id) && p.Status == OrderPartStatus.New).ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, OrderPartStatus.Cancelled)) == 0)
            throw AppException.Conflict("cannot_cancel", "Quầy đã cân hàng. Bạn hãy nói trực tiếp với quầy.");
        await tx.CommitAsync();
        return await Load(id);
    }

    public async Task<PaymentQrDto> Qr(Guid id, Guid partId)
    {
        await RequireCustomer(id);
        var p = await db.OrderParts.AsNoTracking().Include(p => p.Stall).Include(p => p.Order).FirstOrDefaultAsync(p => p.Id == partId && p.OrderId == id) ?? throw AppException.NotFound("phần đơn hàng");
        if (p.Status != OrderPartStatus.Packed) throw AppException.Conflict("not_packed", "Quầy cân xong mới biết số tiền cần trả.");
        return sales.BuildQr(p.Stall, p.Total, $"DON {p.Order.Number} ");
    }

    // ---- Quầy ----
    public async Task<List<StallOrderDto>> OfStall(Guid stallId)
    {
        await access.RequireMember(stallId);
        var list = await db.OrderParts.AsNoTracking().Include(p => p.Order).Include(p => p.Stall).Include(p => p.Items)
            .Where(p => p.StallId == stallId && (p.Status == OrderPartStatus.New || p.Status == OrderPartStatus.Packed)).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).Take(200).ToListAsync();
        return list.Select(p => new StallOrderDto(p.Order.Number, p.Order.CreatedAt, p.Order.Name, p.Order.Phone, p.Order.Note, Part(p))).ToList();
    }

    public Task Pack(Guid stallId, Guid partId, PackOrderRequest r) => Change(stallId, partId, async part =>
    {
        var ids = r.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.StallProducts.AsNoTracking().Where(p => p.StallId == stallId && p.IsActive && ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        if (products.Count != ids.Count) throw AppException.NotFound("một món trong đơn");
        var lines = new List<OrderItem>();
        foreach (var i in r.Items)
        {
            if (i.UnitPrice != decimal.Truncate(i.UnitPrice)) throw AppException.Invalid("bad_price", "Giá phải là số đồng chẵn.");
            CheckQuantity(products[i.ProductId], i.Quantity);
            lines.Add(Item(part, products[i.ProductId], i.Quantity, i.UnitPrice, true, lines.Count));
        }
        await db.OrderItems.Where(i => i.OrderPartId == partId && i.Packed).ExecuteDeleteAsync();
        db.OrderItems.AddRange(lines);
        part.Status = OrderPartStatus.Packed; part.Total = lines.Sum(i => i.Amount);
    });

    public Task Reject(Guid stallId, Guid partId, string reason) => Change(stallId, partId, part => { part.Status = OrderPartStatus.Rejected; part.Reason = reason.Trim(); return Task.CompletedTask; });

    async Task Change(Guid stallId, Guid partId, Func<OrderPart, Task> work)
    {
        await access.RequireMember(stallId);
        await using var tx = await db.Database.BeginTransactionAsync();
        await LockStall(stallId);
        var part = await db.OrderParts.FirstOrDefaultAsync(p => p.Id == partId && p.StallId == stallId) ?? throw AppException.NotFound("đơn hàng");
        if (part.Status is not (OrderPartStatus.New or OrderPartStatus.Packed)) throw AppException.Conflict("order_closed", "Đơn này đã xong hoặc khách đã hủy.");
        await work(part);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    /// <summary>Mọi thay đổi phần đơn và hóa đơn của một quầy đều khóa dòng này trước, nên không chen ngang nhau.</summary>
    Task LockStall(Guid id) => db.Stalls.Where(s => s.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsOpen, x => x.IsOpen));
}
