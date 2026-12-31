using System.Net;
using System.Net.Http.Headers;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Tests;

[Collection("app")]
public class StallTests(AppFixture app)
{
    static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Put = HttpMethod.Put, Del = HttpMethod.Delete;

    [Fact]
    public async Task Pending_stall_is_hidden_until_manager_approves()
    {
        var o = await app.NewUser(); var guest = await app.NewUser();
        var s = await o.Post<StallDetailDto>($"markets/{app.MarketId}/stalls", new SaveStallRequest { Code = "cho-duyet", Name = "Quầy mới" });
        var id = s.Stall.Id;
        Assert.Equal((StallStatus.Pending, "CHO-DUYET"), (s.Stall.Status, s.Stall.Code));
        await app.NewProduct(o, id, "Món ẩn riêng");
        await guest.Fails(HttpStatusCode.NotFound, Get, $"stalls/{id}");
        Assert.Empty((await guest.Get<Page<ProductDto>>($"markets/{app.MarketId}/products?q=mon an rieng")).Items);
        await o.Fails(HttpStatusCode.Conflict, Put, $"stalls/{id}/open", new SetStallOpenRequest { IsOpen = true }, "stall_not_active");
        await o.Fails(HttpStatusCode.Forbidden, Put, $"stalls/{id}/status", new SetStallStatusRequest { Status = StallStatus.Active });
        await app.Admin.Ok(Put, $"stalls/{id}/status", new SetStallStatusRequest { Status = StallStatus.Active });
        await guest.Ok(Get, $"stalls/{id}");
        Assert.Single((await guest.Get<Page<ProductDto>>($"markets/{app.MarketId}/products?q=mon an rieng")).Items);
        await o.Fails(HttpStatusCode.Conflict, Post, $"markets/{app.MarketId}/stalls", new SaveStallRequest { Code = "CHO-DUYET", Name = "Trùng số" }, "stall_code_taken");
    }

    [Fact]
    public async Task Market_manager_only_manages_own_market_and_cannot_see_private_numbers()
    {
        var other = await app.Admin.Post<MarketDto>("markets", new SaveMarketRequest { Code = "CHO-2", Name = "Chợ hai" });
        var (o, stall) = await app.NewStall(); var (_, far) = await app.NewStall(other.Id);
        var p = await app.NewProduct(o, stall);
        var m = await app.NewUser("Ban quản lý");
        await m.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{stall}/detail");
        await app.Admin.Ok(Post, $"users/{m.Id}/roles", new AssignRoleRequest { Role = Role.MarketManager, MarketId = app.MarketId });
        Assert.Equal("", (await m.Get<StallDetailDto>($"stalls/{stall}/detail")).BankAccount);
        await m.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{stall}/products/manage");
        await m.Fails(HttpStatusCode.Forbidden, Get, $"products/{p.Product.Id}/stock");
        await m.Fails(HttpStatusCode.Forbidden, Put, $"stalls/{far}/status", new SetStallStatusRequest { Status = StallStatus.Suspended });
        await m.Fails(HttpStatusCode.Forbidden, Post, "markets", new SaveMarketRequest { Code = "X-1", Name = "x" });
        await m.Ok(Put, $"stalls/{stall}/status", new SetStallStatusRequest { Status = StallStatus.Suspended, Note = "Kiểm tra" });
        await (await app.NewUser()).Fails(HttpStatusCode.NotFound, Get, $"stalls/{stall}");
        // Quản trị hệ thống cũng không xem được số liệu riêng của quầy.
        await app.Admin.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{stall}/products/manage");
        await app.Admin.Ok(Post, $"users/{m.Id}/roles/remove", new AssignRoleRequest { Role = Role.MarketManager, MarketId = app.MarketId });
        await m.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{stall}/detail");
    }

    [Fact]
    public async Task One_stall_cannot_touch_another()
    {
        var (a, sa) = await app.NewStall(); var (b, sb) = await app.NewStall();
        var p = (await app.NewProduct(a, sa)).Product.Id;
        await b.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{sa}/products/manage");
        await b.Fails(HttpStatusCode.Forbidden, Put, $"products/{p}/price", new SetPriceRequest { Price = 1 });
        await b.Fails(HttpStatusCode.Forbidden, Put, $"products/{p}", new SaveProductRequest { Name = "x", CategoryId = app.CategoryId, Version = 1 });
        await b.Fails(HttpStatusCode.Forbidden, Put, $"products/{p}/active", new SetActiveRequest());
        await b.Fails(HttpStatusCode.Forbidden, Post, $"products/{p}/stock", new StockMovementRequest { Quantity = 1 });
        await b.Fails(HttpStatusCode.Forbidden, Get, $"products/{p}/prices");
        await b.Fails(HttpStatusCode.Forbidden, Post, $"stalls/{sa}/members", new AddMemberRequest { Phone = b.Auth.User.Phone });
        // Không lách được bằng cách gửi món quầy khác vào danh sách của mình.
        await b.Fails(HttpStatusCode.NotFound, Post, $"stalls/{sb}/products/daily", new DailyUpdateRequest { Items = [new() { ProductId = p, Price = 1 }] });
        Assert.Equal(25000, (await a.Get<List<StallProductDto>>($"stalls/{sa}/products/manage"))[0].Product.Price);
    }

