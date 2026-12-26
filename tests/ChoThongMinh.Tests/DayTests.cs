using System.IO.Compression;
using System.Net;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Services;
using ChoThongMinh.Ui.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MySql.Data.MySqlClient;

namespace ChoThongMinh.Tests;

/// <summary>Bán khi mất mạng, báo cáo, in, sao lưu.</summary>
[Collection("app")]
public class DayTests(AppFixture app)
{
    static CreateSaleRequest Bill(int ago, params (Guid Id, decimal Q, decimal P)[] l) => new() { SecondsAgo = ago, Items = l.Select(x => new SaleLineRequest { ProductId = x.Id, Quantity = x.Q, UnitPrice = x.P }).ToList() };
    static string Today => DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd");

    [Fact]
    public async Task Late_sale_keeps_its_time_and_is_never_doubled()
    {
        var (o, stall) = await app.NewStall(); var p = (await app.NewProduct(o, stall)).Product.Id; var url = $"stalls/{stall}/sales";
        var r = Bill(7200, (p, 1, 1000)); var a = await o.Post<SaleDto>(url, r); r.SecondsAgo = 9000; var b = await o.Post<SaleDto>(url, r);
        Assert.Equal((a.Id, a.At), (b.Id, b.At)); Assert.InRange((DateTime.UtcNow - a.At).TotalSeconds, 7199, 7260);
        await o.Fails(HttpStatusCode.BadRequest, HttpMethod.Post, url, Bill(-5, (p, 1, 1000)), "validation");
    }

    [Fact]
    public async Task Late_sale_is_accepted_after_product_was_stopped()
    {
        var (o, stall) = await app.NewStall(); var p = (await app.NewProduct(o, stall)).Product.Id; var url = $"stalls/{stall}/sales";
        await o.Ok(HttpMethod.Put, $"products/{p}/active", new SetActiveRequest());
        await o.Fails(HttpStatusCode.NotFound, HttpMethod.Post, url, Bill(0, (p, 1, 1000)));
        Assert.Equal(1000, (await o.Post<SaleDto>(url, Bill(60, (p, 1, 1000)))).Total);
    }

