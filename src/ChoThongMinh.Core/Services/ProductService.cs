using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

public interface IFileStore { Task<string> Save(Stream content, string extension, CancellationToken ct); }

public class CatalogService(AppDb db, Access access)
{
    public Task<List<CategoryDto>> Categories() => db.Categories.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).Select(c => new CategoryDto(c.Id, c.Name, c.SortOrder, c.Fresh)).ToListAsync();

    public async Task<CategoryDto> SaveCategory(Guid? id, SaveCategoryRequest r)
    {
        await access.RequireAdmin();
        var c = id is null ? new Category() : await db.Categories.FindAsync(id) ?? throw AppException.NotFound("nhóm hàng");
        if (id is null) db.Categories.Add(c);
        c.Name = r.Name.Trim(); c.SortOrder = r.SortOrder; c.Fresh = r.Fresh;
        await db.SaveChangesAsync();
        return new(c.Id, c.Name, c.SortOrder, c.Fresh);
    }

    public Task<Page<CatalogProductDto>> Products(string? q, Guid? categoryId, int page, int size) =>
        db.CatalogProducts.AsNoTracking().Where(p => categoryId == null || p.CategoryId == categoryId)
            .WhereWords(q, w => p => p.SearchText.Contains(w)).OrderBy(p => p.Name)
            .Select(p => new CatalogProductDto(p.Id, p.CategoryId, p.Category.Name, p.Name, p.Aliases, p.DefaultUnit)).ToPage(page, size);

    public async Task<CatalogProductDto> SaveProduct(Guid? id, SaveCatalogProductRequest r)
    {
        await access.RequireAdmin();
        var cat = await db.Categories.FindAsync(r.CategoryId) ?? throw AppException.Invalid("bad_category", "Hãy chọn nhóm hàng.");
        var p = id is null ? new CatalogProduct() : await db.CatalogProducts.FindAsync(id) ?? throw AppException.NotFound("sản phẩm");
        if (id is null) db.CatalogProducts.Add(p);
        p.CategoryId = cat.Id; p.Name = r.Name.Trim(); p.Aliases = r.Aliases.Trim(); p.DefaultUnit = r.DefaultUnit;
        p.SearchText = Texts.Searchable($"{p.Name} {p.Aliases}");
        await db.SaveChangesAsync();
        return new(p.Id, cat.Id, cat.Name, p.Name, p.Aliases, p.DefaultUnit);
    }
}

public class ProductService(AppDb db, Access access, IFileStore files)
{
    static readonly System.Linq.Expressions.Expression<Func<StallProduct, ProductDto>> ToDto = p =>
        new ProductDto(p.Id, p.StallId, p.Stall.Code, p.Stall.Name, p.CategoryId, p.Category.Name, p.CatalogProductId, p.Name, p.Description, p.Unit, p.Price, p.PriceUpdatedAt, p.Availability, p.ImageUrl);

    IQueryable<StallProduct> Public => db.StallProducts.AsNoTracking().Where(p => p.IsActive && p.Stall.Status == StallStatus.Active && p.Stall.Market.IsActive);

    public Task<Page<ProductDto>> Search(Guid marketId, string? q, Guid? categoryId, bool inStockOnly, int page, int size) =>
        Public.Where(p => p.MarketId == marketId && (categoryId == null || p.CategoryId == categoryId) && (!inStockOnly || p.Availability != Availability.OutOfStock && p.Stall.IsOpen))
            .WhereWords(q, w => p => p.SearchText.Contains(w)).OrderBy(p => p.Name).ThenBy(p => p.Price).ThenBy(p => p.Id).Select(ToDto).ToPage(page, size);

    public Task<List<ProductDto>> OfStall(Guid stallId) => Public.Where(p => p.StallId == stallId).OrderBy(p => p.Name).Select(ToDto).ToListAsync();

    public Task<List<ProductDto>> InStock(Guid marketId) => Public.Where(p => p.MarketId == marketId && p.Stall.IsOpen && p.Availability != Availability.OutOfStock
        && p.CatalogProductId != null).Select(ToDto).ToListAsync();

    // ---- Dành cho quầy ----
    public async Task<List<StallProductDto>> Manage(Guid stallId, bool includeInactive)
    {
        await access.RequireMember(stallId);
        return await Private(db.StallProducts.Where(p => p.StallId == stallId && (includeInactive || p.IsActive)));
    }

    async Task<List<StallProductDto>> Private(IQueryable<StallProduct> q)
    {
        var list = await q.AsNoTracking().Include(p => p.Stall).Include(p => p.Category).OrderBy(p => p.Name).ToListAsync();
        var dto = ToDto.Compile(); var r = new List<StallProductDto>();
        foreach (var p in list) // giá vốn chỉ chủ quầy thấy
            r.Add(new(dto(p), await access.IsOwner(p.StallId) ? p.CostPrice : null, p.StockMode, p.Quantity, p.LowStockThreshold, p.IsActive, p.Version, p.Fresh, p.PriceBefore, p.PriceBeforeAt));
        return r;
    }

