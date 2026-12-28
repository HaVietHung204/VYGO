using System.Net.Http.Json;
using ChoThongMinh.Api;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using ChoThongMinh.Core.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChoThongMinh.Tests;

/// <summary>Chế độ trình diễn và bộ đo AI.</summary>
public class DemoTests
{
    class DemoApp(string db, string dir) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder b) => b.UseEnvironment("Testing").UseSetting("ConnectionStrings:Main", AppFixture.Conn(db)).UseSetting("DataDir", dir).UseSetting("Demo", "true");
    }

    [Fact]
    public async Task Demo_market_is_separate_consistent_and_catches_up()
    {
        var name = "chothongminh_test_" + Guid.NewGuid().ToString("N")[..12]; var dir = Directory.CreateTempSubdirectory("ctm-demo-").FullName;
        try
        {
            await using var app = new DemoApp(name, dir); var http = app.CreateClient();
            var demo = (await http.GetFromJsonAsync<AppVersionDto>("api/v1/version"))!.Demo!;
            foreach (var a in demo.Accounts) await (await http.PostAsJsonAsync("api/v1/auth/login", new LoginRequest { Phone = a.Phone, Password = a.Password })).Read<AuthResponse>();
            var seller = new Session(http, await (await http.PostAsJsonAsync("api/v1/auth/login", new LoginRequest { Phone = "0900000002", Password = DemoData.Password })).Read<AuthResponse>());
            var stall = (await seller.Get<List<StallDto>>("me/stalls"))[0].Id; var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
            var r = await seller.Get<ReportDto>($"stalls/{stall}/report?from={today.AddDays(-30):yyyy-MM-dd}&to={today.AddDays(-1):yyyy-MM-dd}");
            Assert.All(r.Days, d => Assert.True(d.Bills > 10)); Assert.True(r.Profit > 0 && r.Waste.Count > 0);

            await using var scope = app.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<AppDb>(); var data = scope.ServiceProvider.GetRequiredService<DemoData>();
            Assert.EndsWith(DemoData.Suffix, db.Database.GetDbConnection().Database);
            Assert.Equal(0, await db.Stalls.CountAsync(s => s.BankAccount != "")); // số tài khoản bịa có thể là của người thật
            async Task Balanced()
            {
                db.ChangeTracker.Clear(); var sum = await db.StockMovements.GroupBy(m => m.StallProductId).Select(g => new { g.Key, S = g.Sum(m => m.Change), Min = g.Min(m => m.BalanceAfter) }).ToDictionaryAsync(g => g.Key);
                foreach (var p in await db.StallProducts.ToListAsync()) { Assert.Equal(p.Quantity, sum[p.Id].S); Assert.True(sum[p.Id].Min >= 0, p.Name); }
                Assert.False(await db.Sales.AnyAsync(s => s.Total != s.Items.Sum(i => i.Amount)));
            }
            await Balanced();
            var before = await db.Sales.CountAsync(); await data.Fill(DateTime.UtcNow); Assert.True(await db.Sales.CountAsync() - before < 80); // chạy lại không nhân đôi
            // Ba ngày sau mở lại: đủ ngày mới, số hóa đơn không trùng, kho vẫn khớp.
            before = await db.Sales.CountAsync(); var later = DateTime.UtcNow.AddHours(7).Date.AddDays(3).AddHours(13); await data.Fill(later);
            Assert.True(await db.Sales.CountAsync() - before > 300); Assert.False(await db.Sales.AnyAsync(s => s.CreatedAt > later)); await Balanced();
        }
        finally { AppFixture.Exec($"drop database if exists `{name}{DemoData.Suffix}`"); Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Demo_never_touches_a_real_database() => await Assert.ThrowsAsync<InvalidOperationException>(() => DemoData.Prepare(AppFixture.Conn("chothongminh"), true));

    static float[] V(params double[] v) { var n = Math.Sqrt(v.Sum(x => x * x)); return v.Select(x => (float)(x / n)).ToArray(); }

    [Fact]
    public void Measure_counts_right_and_careful_when_items_are_missing()
    {
        // Ba món khác hẳn nhau: luôn đúng.
        var easy = new Dictionary<string, List<float[]>> { ["a"] = [V(1, 0, 0), V(1, 0.1, 0)], ["b"] = [V(0, 1, 0), V(0.1, 1, 0)], ["c"] = [V(0, 0, 1), V(0, 0.1, 1)] };
        var row = Assert.Single(Measure.Score(easy)); Assert.Equal((1, 3, 60, 60, 0), (row.Taught, row.Items, row.Tests, row.Right, row.Wrong));
        Assert.Equal((6, 0, 6), Measure.Strangers(easy));
        // Giống vừa phải: đã dạy hết món thì tự chọn, còn món chưa dạy thì phải hỏi lại.
        var learned = new Dictionary<string, List<float[]>> { ["a"] = [V(1, 0)], ["b"] = [V(-1, 0)] }; var photo = V(0.6, 0.8);
        Assert.True(RecognitionService.Rank(photo, learned, true).Sure); Assert.False(RecognitionService.Rank(photo, learned, false).Sure);
    }
}
