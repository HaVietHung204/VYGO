using System.Net;
using System.Net.Http.Headers;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Services;

namespace ChoThongMinh.Tests;

public class VoiceCommandTests
{
    static readonly (Guid Id, string Name, string Aliases)[] Goods = new[] { ("Cà chua", "tomato"), ("Cà chua bi", ""), ("Cà rốt", ""), ("Rau muống", ""), ("Muối", ""), ("Thịt ba chỉ", "ba rọi"), ("Dưa leo", "dưa chuột"), ("Dứa", ""), ("Dưa", ""), ("Cam", ""), ("Cá lóc", "cá quả"), ("Khoai tây", ""), ("Trứng gà", "hột gà") }.Select(x => (Guid.NewGuid(), x.Item1, x.Item2)).ToArray();

    [Theory]
    [InlineData("Cà chua hai lăm nghìn.", "Cà chua", 25000, 0)] [InlineData("Cà chua 25.000 đồng", "Cà chua", 25000, 0)] [InlineData("cà chua bi 25k", "Cà chua bi", 25000, 0)] [InlineData("Cà chua, hai mươi lăm ngàn một ký", "Cà chua", 25000, 0)]
    [InlineData("Tà chua 2, 5.000", "Cà chua", 25000, 0)] [InlineData("Cà rút 20.000 một ký", "Cà rốt", 20000, 0)] [InlineData("Khoai tây 20/2000", "Khoai tây", 22000, 0)] [InlineData("Khoai tây 20-2000", "Khoai tây", 22000, 0)] [InlineData("Cà rút hai mươi nghìn một tí", "Cà rốt", 20000, 0)] [InlineData("Cà rút 20.000 một tí", "Cà rốt", 20000, 0)] [InlineData("cà rốt hai mươi nghìn một trăm", "Cà rốt", 20100, 0)] [InlineData("cà rốt một", "Cà rốt", 1000, 0)] [InlineData("cà chua 5.020", "Cà chua", 0, 0)]
    [InlineData("cà rốt hai lăm", "Cà rốt", 25000, 0)] [InlineData("Ba rọi một trăm bốn mươi nghìn", "Thịt ba chỉ", 140000, 0)] [InlineData("thịt ba chỉ trăm tư", "Thịt ba chỉ", 140000, 0)] [InlineData("rau muống hai bó mười nghìn", "Rau muống", 10000, 2)]
    [InlineData("rau muống mười nghìn một bó", "Rau muống", 10000, 1)] [InlineData("Lấy cho tôi 3 bó rau muống", "Rau muống", 0, 3)] [InlineData("cà rốt mười hai nghìn rưỡi", "Cà rốt", 12500, 0)] [InlineData("cà rốt mười bốn rưỡi", "Cà rốt", 14500, 0)]
    [InlineData("muối sáu nghìn", "Muối", 6000, 0)] [InlineData("cam mười nghìn", "Cam", 10000, 0)] [InlineData("dứa mười lăm nghìn", "Dứa", 15000, 0)] [InlineData("dưa mười lăm nghìn", "Dưa", 15000, 0)] [InlineData("dưa chuột 18 nghìn", "Dưa leo", 18000, 0)]
    [InlineData("cá lóc một trăm lẻ năm nghìn", "Cá lóc", 105000, 0)] [InlineData("trứng gà mười hai quả ba nghìn rưỡi", "Trứng gà", 3500, 12)] [InlineData("trứng gà 500 đồng", "Trứng gà", 500, 0)] [InlineData("cà rốt", "Cà rốt", 0, 0)] [InlineData("cà rốt nửa ký", "Cà rốt", 0, 0)]
    [InlineData("khoai tay hai mươi nghìn", "Khoai tây", 20000, 0)] [InlineData("khoai tai hai mươi nghìn", "Khoai tây", 20000, 0)] [InlineData("cà rốt hai mươi nghìn năm trăm", "Cà rốt", 20500, 0)] [InlineData("cà rốt 25.000 1 kg", "Cà rốt", 25000, 0)] [InlineData("hai lăm nghìn cà rốt", "Cà rốt", 25000, 0)]
    public void Understands_market_speech(string said, string name, int price, int count)
    {
        var r = VoiceCommand.Parse(said, Goods);
        Assert.Equal([name], Goods.Where(g => r.ProductIds.Contains(g.Id)).Select(g => g.Name)); Assert.Equal((price == 0 ? null : (decimal?)price, count == 0 ? null : (int?)count), (r.Price, r.Count));
    }

