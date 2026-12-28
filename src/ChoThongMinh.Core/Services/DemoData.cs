using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace ChoThongMinh.Core.Services;

/// <summary>
/// Chợ trình diễn: sáu quầy và hai tháng bán hàng do máy sinh ra. Mọi con số là số mẫu, không phải khảo sát hay doanh thu thật.
/// Nằm ở cơ sở dữ liệu riêng tên kết thúc bằng _demo nên không bao giờ lẫn với dữ liệu thật.
/// </summary>
public class DemoData(AppDb db)
{
    public const string Suffix = "_demo", Password = "trinhdien"; const int Days = 61, Vn = 7; // đủ hai kỳ 30 ngày để so sánh
    public static readonly DemoDto Info = new(
    [
        new("Người bán ở quầy", "0900000002", Password, "ban-hang"),
        new("Ban quản lý chợ", "0900000001", Password, "quan-tri"),
        new("Khách đi chợ", "0900000003", Password, "")
    ]);

    // số quầy, tên, khu, nhóm hàng, số hóa đơn mỗi ngày
    static readonly (string Code, string Name, string Zone, string Cats, int Bills)[] Stalls =
    [
        ("A01", "Rau củ Cô Ba", "Khu A", "Rau, củ, quả", 46), ("A04", "Trái cây Út Hiền", "Khu A", "Trái cây", 28),
        ("B02", "Thịt tươi Chú Tư", "Khu B", "Thịt", 30), ("B05", "Hải sản Sáu Lành", "Khu B", "Cá, hải sản", 24),
        ("C01", "Trứng đậu Bà Năm", "Khu C", "Trứng, đậu", 26), ("C03", "Tạp hóa Minh Anh", "Khu C", "Đồ khô, gia vị", 20)
    ];

    public static string Connection(string main)
    {
        var c = new MySqlConnectionStringBuilder(main); if (!c.Database.EndsWith(Suffix)) c.Database += Suffix;
        return c.ConnectionString;
    }

    /// <summary>Tạo cơ sở dữ liệu trình diễn. fresh: xóa bản cũ trước; chỉ xóa được cơ sở dữ liệu tên kết thúc bằng _demo.</summary>
    public static async Task Prepare(string connection, bool fresh)
    {
        var c = new MySqlConnectionStringBuilder(connection); var name = c.Database;
        if (!name.EndsWith(Suffix) || name.Contains('`')) throw new InvalidOperationException("Tên cơ sở dữ liệu trình diễn phải kết thúc bằng " + Suffix);
        c.Database = "";
        await using var con = new MySqlConnection(c.ConnectionString); await con.OpenAsync();
        if (fresh) await new MySqlCommand($"drop database if exists `{name}`", con).ExecuteNonQueryAsync();
        await new MySqlCommand($"create database if not exists `{name}` character set utf8mb4 collate utf8mb4_0900_ai_ci", con).ExecuteNonQueryAsync();
    }

    /// <summary>Lần đầu thì tạo chợ. Các lần sau chỉ sinh thêm những ngày còn thiếu, để báo cáo luôn tới hôm nay mà không mất những gì đã dạy AI.</summary>
    public async Task Fill(DateTime utcNow)
    {
        if (!await db.Markets.AnyAsync()) await AddMarket(utcNow);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        foreach (var s in await db.Stalls.AsNoTracking().OrderBy(s => s.Code).ToListAsync())
        {
            db.ChangeTracker.Clear();
            await AddSales(s, utcNow);
        }
        db.ChangeTracker.AutoDetectChangesEnabled = true; db.ChangeTracker.Clear();
        await AddOrders(utcNow);
    }

