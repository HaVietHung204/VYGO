using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChoThongMinh.Tests;

/// <summary>AI giả: trả đúng câu đã đặt sẵn và nhớ lại những gì được hỏi.</summary>
public class FakeAssistant : IAssistantModel
{
    public string Answer = "{}", System = "", User = ""; public byte[]? Image;
    public Task<string> Ask(string system, string user, byte[]? jpeg, object schema, CancellationToken ct) { JsonSerializer.Serialize(schema); (System, User, Image) = (system, user, jpeg); return Task.FromResult(Answer); }
}

[Collection("app")]
public class AssistantTests(AppFixture app)
{
    // Ảnh PNG 1x1 thật.
    static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    static async Task<HttpResponseMessage> Send(Session s, string url, string? text, byte[]? image)
    {
        var f = new MultipartFormDataContent(); if (text is not null) f.Add(new StringContent(text), "text"); if (image is not null) f.Add(new ByteArrayContent(image), "file", "a.png");
        var q = new HttpRequestMessage(HttpMethod.Post, "api/v1/" + url) { Content = f }; q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Auth.AccessToken); return await s.Http.SendAsync(q);
    }

    [Fact]
    public async Task Server_checks_money_and_forbidden_food_itself()
    {
        var url = $"markets/{app.MarketId}/assistant"; var cost = (await app.Admin.Get<List<DishDto>>($"markets/{app.MarketId}/dishes")).SelectMany(d => d.Items).First(i => i.Name == "Cà chua").Product!;
        app.Ai.Answer = """
            {"message":"Dạ em gợi ý.","people":4,"budget":60000,"avoid":["Tôm sú","Món bịa"],"seen":["cà chua"],"dishes":[
             {"name":"Tôm rim","howTo":"x","items":[{"name":"Tôm sú","quantity":0.1}]},
             {"name":"Trứng cà chua","howTo":"x","items":[{"name":"Cà chua","quantity":0.4},{"name":"Trứng gà","quantity":2.2},{"name":"Vàng miếng","quantity":1}]},
             {"name":"Bò xào","howTo":"x","items":[{"name":"Thịt bò","quantity":50}]}]}
            """;
        var r = await (await Send(app.Admin, url, "4 người, dị ứng tôm, 60 nghìn", Png)).Read<AssistantReplyDto>();
        Assert.Equal(["Tôm sú"], r.Avoid);
        var d = Assert.Single(r.Dishes); Assert.Equal("Trứng cà chua", d.Name);
        Assert.Equal([("Cà chua", 0.4m), ("Trứng gà", 3m)], d.Items.Select(i => (i.Name, i.Quantity)));
        Assert.Equal(d.Items.Sum(i => SaleMath.Amount(i.Quantity, i.Product!.Price)), r.Total); Assert.True(r.Total <= 60000);
        Assert.Contains("Bò xào", r.Note);
        Assert.StartsWith("Cà chua", cost.Name); Assert.Contains("Cà chua, kg", app.Ai.System); Assert.Contains("dị ứng tôm", app.Ai.User);
        Assert.Equal([0xFF, 0xD8, 0xFF], app.Ai.Image![..3]); // luôn chuyển sang JPEG
    }

    [Fact]
    public async Task Bad_requests_and_bad_answers_are_clear()
    {
        var url = $"markets/{app.MarketId}/assistant";
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(app.Admin, url, "  ", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(app.Admin, url, new string('a', 501), null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(app.Admin, url, "x", "không phải ảnh"u8.ToArray())).StatusCode);
        app.Ai.Answer = "{ hỏng"; Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Send(app.Admin, url, "x", null)).StatusCode);
        app.Ai.Answer = "{}"; Assert.Empty((await (await Send(app.Admin, url, "x", null)).Read<AssistantReplyDto>()).Dishes);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.CreateClient().PostAsync("api/v1/" + url, new MultipartFormDataContent { { new StringContent("x"), "text" } })).StatusCode);
    }

    [Fact]
    public async Task Photo_analysis_maps_to_own_products_only()
    {
        var (o, stall) = await app.NewStall(); var (b, _) = await app.NewStall(); var p = (await app.NewProduct(o, stall, "Cà pháo")).Product.Id; var url = $"stalls/{stall}/analyze";
        app.Ai.Answer = """{"item":"Cà pháo","count":7,"condition":"Trắng, còn cuống xanh.","damaged":false}""";
        Assert.Equal(new PhotoAnalysisDto(p, "Cà pháo", 7, "Trắng, còn cuống xanh.", false), await (await Send(o, url, null, Png)).Read<PhotoAnalysisDto>());
        app.Ai.Answer = """{"what":"xe máy","item":"Xe máy","count":-3,"condition":"?","damaged":true}""";
        Assert.Equal(new PhotoAnalysisDto(null, "xe máy", null, "?", true), await (await Send(o, url, null, Png)).Read<PhotoAnalysisDto>());
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(b, url, null, Png)).StatusCode);
    }

    [Fact]
    public async Task Ollama_off_gives_a_readable_error()
    {
        var m = new OllamaModel(new HttpClient { BaseAddress = new Uri("http://localhost:1/") }, "x", NullLogger<OllamaModel>.Instance);
        Assert.Equal("ai_not_ready", (await Assert.ThrowsAsync<AppException>(() => m.Ask("", "", null, new { }, default))).Code);
    }
}