    async Task<StallProduct> Load(Guid id)
    {
        await access.RequireUser();
        var p = await db.StallProducts.FirstOrDefaultAsync(x => x.Id == id) ?? throw AppException.NotFound("món hàng");
        await access.RequireMember(p.StallId);
        return p;
    }

    static decimal Dong(decimal v) => v == decimal.Truncate(v) ? v : throw AppException.Invalid("bad_price", "Giá phải là số đồng chẵn.");

    public async Task<StallProductDto> Save(Guid? stallId, Guid? id, SaveProductRequest r)
    {
        StallProduct p;
        if (id is null)
        {
            await access.RequireMember(stallId!.Value);
            var market = await db.Stalls.Where(s => s.Id == stallId).Select(s => s.MarketId).FirstAsync();
            p = new() { StallId = stallId.Value, MarketId = market, Price = Dong(r.Price) };
            db.StallProducts.Add(p);
        }
        else
        {
            p = await Load(id.Value);
            if (p.Version != r.Version) throw AppException.Conflict("version_conflict", "Món này vừa được sửa ở máy khác. Hãy tải lại rồi sửa tiếp.");
            ChangePrice(p, r.Price); p.Version++;
        }
        CatalogProduct? std = null;
        if (r.CatalogProductId is not null) std = await db.CatalogProducts.FindAsync(r.CatalogProductId) ?? throw AppException.Invalid("bad_catalog", "Sản phẩm chuẩn không tồn tại.");
        var cat = std?.CategoryId ?? r.CategoryId;
        var group = await db.Categories.FindAsync(cat) ?? throw AppException.Invalid("bad_category", "Hãy chọn nhóm hàng.");
        p.Fresh = r.Fresh ?? (id is null ? group.Fresh : p.Fresh); p.CatalogProductId = std?.Id; p.CategoryId = cat; p.Name = r.Name.Trim(); p.Description = r.Description.Trim(); p.Unit = r.Unit;
        p.SearchText = Texts.Searchable($"{p.Name} {std?.Name} {std?.Aliases}");
        if (await access.IsOwner(p.StallId)) p.CostPrice = r.CostPrice is null ? null : Dong(r.CostPrice.Value);
        if (r.StockMode == StockMode.Quantity && p.StockMode != StockMode.Quantity) p.Availability = StockService.StatusFor(p.Quantity, r.LowStockThreshold);
        p.StockMode = r.StockMode; p.LowStockThreshold = r.LowStockThreshold; p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (await Private(db.StallProducts.Where(x => x.Id == p.Id)))[0];
    }

    void ChangePrice(StallProduct p, decimal price) => ChangePrice(db, access.UserId, p, price);
    internal static void ChangePrice(AppDb db, Guid user, StallProduct p, decimal price)
    {
        Dong(price);
        if (price != p.Price)
        {
            db.PriceHistory.Add(new() { MarketId = p.MarketId, StallProductId = p.Id, OldPrice = p.Price, NewPrice = price, ChangedById = user });
            (p.PriceBefore, p.PriceBeforeAt) = (null, null); // người bán đặt giá mới thì đợt giảm giá coi như xong
        }
        p.Price = price; p.PriceUpdatedAt = p.UpdatedAt = DateTime.UtcNow; // giữ nguyên giá cũng là một lần xác nhận giá hôm nay
    }

    public async Task SetPrice(Guid id, decimal price) { var p = await Load(id); ChangePrice(p, price); p.Version++; await db.SaveChangesAsync(); }

    public async Task SetAvailability(Guid id, Availability a) { var p = await Load(id); p.Availability = a; p.UpdatedAt = DateTime.UtcNow; await db.SaveChangesAsync(); }

    /// <summary>Tất cả cùng thành công hoặc không món nào đổi.</summary>
    public async Task DailyUpdate(Guid stallId, DailyUpdateRequest r)
    {
        await access.RequireMember(stallId);
        var ids = r.Items.Select(i => i.ProductId).Distinct().ToList();
        if (ids.Count != r.Items.Count) throw AppException.Invalid("duplicate", "Danh sách có món bị lặp.");
        var map = await db.StallProducts.Where(p => p.StallId == stallId && p.IsActive && ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        if (map.Count != ids.Count) throw AppException.NotFound("một món trong danh sách");
        foreach (var i in r.Items)
        {
            var p = map[i.ProductId];
            if (i.Price is { } price) { ChangePrice(p, price); p.Version++; }
            if (i.Availability is { } a) p.Availability = a;
        }
        await db.SaveChangesAsync();
    }

    public async Task SetActive(Guid id, bool active)
    {
        var p = await Load(id); p.IsActive = active; p.Version++; p.UpdatedAt = DateTime.UtcNow;
        access.Audit(active ? "product.restore" : "product.remove", id, p.Name, p.MarketId);
        await db.SaveChangesAsync();
    }

    public async Task<List<PriceHistoryDto>> History(Guid id)
    {
        await Load(id);
        return await db.PriceHistory.Where(h => h.StallProductId == id).OrderByDescending(h => h.CreatedAt).ThenByDescending(h => h.Id).Take(100)
            .Select(h => new PriceHistoryDto(h.OldPrice, h.NewPrice, h.CreatedAt, h.ChangedBy.FullName)).ToListAsync();
    }

    public async Task<string> SetImage(Guid id, Stream content, CancellationToken ct)
    {
        var p = await Load(id);
        using var ms = new MemoryStream(); await content.CopyToAsync(ms, ct);
        var b = ms.GetBuffer().AsSpan(0, (int)ms.Length);
        // Nhận dạng theo nội dung, không tin tên tệp.
        var ext = b.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? ".jpg" : b.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]) ? ".png"
            : b.Length > 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8) ? ".webp" : throw AppException.Invalid("bad_image", "Ảnh phải là JPG, PNG hoặc WebP.");
        ms.Position = 0;
        p.ImageUrl = await files.Save(ms, ext, ct); p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return p.ImageUrl;
    }
}