    async Task AddMarket(DateTime now)
    {
        var hash = new PasswordHasher<User>(); var start = now.AddDays(-Days - 1);
        User New(string name, string phone) { var u = new User { FullName = name, Phone = phone, CreatedAt = start }; u.PasswordHash = hash.HashPassword(u, Password); db.Users.Add(u); return u; }
        var admin = New("Ban quản lý (mẫu)", "0900000001"); admin.Roles.Add(new() { Role = Role.SystemAdmin });
        var owner = New("Người bán (mẫu)", "0900000002"); New("Khách (mẫu)", "0900000003"); var other = New("Chủ các quầy khác (mẫu)", "0900000004");
        var market = new Market { Code = "TRINH-DIEN", Name = "Chợ trình diễn", Address = "Số liệu mẫu, không phải chợ thật", CreatedAt = start };
        db.Markets.Add(market);
        var catalog = await db.CatalogProducts.Include(p => p.Category).OrderBy(p => p.Name).ToListAsync(); var price = SampleData.Prices();
        foreach (var x in Stalls)
        {
            var s = new Stall { MarketId = market.Id, Market = market, Code = x.Code, Name = x.Name, Zone = x.Zone, Description = "Quầy mẫu", Status = StallStatus.Active, IsOpen = true, ShareLearning = true, ClosesAt = 18 * 60, CreatedAt = start };
            db.Stalls.Add(s);
            var o = x.Code is "A01" or "B02" ? owner : other;
            db.UserRoles.Add(new() { UserId = o.Id, User = o, Role = Role.StallOwner, StallId = s.Id, MarketId = market.Id });
            foreach (var p in catalog.Where(p => p.Category.Name == x.Cats))
                db.StallProducts.Add(new()
                {
                    MarketId = market.Id, StallId = s.Id, CategoryId = p.CategoryId, CatalogProductId = p.Id, Name = p.Name, Fresh = p.Category.Fresh, SearchText = p.SearchText, Unit = p.DefaultUnit,
                    Price = price[p.Name], CostPrice = Math.Round(price[p.Name] * 0.76m / 100) * 100, StockMode = StockMode.Quantity, LowStockThreshold = 2, CreatedAt = start, PriceUpdatedAt = now.AddMinutes(-90)
                });
        }
        await db.SaveChangesAsync();
    }

    static decimal Round(decimal v, decimal step) => Math.Round(v / step) * step;

    async Task AddSales(Stall stall, DateTime utcNow)
    {
        var bills = Stalls.FirstOrDefault(x => x.Code == stall.Code).Bills; if (bills == 0) return; // quầy người xem tự thêm lúc trình diễn
        var local = utcNow.AddHours(Vn); var first = local.Date.AddDays(-Days + 1);
        var last = await db.Sales.Where(s => s.StallId == stall.Id).MaxAsync(s => (DateTime?)s.CreatedAt);
        if (last is { } l && l.AddHours(Vn).Date >= first) first = l.AddHours(Vn).Date.AddDays(1);
        if (first > local.Date) return;
        var number = await db.Sales.Where(s => s.StallId == stall.Id).MaxAsync(s => (int?)s.Number) ?? 0;
        var by = await db.UserRoles.Where(r => r.StallId == stall.Id && r.Role == Role.StallOwner).Select(r => r.UserId).FirstAsync();
        var products = await db.StallProducts.Where(p => p.StallId == stall.Id && p.IsActive).OrderBy(p => p.Name).ToListAsync(); if (products.Count == 0) return;

        for (var day = first; day <= local.Date; day = day.AddDays(1))
        {
            var rnd = new Random(HashCode(stall.Code) + day.DayOfYear * 31 + day.Year); // chạy lại vẫn ra đúng số cũ
            DateTime Utc(double hour) => DateTime.SpecifyKind(day.AddHours(hour - Vn), DateTimeKind.Utc);
            // Cuối tuần đông hơn; chợ đông buổi sáng, chiều đông lại một đợt nhỏ.
            var count = (int)(bills * (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 1.3 : 1) * (0.85 + rnd.NextDouble() * 0.3));
            var times = Enumerable.Range(0, count).Select(_ => rnd.NextDouble() < 0.68 ? 5.5 + (rnd.NextDouble() + rnd.NextDouble()) * 2.75 : 15 + (rnd.NextDouble() + rnd.NextDouble()) * 1.4).Order().ToList();
            var sales = new List<Sale>(); var moves = new List<(StallProduct P, DateTime At, StockMovementType Type, decimal Change, string Note)>();
            foreach (var h in times)
            {
                var items = products.OrderBy(p => rnd.NextDouble() * (products.IndexOf(p) + 3)).Take(1 + rnd.Next(Math.Min(4, products.Count))).ToList(); var cancelled = rnd.NextDouble() < 0.012;
                var sale = new Sale { CreatedAt = Utc(h), MarketId = stall.MarketId, StallId = stall.Id, RequestId = Guid.CreateVersion7(), Payment = rnd.NextDouble() < 0.38 ? PaymentMethod.Transfer : PaymentMethod.Cash, Status = cancelled ? SaleStatus.Cancelled : SaleStatus.Completed, CreatedById = by };
                if (sale.CreatedAt > utcNow) break;
                sale.Number = ++number;
                foreach (var p in items)
                {
                    // Món càng đắt mỗi lần mua càng ít.
                    var q = p.Unit == Unit.Kilogram ? Math.Max(0.1m, Round((decimal)((0.35 + rnd.NextDouble()) * (p.Price > 100_000 ? 0.55 : 0.85)), 0.005m)) : p.Unit == Unit.Piece ? rnd.Next(4, 13) : rnd.Next(1, 3);
                    sale.Items.Add(new() { CreatedAt = sale.CreatedAt, SaleId = sale.Id, StallProductId = p.Id, Position = sale.Items.Count, Name = p.Name, Unit = p.Unit, Quantity = q, UnitPrice = p.Price, Amount = SaleMath.Amount(q, p.Price), UnitCost = p.CostPrice, StockTaken = q });
                    moves.Add((p, sale.CreatedAt, StockMovementType.Sale, -q, $"Hóa đơn {sale.Number}"));
                    if (cancelled) moves.Add((p, sale.CreatedAt.AddMinutes(2), StockMovementType.Return, q, $"Hủy hóa đơn {sale.Number}"));
                }
                sale.Total = sale.Items.Sum(i => i.Amount); sales.Add(sale);
            }
            foreach (var p in products.Where(p => p.Fresh && Utc(18.2) <= utcNow && rnd.NextDouble() < 0.18))
                moves.Add((p, Utc(18.2), StockMovementType.Waste, -(p.Unit == Unit.Kilogram ? Round(0.2m + (decimal)rnd.NextDouble() * 0.9m, 0.1m) : rnd.Next(1, 4)), "Dập, héo"));
            // Sáng nhập vừa đủ bán trong ngày cộng một ít còn dư, sổ kho luôn khớp với hóa đơn.
            if (Utc(4.5) <= utcNow)
                foreach (var p in products)
                {
                    var used = -moves.Where(m => m.P == p && m.Change < 0).Sum(m => m.Change); var spare = p.Unit == Unit.Kilogram ? Round(1.5m + (decimal)rnd.NextDouble() * 7, 0.5m) : rnd.Next(4, 15);
                    var need = Math.Ceiling(used + spare - p.Quantity); if (need > 0) moves.Insert(0, (p, Utc(4.5), StockMovementType.Receive, need, "Nhập hàng sáng"));
                }
            foreach (var m in moves.OrderBy(m => m.At))
            {
                m.P.Quantity += m.Change; m.P.UpdatedAt = m.At;
                db.StockMovements.Add(new() { CreatedAt = m.At, MarketId = stall.MarketId, StallProductId = m.P.Id, RequestId = Guid.CreateVersion7(), Type = m.Type, Change = m.Change, BalanceAfter = m.P.Quantity, Note = m.Note, CreatedById = by });
            }
            db.Sales.AddRange(sales);
            db.ChangeTracker.DetectChanges();
            await db.SaveChangesAsync();
            foreach (var e in db.ChangeTracker.Entries().Where(e => e.Entity is not StallProduct).ToList()) e.State = EntityState.Detached;
        }
    }
    static int HashCode(string s) => s.Aggregate(17, (h, c) => h * 31 + c);