    [Fact]
    public async Task Report_adds_up_and_keeps_old_cost()
    {
        var (o, stall) = await app.NewStall(); var p = await app.NewProduct(o, stall, "Cà chua"); var id = p.Product.Id; var url = $"stalls/{stall}/sales";
        var bare = (await o.Post<StallProductDto>($"stalls/{stall}/products", new SaveProductRequest { Name = "Rau thơm", CategoryId = app.CategoryId, Price = 5000 })).Product.Id;
        await o.Ok(HttpMethod.Post, $"products/{id}/stock", new StockMovementRequest { Type = StockMovementType.Receive, Quantity = 10 });
        await o.Post<SaleDto>(url, Bill(0, (id, 2, 25000), (bare, 1, 5000)));
        var t = Bill(0, (id, 1, 25000)); t.Payment = PaymentMethod.Transfer; await o.Post<SaleDto>(url, t);
        await o.Post<SaleDto>($"{url}/{(await o.Post<SaleDto>(url, Bill(0, (id, 1, 99000)))).Id}/cancel", new { });
        await o.Post<SaleDto>(url, Bill(86400 * 3, (id, 1, 40000)));
        await o.Ok(HttpMethod.Post, $"products/{id}/stock", new StockMovementRequest { Type = StockMovementType.Waste, Quantity = 0.5m });
        var v = (await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage")).Single(x => x.Product.Id == id).Version;
        await o.Ok(HttpMethod.Put, $"products/{id}", new SaveProductRequest { Name = "Cà chua", CategoryId = app.CategoryId, Price = 25000, CostPrice = 20000, StockMode = StockMode.Quantity, Version = v });

        var r = await o.Get<ReportDto>($"stalls/{stall}/report?from={Today}&to={Today}");
        Assert.Equal((80000m, 2, 55000m, 25000m, 30000m, 5000m, 1), (r.Revenue, r.Bills, r.Cash, r.Transfer, r.Profit, r.NoCostRevenue, r.Cancelled));
        Assert.Equal([("Cà chua", 3m, (decimal?)30000m), ("Rau thơm", 1m, null)], r.Products.Select(x => (x.Name, x.Quantity, x.Profit)));
        Assert.Equal((0.5m, (decimal?)10000m), (r.Waste.Single().Quantity, r.Waste.Single().Cost));
        var from = DateTime.UtcNow.AddHours(7).AddDays(-6).ToString("yyyy-MM-dd"); var week = await o.Get<ReportDto>($"stalls/{stall}/report?from={from}&to={Today}");
        Assert.Equal(120000, week.Revenue); Assert.Equal(7, week.Days.Count); Assert.Equal(40000, week.Days[3].Revenue); Assert.Equal(80000, week.Days[6].Revenue);
    }

    [Fact]
    public async Task Only_the_owner_sees_the_report()
    {
        var (o, stall) = await app.NewStall(); var phone = "0977" + Random.Shared.Next(100000, 999999); var staff = await app.SignUp("Nhân viên", phone); await o.Ok(HttpMethod.Post, $"stalls/{stall}/members", new AddMemberRequest { Phone = phone });
        var url = $"stalls/{stall}/report?from={Today}&to={Today}";
        foreach (var s in new[] { staff, app.Admin, await app.NewUser() }) await s.Fails(HttpStatusCode.Forbidden, HttpMethod.Get, url, null);
        await o.Fails(HttpStatusCode.BadRequest, HttpMethod.Get, $"stalls/{stall}/report?from=2020-01-01&to={Today}", null, "bad_range");
        await o.Fails(HttpStatusCode.Forbidden, HttpMethod.Get, "backups", null); await o.Fails(HttpStatusCode.Forbidden, HttpMethod.Post, "backups", new { });
    }

    [Fact]
    public async Task Backup_restores_into_an_empty_database_only()
    {
        var o = app.Services.GetRequiredService<BackupOptions>(); File.WriteAllText(Path.Combine(o.FilesDir, "thu.jpg"), "ảnh");
        await app.Admin.Post<BackupStatusDto>("backups", new { }); var zip = Directory.GetFiles(o.Folder, "*.zip").Single();
        var db = "chothongminh_test_" + Guid.NewGuid().ToString("N")[..12]; var dir = Directory.CreateTempSubdirectory("ctm-test-").FullName;
        AppFixture.Exec($"create database {db} character set utf8mb4 collate utf8mb4_0900_ai_ci");
        try
        {
            BackupService To(string name) => new(o with { Connection = AppFixture.Conn(name), FilesDir = dir }, NullLogger<BackupService>.Instance);
            await To(db).Restore(zip, default);
            Assert.Equal("ảnh", File.ReadAllText(Path.Combine(dir, "thu.jpg")));
            Assert.Equal(Count(o.Connection), Count(AppFixture.Conn(db)));
            Assert.Contains("đang có dữ liệu", (await Assert.ThrowsAsync<IOException>(() => To(db).Restore(zip, default))).Message);
        }
        finally { AppFixture.Exec("drop database " + db); Directory.Delete(dir, true); }
        static string Count(string conn) { using var c = new MySqlConnection(conn); c.Open(); return new MySqlCommand("select concat_ws('|', (select group_concat(name order by id) from Markets), (select count(*) from CatalogProducts), (select group_concat(MigrationId) from __EFMigrationsHistory))", c).ExecuteScalar()!.ToString()!; }
    }

    [Fact]
    public async Task Failed_backup_leaves_no_file()
    {
        var o = app.Services.GetRequiredService<BackupOptions>(); var dir = Directory.CreateTempSubdirectory("ctm-test-").FullName;
        var s = new BackupService(o with { Connection = AppFixture.Conn("khong_co_that"), Folder = dir }, NullLogger<BackupService>.Instance);
        await Assert.ThrowsAsync<AppException>(() => s.Run(default)); Assert.Empty(Directory.GetFiles(dir)); Assert.NotNull(s.Status().LastError); Directory.Delete(dir, true);
    }

    [Fact]
    public void Printed_names_are_escaped()
    {
        var s = new StallDto(Guid.Empty, Guid.Empty, "Chợ", "A1", "<b>Quầy</b>", "", "", StallStatus.Active, true);
        var sale = new SaleDto(Guid.Empty, 0, DateTime.UtcNow, PaymentMethod.Cash, SaleStatus.Completed, 14000, "", [new(Guid.Empty, "<script>x</script>", Unit.Kilogram, 0.5m, 28000, 14000, null)]);
        foreach (var h in new[] { Printer.ReceiptHtml(s, sale), Printer.LabelHtml(s, "<script>x", Unit.Kilogram, 0.5m, 28000, DateTime.Now) }) { Assert.DoesNotContain("<script", h); Assert.DoesNotContain("<b>Quầy", h); Assert.Contains("14.000", h); }
    }
}
