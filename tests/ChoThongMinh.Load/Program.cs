using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ChoThongMinh.Contracts;
using SkiaSharp;

// Thử tải: nhiều cân cùng bán, khách cùng tìm hàng, rồi kiểm lại sổ sách. Cách chạy ở README.md, mục Thử tải.
// Chỉ chạy trên máy chủ dựng riêng với cơ sở dữ liệu trống. Máy chủ đã có tài khoản khác thì dừng ngay.
Console.OutputEncoding = System.Text.Encoding.UTF8;
string Arg(string name, string def) { var i = Array.IndexOf(args, "--" + name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : def; }
var url = Arg("url", "http://localhost:5085").TrimEnd('/') + "/api/v1/"; int scales = int.Parse(Arg("can", "50")), shoppers = int.Parse(Arg("khach", "50")), seconds = int.Parse(Arg("giay", "45")), goods = int.Parse(Arg("mon", "20"));
const string AdminPhone = "0900099999", Pass = "thutai-khong-dung-that";
var http = new HttpClient(new SocketsHttpHandler { MaxConnectionsPerServer = 2000 }) { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(60) };
var times = new ConcurrentDictionary<string, ConcurrentBag<double>>(); var errors = new ConcurrentDictionary<string, int>();

async Task<HttpResponseMessage> Send(HttpMethod m, string path, string? token, object? body, string? label = null)
{
    var q = new HttpRequestMessage(m, path) { Content = body switch { null => null, byte[] b => new MultipartFormDataContent { { new ByteArrayContent(b), "file", "can.jpg" } }, _ => JsonContent.Create(body, body.GetType()) } };
    if (token is not null) q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    var t = Stopwatch.GetTimestamp();
    var r = await http.SendAsync(q); await r.Content.LoadIntoBufferAsync();
    if (label is not null) times.GetOrAdd(label, _ => []).Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
    return r;
}
async Task<T> Call<T>(HttpMethod m, string path, string? token, object? body = null, string? label = null)
{
    var r = await Send(m, path, token, body, label);
    return r.IsSuccessStatusCode ? (await r.Content.ReadFromJsonAsync<T>())! : throw new HttpRequestException($"{path.Split('?')[0]}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
}
async Task Do(HttpMethod m, string path, string token, object? body = null) { var r = await Send(m, path, token, body); if (!r.IsSuccessStatusCode) throw new HttpRequestException($"{path}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}"); }
async Task Try(string label, Func<Task> work) { try { await work(); } catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { errors.AddOrUpdate($"{label}: {(e.Message.Length > 160 ? e.Message[..160] : e.Message)}", 1, (_, n) => n + 1); } }

if ((await Call<SetupStatusDto>(HttpMethod.Get, "auth/setup", null)).NeedsSetup) await Call<AuthResponse>(HttpMethod.Post, "auth/setup", null, new SetupRequest { FullName = "Thử tải", Phone = AdminPhone, Password = Pass, CreateSampleData = true });
var login = await Send(HttpMethod.Post, "auth/login", null, new LoginRequest { Phone = AdminPhone, Password = Pass });
if (!login.IsSuccessStatusCode) { Console.Error.WriteLine("Máy chủ này đã có dữ liệu khác. Hãy chạy một máy chủ riêng với cơ sở dữ liệu trống, xem README.md."); return 1; }
var admin = (await login.Content.ReadFromJsonAsync<AuthResponse>())!.AccessToken;
var market = (await Call<List<MarketDto>>(HttpMethod.Get, "markets", null))[0].Id; var category = (await Call<List<CategoryDto>>(HttpMethod.Get, "catalog/categories", null))[0].Id;

// ---- Dựng quầy ----
var photos = Enumerable.Range(0, goods).Select(Photo).ToArray(); var run = Random.Shared.Next(1000, 9999); var phone = 10_000_000 + run * 1000; var stalls = new ConcurrentBag<Stall>(); var watch = Stopwatch.StartNew();
Console.WriteLine($"Đang dựng {scales} quầy, mỗi quầy {goods} món…");
await Parallel.ForAsync(0, scales, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (i, _) =>
{
    var t = (await Call<AuthResponse>(HttpMethod.Post, "auth/register", null, new RegisterRequest { FullName = $"Người bán {i}", Phone = "09" + (phone + i), Password = Pass })).AccessToken;
    var id = (await Call<StallDetailDto>(HttpMethod.Post, $"markets/{market}/stalls", t, new SaveStallRequest { Code = $"T{run}-{i}", Name = $"Quầy thử {i}" })).Stall.Id;
    await Do(HttpMethod.Put, $"stalls/{id}/status", admin, new SetStallStatusRequest { Status = StallStatus.Active }); await Do(HttpMethod.Put, $"stalls/{id}/open", t, new SetStallOpenRequest { IsOpen = true });
    var ids = new List<Guid>();
    for (var k = 0; k < goods; k++)
    {
        var p = (await Call<StallProductDto>(HttpMethod.Post, $"stalls/{id}/products", t, new SaveProductRequest { Name = $"Món {k} quầy {i}", CategoryId = category, Price = 20000 + k * 500, CostPrice = 10000, StockMode = StockMode.Quantity })).Product.Id; ids.Add(p);
        await Call<StockMovementDto>(HttpMethod.Post, $"products/{p}/stock", t, new StockMovementRequest { Quantity = Stall.Start });
        await Do(HttpMethod.Post, $"stalls/{id}/recognize/{p}/samples", t, photos[k]);
    }
    stalls.Add(new(id, t, ids));
});
Console.WriteLine($"Xong sau {watch.Elapsed.TotalSeconds:0} giây. Bắt đầu bán trong {seconds} giây với {scales} cân và {shoppers} khách.");
if (Arg("cho", "") == "co") { Console.WriteLine("Bấm Enter để bắt đầu."); Console.ReadLine(); }

// ---- Bán ----
var end = DateTime.UtcNow.AddSeconds(seconds); var sold = new ConcurrentDictionary<Guid, decimal>(); var ordered = 0;
async Task Seller(Stall s)
{
    var poll = Task.Run(async () => { while (DateTime.UtcNow < end) { await Task.Delay(Random.Shared.Next(7000, 9000)); await Try("Xem đơn đặt", () => Call<List<StallOrderDto>>(HttpMethod.Get, $"stalls/{s.Id}/orders", s.Token, null, "Xem đơn đặt")); } });
    await Task.Delay(Random.Shared.Next(3000));
    while (DateTime.UtcNow < end)
    {
        var lines = new List<SaleLineRequest>();
        for (var n = Random.Shared.Next(1, 5); n > 0; n--)
        {
            // Mỗi lượt cân mất từ 2 đến 4 giây, bằng tay người bán nhanh.
            var k = Random.Shared.Next(goods); await Try("Nhận món", () => Call<RecognitionDto>(HttpMethod.Post, $"stalls/{s.Id}/recognize", s.Token, photos[k], "Nhận món"));
            lines.Add(new() { ProductId = s.Goods[k], Quantity = Random.Shared.Next(100, 2000) / 1000m, UnitPrice = 20000 + k * 500 }); await Task.Delay(Random.Shared.Next(2000, 4000));
        }
        var sale = new CreateSaleRequest { Items = lines };
        // Một phần mười số lần gửi hai lần cùng lúc, như khi mạng chập chờn: chỉ được ghi một hóa đơn.
        var twice = Random.Shared.Next(10) == 0; var ok = false;
        await Task.WhenAll(Enumerable.Range(0, twice ? 2 : 1).Select(_ => Try("Lưu hóa đơn", async () => { await Call<SaleDto>(HttpMethod.Post, $"stalls/{s.Id}/sales", s.Token, sale, "Lưu hóa đơn"); ok = true; })));
        if (ok) { Interlocked.Increment(ref s.Bills); foreach (var l in lines) sold.AddOrUpdate(l.ProductId, l.Quantity, (_, q) => q + l.Quantity); }
    }
    await poll;
}
var all = stalls.ToList(); string[] words = ["mon", "món 5", "ca", "quay 1", "rau"];
async Task Shopper(int i)
{
    await Task.Delay(Random.Shared.Next(3000));
    while (DateTime.UtcNow < end)
    {
        await Try("Khách tìm hàng", () => Call<Page<ProductDto>>(HttpMethod.Get, $"markets/{market}/products?q={Uri.EscapeDataString(words[Random.Shared.Next(words.Length)])}&inStock=true", null, null, "Khách tìm hàng"));
        await Task.Delay(Random.Shared.Next(1500, 4000));
        await Try("Gợi ý món nấu", () => Call<List<DishDto>>(HttpMethod.Get, $"markets/{market}/dishes?people=4", null, null, "Gợi ý món nấu"));
        if (Random.Shared.Next(4) == 0)
        {
            var buy = all.OrderBy(_ => Random.Shared.Next()).Take(3).Select(s => new OrderLineRequest { ProductId = s.Goods[Random.Shared.Next(goods)], Quantity = 0.5m }).ToList();
            await Try("Đặt đơn nhiều quầy", async () => { var o = await Call<OrderDto>(HttpMethod.Post, "orders", all[i % all.Count].Token, new CreateOrderRequest { MarketId = market, Name = "Khách thử", Items = buy }, "Đặt đơn nhiều quầy"); Interlocked.Increment(ref ordered); await Call<OrderDto>(HttpMethod.Post, $"orders/{o.Id}/cancel", all[i % all.Count].Token); });
        }
        await Task.Delay(Random.Shared.Next(1500, 4000));
    }
}
watch.Restart(); await Task.WhenAll([.. all.Select(Seller), .. Enumerable.Range(0, shoppers).Select(Shopper)]); var took = watch.Elapsed.TotalSeconds;

// ---- Kết quả ----
Console.WriteLine($"\n{"Việc",-22}{"Số lần",8}{"Giữa",9}{"95%",9}{"Chậm nhất",11}   (mili giây)");
foreach (var (name, bag) in times.OrderBy(t => t.Key)) { var x = bag.Order().ToArray(); Console.WriteLine($"{name,-22}{x.Length,8}{x[x.Length / 2],9:0}{x[(int)(x.Length * 0.95)],9:0}{x[^1],11:0}"); }
Console.WriteLine($"Tổng: {times.Values.Sum(b => b.Count) / took:0} yêu cầu mỗi giây, {ordered} đơn đặt.");
foreach (var (e, n) in errors.OrderByDescending(e => e.Value).Take(10)) Console.WriteLine($"LỖI {n} lần, {e}");

// Sổ phải khớp: số hóa đơn liền nhau không trùng, tồn kho bằng số nhập trừ số bán.
var wrong = 0;
await Parallel.ForEachAsync(all, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (s, _) =>
{
    var list = new List<SaleDto>(); for (var page = 1; ; page++) { var p = await Call<Page<SaleDto>>(HttpMethod.Get, $"stalls/{s.Id}/sales?size=100&page={page}", s.Token); list.AddRange(p.Items); if (list.Count >= p.Total || p.Items.Count == 0) break; }
    if (list.Count != s.Bills || !list.Select(x => x.Number).Order().SequenceEqual(Enumerable.Range(1, list.Count))) { Interlocked.Increment(ref wrong); Console.WriteLine($"SAI SỔ: quầy {s.Id} có {list.Count} hóa đơn, đúng ra {s.Bills}"); }
    foreach (var p in await Call<List<StallProductDto>>(HttpMethod.Get, $"stalls/{s.Id}/products/manage", s.Token))
        if (p.Quantity != Stall.Start - sold.GetValueOrDefault(p.Product.Id)) { Interlocked.Increment(ref wrong); Console.WriteLine($"SAI KHO: {p.Product.Name} còn {p.Quantity}, đúng ra {Stall.Start - sold.GetValueOrDefault(p.Product.Id)}"); }
});
Console.WriteLine(wrong == 0 ? $"Sổ khớp: {all.Sum(s => s.Bills)} hóa đơn, không trùng, không thiếu, kho đúng." : $"Có {wrong} chỗ sai sổ.");
return wrong == 0 && errors.IsEmpty ? 0 : 1;

static byte[] Photo(int seed)
{
    var r = new Random(seed); using var b = new SKBitmap(320, 320); using (var c = new SKCanvas(b)) { c.Clear(new SKColor((uint)r.Next() | 0xFF000000)); for (var i = 0; i < 40; i++) { using var p = new SKPaint { Color = new SKColor((uint)r.Next() | 0xFF000000) }; c.DrawCircle(r.Next(320), r.Next(320), r.Next(10, 60), p); } }
    using var d = b.Encode(SKEncodedImageFormat.Jpeg, 90); return d.ToArray();
}

class Stall(Guid id, string token, List<Guid> goods) { public const decimal Start = 100_000; public Guid Id => id; public string Token => token; public List<Guid> Goods => goods; public int Bills; }