    [Fact]
    public async Task Staff_can_sell_but_not_see_cost_or_change_bank()
    {
        var (o, stall) = await app.NewStall(); var staff = await app.NewUser("Phụ quầy");
        var p = await app.NewProduct(o, stall); var id = p.Product.Id;
        await o.Fails(HttpStatusCode.NotFound, Post, $"stalls/{stall}/members", new AddMemberRequest { Phone = "0399999999" }, "user_not_found");
        await o.Ok(Post, $"stalls/{stall}/members", new AddMemberRequest { Phone = staff.Auth.User.Phone });
        await o.Fails(HttpStatusCode.Conflict, Post, $"stalls/{stall}/members", new AddMemberRequest { Phone = staff.Auth.User.Phone }, "already_member");
        Assert.Null((await staff.Get<List<StallProductDto>>($"stalls/{stall}/products/manage"))[0].CostPrice);
        // Nhân viên sửa món không làm mất giá vốn của chủ.
        await staff.Ok(Put, $"products/{id}", new SaveProductRequest { Name = "Cà chua to", CategoryId = app.CategoryId, Price = 26000, StockMode = StockMode.Quantity, Version = p.Version });
        var seen = (await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage"))[0];
        Assert.Equal((15000m, 26000m, "Cà chua to"), (seen.CostPrice, seen.Product.Price, seen.Product.Name));
        await staff.Fails(HttpStatusCode.Forbidden, Put, $"stalls/{stall}", new SaveStallRequest { Code = "X", Name = "x", BankAccount = "999" });
        await o.Ok(Del, $"stalls/{stall}/members/{staff.Id}");
        await staff.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{stall}/products/manage");
        await o.Fails(HttpStatusCode.NotFound, Del, $"stalls/{stall}/members/{o.Id}");
    }

    [Fact]
    public async Task Price_changes_are_recorded_and_stale_edit_is_refused()
    {
        var (o, stall) = await app.NewStall(); var p = await app.NewProduct(o, stall); var id = p.Product.Id;
        await o.Ok(Put, $"products/{id}/price", new SetPriceRequest { Price = 30000 });
        await o.Ok(Put, $"products/{id}/price", new SetPriceRequest { Price = 30000 });
        await o.Fails(HttpStatusCode.BadRequest, Put, $"products/{id}/price", new SetPriceRequest { Price = -1 }, "validation");
        await o.Fails(HttpStatusCode.BadRequest, Put, $"products/{id}/price", new SetPriceRequest { Price = 100.5m }, "bad_price");
        var h = Assert.Single(await o.Get<List<PriceHistoryDto>>($"products/{id}/prices"));
        Assert.Equal((25000m, 30000m, "Chủ quầy"), (h.OldPrice, h.NewPrice, h.ChangedBy));
        Assert.Equal(DateTimeKind.Utc, h.ChangedAt.Kind);
        Assert.InRange(h.ChangedAt, DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow.AddMinutes(1));
        await o.Fails(HttpStatusCode.Conflict, Put, $"products/{id}", new SaveProductRequest { Name = "x", CategoryId = app.CategoryId, Price = 1, Version = p.Version }, "version_conflict");
    }

    [Fact]
    public async Task Daily_update_is_all_or_nothing()
    {
        var (o, stall) = await app.NewStall();
        var a = (await app.NewProduct(o, stall, "Món A", mode: StockMode.StatusOnly)).Product.Id; var b = (await app.NewProduct(o, stall, "Món B")).Product.Id;
        await o.Fails(HttpStatusCode.BadRequest, Post, $"stalls/{stall}/products/daily", new DailyUpdateRequest { Items = [new() { ProductId = a, Price = 111 }, new() { ProductId = b, Price = -5 }] }, "validation");
        await o.Fails(HttpStatusCode.NotFound, Post, $"stalls/{stall}/products/daily", new DailyUpdateRequest { Items = [new() { ProductId = a, Price = 111 }, new() { ProductId = Guid.NewGuid(), Price = 5 }] });
        Assert.All(await o.Get<List<ProductDto>>($"stalls/{stall}/products"), p => Assert.Equal(25000, p.Price));
        await o.Ok(Post, $"stalls/{stall}/products/daily", new DailyUpdateRequest { Items = [new() { ProductId = a, Price = 11000, Availability = Availability.Low }, new() { ProductId = b, Availability = Availability.OutOfStock }] });
        var r = await o.Get<List<ProductDto>>($"stalls/{stall}/products");
        Assert.Equal([(11000m, Availability.Low), (25000m, Availability.OutOfStock)], r.Select(p => (p.Price, p.Availability)));
    }

    [Fact]
    public async Task Stock_tracks_balance_and_ignores_repeats()
    {
        var (o, stall) = await app.NewStall(); var id = (await app.NewProduct(o, stall)).Product.Id; var url = $"products/{id}/stock";
        var req = new StockMovementRequest { Quantity = 10.5m };
        for (var i = 0; i < 3; i++) Assert.Equal(10.5m, (await o.Post<StockMovementDto>(url, req)).BalanceAfter);
        Assert.Equal(1.5m, (await o.Post<StockMovementDto>(url, new StockMovementRequest { Type = StockMovementType.Waste, Quantity = 9 })).BalanceAfter);
        Assert.Equal(Availability.Low, (await o.Get<List<ProductDto>>($"stalls/{stall}/products"))[0].Availability);
        await o.Fails(HttpStatusCode.Conflict, Post, url, new StockMovementRequest { Type = StockMovementType.Waste, Quantity = 2 }, "not_enough_stock");
        await o.Fails(HttpStatusCode.BadRequest, Post, url, new StockMovementRequest { Type = StockMovementType.Sale, Quantity = 1 }, "sale_by_order");
        Assert.Equal(-1.5m, (await o.Post<StockMovementDto>(url, new StockMovementRequest { Type = StockMovementType.Count, Quantity = 0 })).Change);
        Assert.Equal(Availability.OutOfStock, (await o.Get<List<ProductDto>>($"stalls/{stall}/products"))[0].Availability);
        Assert.Equal(3, (await o.Get<List<StockMovementDto>>(url)).Count);
        var plain = (await app.NewProduct(o, stall, "Không đếm", mode: StockMode.StatusOnly)).Product.Id;
        await o.Fails(HttpStatusCode.Conflict, Post, $"products/{plain}/stock", new StockMovementRequest { Quantity = 1 }, "stock_not_tracked");
    }

    [Fact]
    public async Task Concurrent_stock_changes_never_lose_or_oversell()
    {
        var (o, stall) = await app.NewStall(); var id = (await app.NewProduct(o, stall)).Product.Id; var url = $"products/{id}/stock";
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => o.Ok(Post, url, new StockMovementRequest { Quantity = 1 })));
        var same = new StockMovementRequest { Quantity = 5 };
        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => o.Ok(Post, url, same)));
        Assert.Equal(25, (await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage"))[0].Quantity);
        var r = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => o.Send(Post, url, new StockMovementRequest { Type = StockMovementType.Waste, Quantity = 4 })));
        Assert.Equal(6, r.Count(x => x.IsSuccessStatusCode)); Assert.Equal(4, r.Count(x => x.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, (await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage"))[0].Quantity);
    }

    [Fact]
    public async Task Search_ignores_accents_and_knows_other_names()
    {
        async Task<List<string>> Find(string q) => (await app.Admin.Get<Page<ProductDto>>($"markets/{app.MarketId}/products?q={Uri.EscapeDataString(q)}")).Items.Select(p => p.Name).ToList();
        Assert.Contains("Cà chua", await Find("ca chua")); Assert.Contains("Cà chua", await Find("CHUA cà"));
        Assert.Contains("Khổ qua", await Find("mướp đắng")); Assert.Empty(await Find("xe máy"));
        Assert.Empty(await Find("%")); 
    }

    [Fact]
    public async Task Image_is_checked_by_content()
    {
        var (o, stall) = await app.NewStall(); var id = (await app.NewProduct(o, stall)).Product.Id;
        async Task<HttpResponseMessage> Up(byte[] b, string name)
        {
            var q = new HttpRequestMessage(Post, $"api/v1/products/{id}/image") { Content = new MultipartFormDataContent { { new ByteArrayContent(b), "file", name } } };
            q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.Auth.AccessToken); return await o.Http.SendAsync(q);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await Up("<script>"u8.ToArray(), "a.jpg")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Up([0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3], "a.jpg")).StatusCode);
        using var bmp = new SkiaSharp.SKBitmap(30, 20); using var png = bmp.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        Assert.True((await Up(png.ToArray(), "a.html")).IsSuccessStatusCode);
        var url = (await o.Get<List<ProductDto>>($"stalls/{stall}/products"))[0].ImageUrl!;
        Assert.EndsWith(".jpg", url);
        Assert.Equal("image/jpeg", (await o.Http.GetAsync(url)).Content.Headers.ContentType!.MediaType);
        // Đổi ảnh thì ảnh cũ không còn trên máy chủ.
        Assert.True((await Up(png.ToArray(), "b.png")).IsSuccessStatusCode); Assert.NotEqual("image/jpeg", (await o.Http.GetAsync(url)).Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Removed_product_disappears_but_keeps_history()
    {
        var (o, stall) = await app.NewStall(); var id = (await app.NewProduct(o, stall)).Product.Id;
        await o.Ok(Put, $"products/{id}/active", new SetActiveRequest());
        Assert.Empty(await o.Get<List<ProductDto>>($"stalls/{stall}/products"));
        Assert.Empty(await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage"));
        Assert.Single(await o.Get<List<StallProductDto>>($"stalls/{stall}/products/manage?inactive=true"));
    }
}
