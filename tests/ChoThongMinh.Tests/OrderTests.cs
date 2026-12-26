using System.Net;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Tests;

[Collection("app")]
public class OrderTests(AppFixture app)
{
    static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post;
    CreateOrderRequest Cart(params (Guid Id, decimal Q)[] l) => new() { MarketId = app.MarketId, Name = "Chị Lan", Phone = "0900", Items = l.Select(x => new OrderLineRequest { ProductId = x.Id, Quantity = x.Q }).ToList() };
    static SaleLineRequest Line(Guid id, decimal q, decimal p) => new() { ProductId = id, Quantity = q, UnitPrice = p };
    async Task<(Session O, Guid Stall, Guid P)> Seller(string name, decimal price, StockMode mode = StockMode.StatusOnly) { var (o, s) = await app.NewStall(); return (o, s, (await app.NewProduct(o, s, name, price, mode)).Product.Id); }
    static OrderPartDto Part(OrderDto o, Guid stall) => o.Parts.Single(p => p.StallId == stall);

    [Fact]
    public async Task Order_goes_through_two_stalls_to_paid()
    {
        var a = await Seller("Cà chua", 20000, StockMode.Quantity); var b = await Seller("Thịt bò", 200000); var c = await app.NewUser();
        await a.O.Ok(Post, $"products/{a.P}/stock", new StockMovementRequest { Quantity = 5 });
        var req = Cart((a.P, 0.3m), (b.P, 0.4m), (a.P, 0.2m));
        var o = await c.Post<OrderDto>("orders", req);
        Assert.Equal((90000m, 2), (o.Total, o.Parts.Count)); Assert.Equal(0.5m, Assert.Single(Part(o, a.Stall).Items).Quantity);
        Assert.Equal(o.Id, (await c.Post<OrderDto>("orders", req)).Id);
        // Mỗi quầy chỉ thấy phần của mình.
        var mine = Assert.Single(await a.O.Get<List<StallOrderDto>>($"stalls/{a.Stall}/orders")); Assert.Equal((o.Number, a.Stall, "Chị Lan"), (mine.Number, mine.Part.StallId, mine.Name));
        var pa = Part(o, a.Stall).Id; var pb = Part(o, b.Stall).Id;
        await c.Fails(HttpStatusCode.Conflict, Get, $"orders/{o.Id}/parts/{pa}/payment-qr", null, "not_packed");

        // Quầy A cân sẵn hơi lố, khách thấy tiền thật và quét mã.
        await a.O.Ok(Post, $"stalls/{a.Stall}/orders/{pa}/pack", new PackOrderRequest { Items = [Line(a.P, 0.52m, 20000)] });
        await a.O.Ok(Post, $"stalls/{a.Stall}/orders/{pa}/pack", new PackOrderRequest { Items = [Line(a.P, 0.51m, 20000)] });
        o = await c.Get<OrderDto>($"orders/{o.Id}"); Assert.Equal((OrderPartStatus.Packed, 10200m), (Part(o, a.Stall).Status, Part(o, a.Stall).Total)); Assert.Equal(0.51m, Assert.Single(Part(o, a.Stall).Packed).Quantity); Assert.Equal(90200m, o.Total);
        var qr = await c.Get<PaymentQrDto>($"orders/{o.Id}/parts/{pa}/payment-qr"); Assert.Equal(10200m, qr.Amount); Assert.StartsWith($"DON {o.Number} QUAY", qr.Note); Assert.True(qr.Note.Length <= 25);
        await c.Fails(HttpStatusCode.Conflict, Post, $"orders/{o.Id}/cancel?partId={pa}", new { }, "cannot_cancel");

        var bill = new CreateSaleRequest { OrderPartId = pa, Items = [Line(a.P, 0.51m, 20000)] };
        var sale = await a.O.Post<SaleDto>($"stalls/{a.Stall}/sales", bill); Assert.Equal(sale.Id, (await a.O.Post<SaleDto>($"stalls/{a.Stall}/sales", bill)).Id);
        await a.O.Fails(HttpStatusCode.Conflict, Post, $"stalls/{a.Stall}/sales", new CreateSaleRequest { OrderPartId = pa, Items = bill.Items }, "order_closed");
        await b.O.Post<SaleDto>($"stalls/{b.Stall}/sales", new CreateSaleRequest { OrderPartId = pb, Items = [Line(b.P, 0.4m, 190000)] });
        o = await c.Get<OrderDto>($"orders/{o.Id}"); Assert.All(o.Parts, p => Assert.Equal(OrderPartStatus.Paid, p.Status)); Assert.Equal(10200m + 76000m, o.Total);
        Assert.Empty(await a.O.Get<List<StallOrderDto>>($"stalls/{a.Stall}/orders"));
        Assert.Equal(4.49m, (await a.O.Get<List<StallProductDto>>($"stalls/{a.Stall}/products/manage"))[0].Quantity);

        // Hủy hóa đơn thì đơn chờ trả tiền lại, kho được trả.
        await a.O.Ok(Post, $"stalls/{a.Stall}/sales/{sale.Id}/cancel", new { });
        Assert.Equal(OrderPartStatus.Packed, Assert.Single(await a.O.Get<List<StallOrderDto>>($"stalls/{a.Stall}/orders")).Part.Status);
        await a.O.Post<SaleDto>($"stalls/{a.Stall}/sales", new CreateSaleRequest { OrderPartId = pa, Items = bill.Items });
        Assert.Equal(1, (await c.Get<Page<OrderDto>>("orders")).Total);
    }