    /// <summary>Hai đơn đặt nhiều quầy đang chờ, để có cái mà cân.</summary>
    async Task AddOrders(DateTime now)
    {
        var today = now.AddHours(Vn).Date.AddHours(-Vn); var customer = await db.Users.FirstOrDefaultAsync(u => u.Phone == "0900000003"); var market = await db.Markets.FirstOrDefaultAsync(m => m.Code == "TRINH-DIEN");
        if (customer is null || market is null || await db.Orders.AnyAsync(o => o.CreatedAt >= today)) return;
        var number = await db.Orders.Where(o => o.MarketId == market.Id).MaxAsync(o => (int?)o.Number) ?? 0;
        var goods = await db.StallProducts.Include(p => p.Stall).Where(p => p.MarketId == market.Id && p.IsActive).ToListAsync();
        foreach (var (note, lines) in new[] { ("Nấu canh chua, lấy lúc 10 giờ", new[] { ("Cà chua", 0.5m), ("Hành lá", 1m), ("Cá lóc", 1m) }), ("Chọn thịt ít mỡ giúp tôi", [("Thịt ba chỉ", 0.6m), ("Khoai tây", 1m), ("Cà rốt", 0.5m)]) })
        {
            var order = new Order { MarketId = market.Id, RequestId = Guid.CreateVersion7(), Number = ++number, CustomerId = customer.Id, Name = customer.FullName, Phone = customer.Phone, Note = note, CreatedAt = now };
            foreach (var g in lines.Select(l => (P: goods.FirstOrDefault(p => p.Name == l.Item1), Q: l.Item2)).Where(l => l.P is not null).GroupBy(l => l.P!.StallId))
            {
                var part = new OrderPart { OrderId = order.Id, StallId = g.Key };
                foreach (var (p, q) in g) part.Items.Add(new() { OrderPartId = part.Id, StallProductId = p!.Id, Position = part.Items.Count, Name = p.Name, Unit = p.Unit, Quantity = q, UnitPrice = p.Price, Amount = SaleMath.Amount(q, p.Price) });
                part.Total = part.Items.Sum(i => i.Amount); order.Parts.Add(part);
            }
            db.Orders.Add(order);
        }
        await db.SaveChangesAsync();
    }
}
