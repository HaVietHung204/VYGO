using System.IO.Ports;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ChoThongMinh.Contracts;
using ChoThongMinh.ScaleAgent;

// Đọc số từ cân thật qua cổng COM rồi đưa cho màn hình cân trên cùng máy.
//   dotnet run --project src/ChoThongMinh.ScaleAgent                    đọc cân theo scale.json
//   dotnet run --project src/ChoThongMinh.ScaleAgent -- --fake COM5     giả làm cân, gửi số ra COM5 (dùng cặp cổng COM ảo để thử)
//   ... -- --config đường-dẫn\scale.json                                đọc cài đặt ở chỗ khác; bộ cài dùng cách này
//   ... -- --new-key khoa.pem                                           tạo khóa ký bản cập nhật, in ra khóa công khai
//   ... -- --pack thư-mục-publish 1.1.0 win-x64 khoa.pem                đóng gói bản cập nhật để tải lên trang Quản trị
static class App
{
    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args is ["--fake", var port]) { await Fake(port); return 0; }

        try
        {
            if (args is ["--new-key", var keyFile]) { Console.WriteLine($"Khóa công khai, ghi vào PublicKey trong scale.json:\n{Release.NewKey(keyFile)}\nCất {keyFile} thật kỹ và sao lưu. Đừng đưa lên máy chủ hay git."); return 0; }
            if (args is ["--pack", var folder, var version, var platform, var key]) { Console.WriteLine("Đã tạo " + Release.Pack(folder, version, platform, key, ".")); return 0; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or ArgumentException) { Console.Error.WriteLine(e.Message); return 1; }

        var child = args is ["--child", _]; var configFile = child || args is ["--config", _] ? Path.GetFullPath(args[1]) : Path.Combine(AppContext.BaseDirectory, "scale.json"); if (child || args is ["--config", _]) args = [];
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
        builder.Configuration.AddJsonFile(configFile, true).AddCommandLine(args);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var cfg = builder.Configuration.Get<ScaleSettings>() ?? new();
        if (!child && cfg.Server != "" && Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService())
        {
            var host = Host.CreateApplicationBuilder(); host.Services.AddWindowsService(o => o.ServiceName = "ChoThongMinhCan").AddHostedService(_ => new KeeperService(new Keeper(cfg, AppContext.BaseDirectory, configFile)));
            await host.Build().RunAsync(); return 0;
        }
        if (!child && cfg.Server != "")
        {
            using var stop = new CancellationTokenSource(); Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
            using var term = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGTERM, c => { c.Cancel = true; stop.Cancel(); });
            await new Keeper(cfg, AppContext.BaseDirectory, configFile).Run(stop.Token); return 0;
        }
        builder.Host.UseWindowsService(o => o.ServiceName = "ChoThongMinhCan"); builder.WebHost.UseUrls(cfg.Listen); var running = Release.VersionOf(AppContext.BaseDirectory);
        var app = builder.Build(); var reader = new ScaleReader(cfg, TimeProvider.System);
        app.UseWebSockets();
        app.MapGet("/", () => Results.Text($"Cổng: {cfg.Port}, {cfg.Baud}\nCác cổng trên máy: {string.Join(", ", SerialPort.GetPortNames())}\nĐang đọc: {Show(reader.Current)}\nDòng cuối cân gửi: \"{reader.LastLine}\"\n\nTải lại trang để xem số mới.", "text/plain", Encoding.UTF8));
        app.MapGet("/health", () => new AgentHealth(running, reader.Current.Error, reader.IdleSeconds));
        app.Map("/ws", async (HttpContext c) =>
        {
            if (!c.WebSockets.IsWebSocketRequest || !cfg.Origins.Contains(c.Request.Headers.Origin.ToString().TrimEnd('/'))) { c.Response.StatusCode = 403; return; }
            using var ws = await c.WebSockets.AcceptWebSocketAsync();
            var closed = ws.ReceiveAsync(new byte[16], app.Lifetime.ApplicationStopping); ScaleMessage? last = null; var idle = 0;
            try
            {
                while (ws.State == WebSocketState.Open && !closed.IsCompleted)
                {
                    var m = reader.Current;
                    if (m != last || ++idle >= 8) { last = m; idle = 0; await ws.SendAsync(JsonSerializer.SerializeToUtf8Bytes(m, JsonSerializerOptions.Web), WebSocketMessageType.Text, true, app.Lifetime.ApplicationStopping); }
                    await Task.Delay(50, app.Lifetime.ApplicationStopping);
                }
            }
            catch (Exception e) when (e is WebSocketException or OperationCanceledException) { /* Màn hình đã đóng hoặc chương trình đang tắt. */ }
            try { await closed; } catch (Exception e) when (e is WebSocketException or OperationCanceledException) { }
        });
        _ = Task.Run(() => Read(cfg, reader, app.Lifetime.ApplicationStopping));
        // Chương trình giữ đóng đầu vào khi muốn tắt, hoặc khi chính nó bị tắt.
        if (child) _ = Task.Run(async () => { await Console.In.ReadToEndAsync(); app.Lifetime.StopApplication(); });
        Console.WriteLine($"Đọc cân ở {cfg.Port}. Mở {cfg.Listen} để kiểm tra. Bấm Ctrl+C để tắt.");
        await app.RunAsync(); return 0;
    }

    static string Show(ScaleMessage m) => m.Error ?? $"{m.Kg:0.000} kg, {(m.Stable ? "đã đứng" : "đang dao động")}";

    static async Task Read(ScaleSettings cfg, ScaleReader reader, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var p = new SerialPort(cfg.Port, cfg.Baud, Enum.Parse<Parity>(cfg.Parity, true), cfg.DataBits, Enum.Parse<StopBits>(cfg.StopBits, true)) { ReadTimeout = 300, WriteTimeout = 500 };
                p.Open(); p.DiscardInBuffer(); reader.Fault("Đã mở cổng, đang chờ cân gửi số."); var buf = new byte[256]; var asked = 0L;
                while (!ct.IsCancellationRequested)
                {
                    if (cfg.Ask != "" && Environment.TickCount64 - asked >= cfg.AskEveryMs) { p.Write(cfg.Ask); asked = Environment.TickCount64; }
                    try { var n = p.Read(buf, 0, buf.Length); if (n > 0) reader.Feed(buf.AsSpan(0, n)); else await Task.Delay(20, ct); }
                    catch (TimeoutException) { /* Cân đang im: ScaleReader tự báo khi quá lâu. */ }
                }
            }
            catch (OperationCanceledException) { return; }
            // Rút dây USB, sai tên cổng, chương trình khác đang giữ cổng: báo rồi tự thử lại.
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
            {
                reader.Fault($"Không mở được cổng {cfg.Port}. Kiểm tra dây và tên cổng trong scale.json.");
                Console.WriteLine($"{DateTime.Now:HH:mm:ss} {e.Message}");
                try { await Task.Delay(2000, ct); } catch (OperationCanceledException) { return; }
            }
        }
    }

    static async Task Fake(string port)
    {
        using var p = new SerialPort(port, 9600) { NewLine = "\r\n" }; p.Open();
        var target = 0m; var now = 0m; Console.WriteLine($"Đang giả làm cân ở {port}. Gõ số kg rồi Enter, ví dụ 0.5. Gõ 0 để nhấc hàng ra.");
        _ = Task.Run(() => { while (Console.ReadLine() is { } s) if (decimal.TryParse(s.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture, out var v)) target = v; });
        while (true)
        {
            var still = now == target; now = Math.Abs(target - now) < 0.02m ? target : Math.Round(now + (target - now) / 2, 3);
            p.WriteLine($"{(still ? "ST" : "US")},GS,{(now < 0 ? '-' : '+')}{Math.Abs(now).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture),7}kg"); await Task.Delay(100);
        }
    }
}

sealed class KeeperService(Keeper keeper) : BackgroundService { protected override Task ExecuteAsync(CancellationToken ct) => keeper.Run(ct); }