    [Fact]
    public async Task Cancel_and_reject_only_touch_their_part()
    {
        var a = await Seller("Rau", 10000); var b = await Seller("Cá", 90000); var c = await app.NewUser();
        var o = await c.Post<OrderDto>("orders", Cart((a.P, 1), (b.P, 1)));
        await b.O.Fails(HttpStatusCode.BadRequest, Post, $"stalls/{b.Stall}/orders/{Part(o, b.Stall).Id}/reject", new RejectOrderRequest(), "validation");
        await b.O.Ok(Post, $"stalls/{b.Stall}/orders/{Part(o, b.Stall).Id}/reject", new RejectOrderRequest { Reason = "Hết cá" });
        o = await c.Post<OrderDto>($"orders/{o.Id}/cancel", new { });
        Assert.Equal((OrderPartStatus.Cancelled, OrderPartStatus.Rejected, "Hết cá", 0m), (Part(o, a.Stall).Status, Part(o, b.Stall).Status, Part(o, b.Stall).Reason, o.Total));
        await a.O.Fails(HttpStatusCode.Conflict, Post, $"stalls/{a.Stall}/orders/{Part(o, a.Stall).Id}/pack", new PackOrderRequest { Items = [Line(a.P, 1, 10000)] }, "order_closed");
        await a.O.Fails(HttpStatusCode.Conflict, Post, $"stalls/{a.Stall}/sales", new CreateSaleRequest { OrderPartId = Part(o, a.Stall).Id, Items = [Line(a.P, 1, 10000)] }, "order_closed");
        Assert.Equal(0, (await a.O.Get<Page<SaleDto>>($"stalls/{a.Stall}/sales")).Total);
    }

    [Fact]
    public async Task Others_cannot_see_or_touch_an_order()
    {
        var a = await Seller("Rau", 10000); var b = await Seller("Cá", 90000); var c = await app.NewUser(); var x = await app.NewUser();
        var req = Cart((a.P, 1)); var o = await c.Post<OrderDto>("orders", req); var pa = Part(o, a.Stall).Id;
        await x.Fails(HttpStatusCode.NotFound, Get, $"orders/{o.Id}"); await x.Fails(HttpStatusCode.NotFound, Post, $"orders/{o.Id}/cancel", new { }); await x.Fails(HttpStatusCode.NotFound, Get, $"orders/{o.Id}/parts/{pa}/payment-qr");
        await x.Fails(HttpStatusCode.Conflict, Post, "orders", req, "request_reused");
        await b.O.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{a.Stall}/orders"); await app.Admin.Fails(HttpStatusCode.Forbidden, Get, $"stalls/{a.Stall}/orders");
        await b.O.Fails(HttpStatusCode.NotFound, Post, $"stalls/{b.Stall}/orders/{pa}/reject", new RejectOrderRequest { Reason = "x" });
        await b.O.Fails(HttpStatusCode.NotFound, Post, $"stalls/{b.Stall}/sales", new CreateSaleRequest { OrderPartId = pa, Items = [Line(b.P, 1, 90000)] });
        var at = Cart((b.P, 1)); at.AtStallId = a.Stall; await x.Fails(HttpStatusCode.Forbidden, Post, "orders", at);
        await a.O.Post<OrderDto>("orders", at); Assert.Equal(0, (await a.O.Get<Page<OrderDto>>("orders")).Total);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.CreateClient().GetAsync("api/v1/orders")).StatusCode);
    }

    [Fact]
    public async Task Bad_carts_are_refused()
    {
        var a = await Seller("Rau", 10000); var c = await app.NewUser();
        var egg = await a.O.Post<StallProductDto>($"stalls/{a.Stall}/products", new SaveProductRequest { Name = "Trứng", CategoryId = app.CategoryId, Price = 3500, Unit = Unit.Piece });
        await c.Fails(HttpStatusCode.BadRequest, Post, "orders", Cart(), "validation"); await c.Fails(HttpStatusCode.NotFound, Post, "orders", Cart((Guid.NewGuid(), 1)));
        await c.Fails(HttpStatusCode.BadRequest, Post, "orders", Cart((egg.Product.Id, 1.5m)), "bad_quantity");
        await a.O.Ok(HttpMethod.Put, $"products/{a.P}/availability", new SetAvailabilityRequest { Availability = Availability.OutOfStock }); await c.Fails(HttpStatusCode.Conflict, Post, "orders", Cart((a.P, 1)), "sold_out");
        await a.O.Ok(HttpMethod.Put, $"stalls/{a.Stall}/open", new SetStallOpenRequest { IsOpen = false }); await c.Fails(HttpStatusCode.Conflict, Post, "orders", Cart((egg.Product.Id, 1)), "stall_closed");
    }

    [Fact]
    public async Task Concurrent_orders_get_distinct_numbers_and_limit_holds()
    {
        var a = await Seller("Rau", 10000); var b = await Seller("Cá", 90000); var c = await app.NewUser();
        var all = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => c.Post<OrderDto>("orders", i % 2 == 0 ? Cart((a.P, 1), (b.P, 1)) : Cart((b.P, 1), (a.P, 1)))));
        Assert.Equal(10, all.Select(o => o.Number).Distinct().Count());
        await c.Fails(HttpStatusCode.Conflict, Post, "orders", Cart((a.P, 1)), "too_many_orders");
        // Khách hủy đúng lúc quầy cân: chỉ một bên thắng.
        var race = all.Select(async o =>
        {
            var pack = a.O.Send(Post, $"stalls/{a.Stall}/orders/{Part(o, a.Stall).Id}/pack", new PackOrderRequest { Items = [Line(a.P, 1, 10000)] });
            var cancel = c.Send(Post, $"orders/{o.Id}/cancel?partId={Part(o, a.Stall).Id}", new { });
            Assert.True((await pack).IsSuccessStatusCode ^ (await cancel).IsSuccessStatusCode, $"{pack.Result.StatusCode} {cancel.Result.StatusCode}");
        });
        await Task.WhenAll(race);
    }
}