    [Theory]
    [InlineData("Cà rút 20.000 một tí", "Cà rốt", true)] [InlineData("Sao muốn hai bó mười nghìn", "Rau muống", true)] [InlineData("cà rốt hai mươi nghìn", "Cà rốt", false)]
    public void Near_names_are_marked_unsure(string said, string name, bool unsure) { var r = VoiceCommand.Parse(said, Goods); Assert.Equal((name, unsure), (Goods.Single(g => g.Id == r.ProductIds.Single()).Name, !r.Sure)); }

    [Fact]
    public void Asks_when_unclear_and_never_guesses()
    {
        Assert.Empty(VoiceCommand.Parse("xe đạp hai lăm nghìn", Goods).ProductIds); Assert.Empty(VoiceCommand.Parse("mười nghìn", Goods).ProductIds); Assert.Empty(VoiceCommand.Parse("", Goods).ProductIds);
        Assert.Equal(2, VoiceCommand.Parse("chua mười nghìn", Goods).ProductIds.Count);
        Assert.Null(VoiceCommand.Parse("cà rốt 99999999999999999999999", Goods).Price);
    }
}

[Collection("app")]
public class SellerAiTests(AppFixture app)
{
    static async Task<T> File<T>(Session s, string url, byte[] b) { var r = await Raw(s, url, b); return await r.Read<T>(); }
    static Task<HttpResponseMessage> Raw(Session s, string url, byte[] b) { var q = new HttpRequestMessage(HttpMethod.Post, "api/v1/" + url) { Content = new MultipartFormDataContent { { new ByteArrayContent(b), "file", "a" } } }; q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Auth.AccessToken); return s.Http.SendAsync(q); }
    async Task<Guid> Standard(string name) => (await app.Admin.Post<CatalogProductDto>("catalog/products", new SaveCatalogProductRequest { Name = name, CategoryId = app.CategoryId })).Id;
    static Task<StallProductDto> Add(Session o, Guid stall, string name, Guid? std, Guid cat) => o.Post<StallProductDto>($"stalls/{stall}/products", new SaveProductRequest { Name = name, CatalogProductId = std, CategoryId = cat, Price = 10000 });
    static SaveStallRequest Info(StallDetailDto d, bool share, int? closes = null) => new() { Code = d.Stall.Code, Name = d.Stall.Name, BankCode = d.BankCode, BankAccount = d.BankAccount, BankAccountName = d.BankAccountName, ShareLearning = share, ClosesAt = closes };

    [Fact]
    public async Task New_stall_borrows_only_from_stalls_that_agreed()
    {
        var x = await Standard("Quả X"); var y = await Standard("Quả Y");
        var (a, sa) = await app.NewStall(); var (b, sb) = await app.NewStall();
        Guid ax = (await Add(a, sa, "X của A", x, app.CategoryId)).Product.Id, ay = (await Add(a, sa, "Y của A", y, app.CategoryId)).Product.Id, bx = (await Add(b, sb, "X của B", x, app.CategoryId)).Product.Id; await Add(b, sb, "Y của B", y, app.CategoryId);
        Assert.True((await Raw(a, $"stalls/{sa}/recognize/{ax}/samples", [200, 1])).IsSuccessStatusCode); Assert.True((await Raw(a, $"stalls/{sa}/recognize/{ay}/samples", [1, 200])).IsSuccessStatusCode);
        Assert.Empty((await File<RecognitionDto>(b, $"stalls/{sb}/recognize", [200, 2])).Items);

        var d = await a.Get<StallDetailDto>($"stalls/{sa}/detail"); await a.Ok(HttpMethod.Put, $"stalls/{sa}", Info(d, true, 1080));
        d = await a.Get<StallDetailDto>($"stalls/{sa}/detail"); Assert.Equal((true, 1080), (d.ShareLearning, d.ClosesAt));
        var r = await File<RecognitionDto>(b, $"stalls/{sb}/recognize", [200, 2]);
        Assert.Equal((bx, "X của B", true), (r.Items[0].ProductId, r.Items[0].Name, r.Items[0].Sure)); Assert.Empty(r.Learned);

        await a.Ok(HttpMethod.Put, $"stalls/{sa}", Info(d, false));
        Assert.Empty((await File<RecognitionDto>(b, $"stalls/{sb}/recognize", [200, 2])).Items);
    }

    [Fact]
    public async Task Voice_command_is_for_stall_members()
    {
        var (o, stall) = await app.NewStall(); var p = (await app.NewProduct(o, stall, "Bí đao")).Product.Id; var wav = SpeechTests.Wav(1);
        var old = app.Speech.Text;
        try { app.Speech.Text = "Bí đao mười hai nghìn"; var r = await File<VoiceCommandDto>(o, $"stalls/{stall}/voice", wav); Assert.Equal((p, 12000m), (r.ProductIds.Single(), r.Price)); Assert.Contains("Bí đao", app.Speech.Hint); }
        finally { app.Speech.Text = old; }
        Assert.Equal(HttpStatusCode.Forbidden, (await Raw(await app.NewUser(), $"stalls/{stall}/voice", wav)).StatusCode);
    }

    [Theory]
    [InlineData(25000, 0, false, 25000)] [InlineData(25000, 0.3, false, 22500)] [InlineData(25000, 0.6, false, 20000)] [InlineData(25000, 0.9, true, 17500)] [InlineData(28000, 0, true, 25000)] [InlineData(5000, 0.3, false, 4500)] [InlineData(100, 0.3, false, 100)]
    public void Markdown_steps(double price, double left, bool damaged, double want) => Assert.Equal((decimal)want, MarkdownService.Price((decimal)price, (decimal)left, damaged));

    [Fact]
    public async Task Markdown_from_history_then_old_price_comes_back()
    {
        var (o, stall) = await app.NewStall(); var phone = "0976" + Random.Shared.Next(100000, 999999); var staff = await app.SignUp("Nhân viên", phone); await o.Ok(HttpMethod.Post, $"stalls/{stall}/members", new AddMemberRequest { Phone = phone });
        async Task<Guid> New(string n, decimal stock, bool fresh = true)
        {
            var id = (await o.Post<StallProductDto>($"stalls/{stall}/products", new SaveProductRequest { Name = n, CategoryId = app.CategoryId, Price = 25000, CostPrice = 21000, StockMode = StockMode.Quantity, Fresh = fresh })).Product.Id;
            await o.Ok(HttpMethod.Post, $"products/{id}/stock", new StockMovementRequest { Type = StockMovementType.Receive, Quantity = stock }); return id;
        }
        Guid much = await New("Dư nhiều", 40), dry = await New("Hàng khô", 40, false), few = await New("Sắp hết", 40); var url = $"stalls/{stall}/markdowns";
        Assert.Empty((await o.Get<MarkdownListDto>(url)).Items);
        // offset sao cho "bây giờ" là giữa trưa: các lượt bán giả lùi đúng số ngày cộng thêm vài giờ về phía tối
        var offset = 720 - (int)DateTime.UtcNow.TimeOfDay.TotalMinutes;
        for (var d = 1; d <= 4; d++) await o.Post<SaleDto>($"stalls/{stall}/sales", new CreateSaleRequest { SecondsAgo = d * 86400 - 7200, Items = [new() { ProductId = much, Quantity = 2, UnitPrice = 25000 }, new() { ProductId = few, Quantity = 9, UnitPrice = 25000 }, new() { ProductId = dry, Quantity = 1, UnitPrice = 1 }] });
        var r = await o.Get<MarkdownListDto>($"{url}?offset={offset}");
        Assert.Equal(4, r.Days); var m = Assert.Single(r.Items); Assert.Equal((much, 20000m, 32m, 2m, true), (m.ProductId, m.Suggested, m.Quantity!.Value, m.Expected!.Value, m.BelowCost));
        Assert.False((await staff.Get<MarkdownListDto>($"{url}?offset={offset}")).Items.Single().BelowCost); // nhân viên không được suy ra giá vốn
        await o.Ok(HttpMethod.Put, $"stalls/{stall}/products/{few}/damaged", new SetActiveRequest { IsActive = true });
        Assert.Contains((await o.Get<MarkdownListDto>($"{url}?offset={offset}")).Items, i => i.ProductId == few && i.Damaged);

        await o.Fails(HttpStatusCode.Conflict, HttpMethod.Post, url, new ApplyMarkdownRequest { ProductId = much, Price = 25000 }, "not_lower");
        await (await app.NewUser()).Fails(HttpStatusCode.Forbidden, HttpMethod.Post, url, new ApplyMarkdownRequest { ProductId = much, Price = 1000 });
        foreach (var v in new[] { 20000, 18000 }) await staff.Ok(HttpMethod.Post, url, new ApplyMarkdownRequest { ProductId = much, Price = v });
        async Task<(decimal, decimal?)> Now() { var p = (await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage")).Single(p => p.Product.Id == much); return (p.Product.Price, p.PriceBefore); }
        Assert.Equal((18000m, (decimal?)25000m), await Now());
        await o.Ok(HttpMethod.Post, $"stalls/{stall}/products/daily", new DailyUpdateRequest { Items = [new() { ProductId = much, Price = 18000 }] }); Assert.Equal((18000m, (decimal?)25000m), await Now());
        await o.Ok(HttpMethod.Post, url + "/end", new EndMarkdownsRequest { ProductIds = [much], Restore = true }); Assert.Equal((25000m, null), await Now());
    }
}