public class StockService(AppDb db, Access access)
{
    public static Availability StatusFor(decimal quantity, decimal threshold) =>
        quantity <= 0 ? Availability.OutOfStock : quantity <= threshold ? Availability.Low : Availability.InStock;

    static StockMovementDto Dto(StockMovement m, string by) => new(m.Id, m.Type, m.Change, m.BalanceAfter, m.Note, m.CreatedAt, by);

    public async Task<StockMovementDto> Record(Guid productId, StockMovementRequest r)
    {
        await access.RequireUser();
        if (r.Type == StockMovementType.Sale) throw AppException.Invalid("sale_by_order", "Lượt bán được ghi tự động từ đơn hàng.");
        if (r.Quantity == 0 && r.Type != StockMovementType.Count) throw AppException.Invalid("zero", "Số lượng phải lớn hơn 0.");
        if (r.RequestId == Guid.Empty) throw AppException.Invalid("request_id", "Thiếu mã yêu cầu.");
        var stall = await db.StallProducts.Where(p => p.Id == productId).Select(p => (Guid?)p.StallId).FirstOrDefaultAsync() ?? throw AppException.NotFound("món hàng");
        await access.RequireMember(stall);
        var name = await db.Users.Where(u => u.Id == access.UserId).Select(u => u.FullName).FirstAsync();

        await using var tx = await db.Database.BeginTransactionAsync();
        var m = await Apply(productId, r);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Dto(m, name);
    }

    /// <summary>Phải gọi trong giao dịch. Đơn hàng cũng dùng hàm này để trừ kho.</summary>
    public async Task<StockMovement> Apply(Guid productId, StockMovementRequest r)
    {
        // Cập nhật trước để khóa dòng; các yêu cầu cùng món sẽ xếp hàng.
        await db.StallProducts.Where(p => p.Id == productId).ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedAt, DateTime.UtcNow));
        if (await db.StockMovements.AsNoTracking().FirstOrDefaultAsync(x => x.RequestId == r.RequestId) is { } done)
            return done.StallProductId == productId ? done : throw AppException.Conflict("request_reused", "Mã yêu cầu đã dùng cho món khác.");
        var p = await db.StallProducts.AsNoTracking().FirstAsync(x => x.Id == productId);
        if (p.StockMode != StockMode.Quantity) throw AppException.Conflict("stock_not_tracked", "Món này chưa bật theo dõi số lượng.");
        var after = r.Type switch
        {
            StockMovementType.Count => r.Quantity,
            StockMovementType.Receive or StockMovementType.Return => p.Quantity + r.Quantity,
            _ => p.Quantity - r.Quantity
        };
        if (after < 0) throw AppException.Conflict("not_enough_stock", $"Chỉ còn {Texts.Number(p.Quantity)} {p.Unit.Name()}.");
        if (after > 10_000_000) throw AppException.Invalid("too_much", "Số lượng quá lớn.");
        var status = StatusFor(after, p.LowStockThreshold);
        await db.StallProducts.Where(x => x.Id == productId).ExecuteUpdateAsync(s => s.SetProperty(x => x.Quantity, after).SetProperty(x => x.Availability, status));
        var m = new StockMovement { MarketId = p.MarketId, StallProductId = productId, RequestId = r.RequestId, Type = r.Type, Change = after - p.Quantity, BalanceAfter = after, Note = r.Note?.Trim(), CreatedById = access.UserId };
        db.StockMovements.Add(m);
        return m;
    }

    public async Task<List<StockMovementDto>> List(Guid productId)
    {
        await access.RequireUser();
        var stall = await db.StallProducts.Where(p => p.Id == productId).Select(p => (Guid?)p.StallId).FirstOrDefaultAsync() ?? throw AppException.NotFound("món hàng");
        await access.RequireMember(stall);
        return await db.StockMovements.Where(m => m.StallProductId == productId).OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Take(100)
            .Select(m => new StockMovementDto(m.Id, m.Type, m.Change, m.BalanceAfter, m.Note, m.CreatedAt, m.CreatedBy.FullName)).ToListAsync();
    }
}
