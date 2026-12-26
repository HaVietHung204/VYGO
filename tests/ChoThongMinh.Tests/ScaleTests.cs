using System.Net;
using System.Net.Http.Headers;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Tests;

[Collection("app")]
public class ScaleTests(AppFixture app)
{
    static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Del = HttpMethod.Delete;
    static CreateSaleRequest Bill(params (Guid Id, decimal Q, decimal P)[] l) => new() { Items = l.Select(x => new SaleLineRequest { ProductId = x.Id, Quantity = x.Q, UnitPrice = x.P }).ToList() };
    async Task<StallProductDto> Row(Session o, Guid stall, Guid id) => (await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage")).First(p => p.Product.Id == id);

    [Fact] public void Crc_matches_standard_check_value() => Assert.Equal(0x29B1, VietQr.Crc("123456789"));

    [Fact]
    public async Task Qr_has_bank_account_amount_and_valid_crc()
    {
        var (o, stall) = await app.NewStall();
        var q = await o.Get<PaymentQrDto>($"stalls/{stall}/payment-qr?amount=20580");
        Assert.StartsWith("00020101021238", q.Payload); Assert.Contains("0010A0000007270123" + "0006970436" + "0109123456789" + "0208QRIBFTTA", q.Payload); Assert.Contains("5303704540520580" + "5802VN", q.Payload);
        Assert.Equal(VietQr.Crc(q.Payload[..^4]).ToString("X4"), q.Payload[^4..]);
        Assert.StartsWith("<svg", q.Svg);
        await o.Fails(HttpStatusCode.BadRequest, Get, $"stalls/{stall}/payment-qr?amount=0", null, "bad_amount");
        await (await app.NewUser()).Fails(HttpStatusCode.Forbidden, Get, $"stalls/{stall}/payment-qr?amount=1000");
    }

    [Fact]
    public async Task Sale_counts_money_takes_stock_and_cancel_returns_it()
    {
        var (o, stall) = await app.NewStall(); var p = (await app.NewProduct(o, stall)).Product.Id;
        await o.Ok(Post, $"products/{p}/stock", new StockMovementRequest { Quantity = 2 });
        var req = Bill((p, 0.735m, 28000), (p, 0.5m, 25001));
        var s = await o.Post<SaleDto>($"stalls/{stall}/sales", req);
        Assert.Equal((1, 20580m + 12501m), (s.Number, s.Total)); Assert.Equal([20580m, 12501m], s.Items.Select(i => i.Amount));
        Assert.Equal(s.Id, (await o.Post<SaleDto>($"stalls/{stall}/sales", req)).Id);
        Assert.Equal(0.765m, (await Row(o, stall, p)).Quantity);
        // Bán nhiều hơn sổ kho: vẫn bán, kho về 0, hủy chỉ trả đúng phần đã trừ.
        var big = await o.Post<SaleDto>($"stalls/{stall}/sales", Bill((p, 3, 28000)));
        Assert.Equal((2, 0m), (big.Number, (await Row(o, stall, p)).Quantity));
        for (var i = 0; i < 2; i++) Assert.Equal(SaleStatus.Cancelled, (await o.Post<SaleDto>($"stalls/{stall}/sales/{big.Id}/cancel", new { })).Status);
        Assert.Equal(0.765m, (await Row(o, stall, p)).Quantity);
        Assert.Equal(2, (await o.Get<Page<SaleDto>>($"stalls/{stall}/sales?from={Uri.EscapeDataString(DateTimeOffset.Now.AddHours(-1).ToString("o"))}")).Total);
        Assert.Equal(0, (await o.Get<Page<SaleDto>>($"stalls/{stall}/sales?to={Uri.EscapeDataString(DateTimeOffset.Now.AddHours(-1).ToString("o"))}")).Total);
    }

    [Fact]
    public async Task Sale_rejects_bad_input_and_other_stalls()
    {
        var (o, stall) = await app.NewStall(); var (b, other) = await app.NewStall(); var p = (await app.NewProduct(o, stall)).Product.Id; var url = $"stalls/{stall}/sales";
        await o.Fails(HttpStatusCode.BadRequest, Post, url, Bill(), "validation");
        await o.Fails(HttpStatusCode.BadRequest, Post, url, Bill((p, 0, 1000)), "validation");
        await o.Fails(HttpStatusCode.BadRequest, Post, url, Bill((p, 0.1234m, 1000)), "bad_quantity");
        await o.Fails(HttpStatusCode.BadRequest, Post, url, Bill((p, 1, 1000.5m)), "bad_price");
        await b.Fails(HttpStatusCode.Forbidden, Post, url, Bill((p, 1, 1000)));
        await b.Fails(HttpStatusCode.NotFound, Post, $"stalls/{other}/sales", Bill((p, 1, 1000)));
        var s = await o.Post<SaleDto>(url, Bill((p, 1, 1000)));
        await b.Fails(HttpStatusCode.Forbidden, Get, url); await app.Admin.Fails(HttpStatusCode.Forbidden, Get, url);
        await b.Fails(HttpStatusCode.NotFound, Post, $"stalls/{other}/sales/{s.Id}/cancel", new { });
    }

    [Fact]
    public async Task Sale_remembers_when_camera_saw_something_else()
    {
        var (o, stall) = await app.NewStall(); var (b, other) = await app.NewStall(); var p = (await app.NewProduct(o, stall, "Cà chua")).Product.Id; var q = (await app.NewProduct(o, stall, "Thịt bò")).Product.Id; var x = (await app.NewProduct(b, other, "Của quầy khác")).Product.Id;
        var r = Bill((p, 1, 1000), (p, 1, 1000), (p, 1, 1000), (p, 1, 1000)); r.Items[0].SeenProductId = q; r.Items[1].SeenProductId = p; r.Items[2].SeenProductId = x;
        Assert.Equal(["Thịt bò", null, null, null], (await o.Post<SaleDto>($"stalls/{stall}/sales", r)).Items.Select(i => i.SeenAs));
    }

    [Fact]
    public async Task Concurrent_sales_keep_numbers_and_stock_right()
    {
        var (o, stall) = await app.NewStall(); var a = (await app.NewProduct(o, stall, "A")).Product.Id; var b = (await app.NewProduct(o, stall, "B")).Product.Id;
        foreach (var p in new[] { a, b }) await o.Ok(Post, $"products/{p}/stock", new StockMovementRequest { Quantity = 100 });
        var sales = Enumerable.Range(0, 12).Select(i => o.Post<SaleDto>($"stalls/{stall}/sales", i % 2 == 0 ? Bill((a, 1, 1000), (b, 1, 1000)) : Bill((b, 1, 1000), (a, 1, 1000)))).ToList();
        var receive = Enumerable.Range(0, 8).Select(_ => o.Ok(Post, $"products/{b}/stock", new StockMovementRequest { Quantity = 1 }));
        await Task.WhenAll([.. sales, .. receive]);
        Assert.Equal(Enumerable.Range(1, 12), sales.Select(s => s.Result.Number).Order());
        Assert.Equal((88m, 96m), ((await Row(o, stall, a)).Quantity, (await Row(o, stall, b)).Quantity));
        var same = Bill((a, 1, 1000));
        Assert.Single((await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => o.Post<SaleDto>($"stalls/{stall}/sales", same)))).Select(s => s.Id).Distinct());
        Assert.Equal(87, (await Row(o, stall, a)).Quantity);
    }

    static async Task<HttpResponseMessage> Photo(Session s, string url, params byte[] image)
    {
        var q = new HttpRequestMessage(Post, "api/v1/" + url) { Content = new MultipartFormDataContent { { new ByteArrayContent(image), "file", "a.jpg" } } };
        q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Auth.AccessToken); return await s.Http.SendAsync(q);
    }

    [Fact]
    public async Task Ai_learns_from_seller_and_only_for_that_stall()
    {
        var (o, stall) = await app.NewStall(); var (b, other) = await app.NewStall();
        var a = (await app.NewProduct(o, stall, "Đỏ")).Product.Id; var c = (await app.NewProduct(o, stall, "Xanh")).Product.Id; await app.NewProduct(b, other);
        async Task<RecognitionDto> See(params byte[] img) => await (await Photo(o, $"stalls/{stall}/recognize", img)).Read<RecognitionDto>();
        Assert.Equal(0, (await See(200, 10)).LearnedProducts);
        Assert.True((await Photo(o, $"stalls/{stall}/recognize/{a}/samples", 200, 10)).IsSuccessStatusCode);
        Assert.True((await Photo(o, $"stalls/{stall}/recognize/{c}/samples", 10, 200)).IsSuccessStatusCode);
        var r = await See(190, 20); Assert.Equal((a, true, 2), (r.Items[0].ProductId, r.Items[0].Sure, r.LearnedProducts));
        Assert.False((await See(100, 100)).Items[0].Sure);
        Assert.Equal(HttpStatusCode.Forbidden, (await Photo(b, $"stalls/{stall}/recognize", 1, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Photo(b, $"stalls/{other}/recognize/{a}/samples", 1, 1)).StatusCode);
        await o.Ok(Del, $"stalls/{stall}/recognize/{a}/samples"); Assert.Equal(c, Assert.Single((await See(190, 20)).Items).ProductId);
    }

    [Fact]
    public async Task Dishes_follow_market_goods_people_and_budget()
    {
        var url = $"markets/{app.MarketId}/dishes";
        var goods = (await app.Admin.Get<Page<ProductDto>>($"markets/{app.MarketId}/products?q=khổ qua")).Items.First(p => p.StallCode == "A01");
        var d = await app.Admin.Get<List<DishDto>>($"{url}?have={goods.Id}&people=4&stallId={goods.StallId}");
        Assert.StartsWith("Khổ qua", d[0].Items[0].Name); Assert.True(d[0].Items[0].InBill); Assert.Equal(d[0].Cost, d[0].Items.Sum(i => i.Cost));
        var eight = (await app.Admin.Get<List<DishDto>>($"{url}?have={goods.Id}&people=8&stallId={goods.StallId}")).First(x => x.Name == d[0].Name);
        Assert.Equal(d[0].Items[0].Quantity * 2, eight.Items[0].Quantity);
        Assert.All(await app.Admin.Get<List<DishDto>>($"{url}?budget=50000"), x => Assert.True(x.Cost <= 50000));
        await app.Admin.Fails(HttpStatusCode.BadRequest, Get, url + "?people=0", null, "bad_people");
        // Tên nguyên liệu viết sai trong bảng món sẽ lộ ở đây.
        foreach (var n in ChoThongMinh.Core.Services.DishService.IngredientNames) Assert.Contains((await app.Admin.Get<Page<CatalogProductDto>>("catalog/products?size=100&q=" + Uri.EscapeDataString(n))).Items, c => c.Name == n);
    }
}

/// <summary>Thay mô hình thật: hai byte đầu của "ảnh" thành một véc-tơ hai chiều.</summary>
public class FakeEmbedder : ChoThongMinh.Core.Services.IImageEmbedder
{
    public string Model => "gia-lap";
    public Task<float[]> Embed(byte[] b, CancellationToken ct) { var n = MathF.Sqrt(b[0] * b[0] + b[1] * b[1]); return Task.FromResult(new[] { b[0] / n, b[1] / n }); }
}
