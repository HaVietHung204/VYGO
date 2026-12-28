using System.Runtime.InteropServices;
using System.Security.Cryptography;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;

namespace ChoThongMinh.Core.Services;

/// <summary>Biến ảnh thành dãy số đặc trưng, độ dài bằng 1. Ảnh giống nhau thì dãy số gần nhau.</summary>
public interface IImageEmbedder { string Model { get; } Task<float[]> Embed(byte[] image, CancellationToken ct); }

/// <summary>DINOv2-small (Apache 2.0) chạy bằng CPU ngay trên máy. Lần đầu tự tải tệp 24 MB, sau đó không cần mạng.</summary>
public sealed class DinoEmbedder(string dir) : IImageEmbedder, IDisposable
{
    const string Url = "https://huggingface.co/Xenova/dinov2-small/resolve/c2bb04a51fab207c420665f1946016107bffc701/onnx/model_quantized.onnx";
    const string Sha = "3afdc8bc63b50558d6e5770f5b799bb82455c2311183a2de43803f343a29d917";
    const int Size = 224;
    static readonly float[] Mean = [0.485f, 0.456f, 0.406f], Std = [0.229f, 0.224f, 0.225f];
    readonly SemaphoreSlim _gate = new(1); InferenceSession? _session;
    public string Model => "dinov2-small-q8";

    async Task<InferenceSession> Session(CancellationToken ct)
    {
        if (_session is not null) return _session;
        await _gate.WaitAsync(ct);
        try
        {
            if (_session is not null) return _session;
            var file = Path.Combine(dir, Model + ".onnx");
            if (!File.Exists(file))
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
                var data = await http.GetByteArrayAsync(Url, ct);
                if (!Convert.ToHexString(SHA256.HashData(data)).Equals(Sha, StringComparison.OrdinalIgnoreCase)) throw new HttpRequestException("Tệp mô hình không đúng mã kiểm tra.");
                Directory.CreateDirectory(dir);
                await File.WriteAllBytesAsync(file + ".tmp", data, ct); File.Move(file + ".tmp", file, true);
            }
            return _session = new InferenceSession(file);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new AppException(503, "ai_not_ready", "Chưa tải được mô hình AI. Kiểm tra mạng của máy chủ rồi thử lại.");
        }
        finally { _gate.Release(); }
    }

    public async Task<float[]> Embed(byte[] image, CancellationToken ct)
    {
        var input = Pixels(image);
        var s = await Session(ct);
        return await Task.Run(() =>
        {
            using var r = s.Run([NamedOnnxValue.CreateFromTensor(s.InputNames[0], input)]);
            var all = r[0].AsTensor<float>(); var v = new float[all.Dimensions[2]]; // điểm đầu tiên tóm tắt cả ảnh
            for (var i = 0; i < v.Length; i++) v[i] = all[0, 0, i];
            var n = MathF.Sqrt(v.Sum(x => x * x));
            for (var i = 0; i < v.Length; i++) v[i] /= n;
            return v;
        }, ct);
    }

    static DenseTensor<float> Pixels(byte[] image)
    {
        using var codec = SKCodec.Create(new MemoryStream(image));
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > 40_000_000) throw AppException.Invalid("bad_image", "Ảnh không đọc được hoặc quá lớn.");
        using var src = SKBitmap.Decode(codec) ?? throw AppException.Invalid("bad_image", "Ảnh không đọc được.");
        // Cạnh ngắn về 256 rồi cắt giữa 224, đúng cách mô hình được huấn luyện.
        var side = Math.Min(src.Width, src.Height) * (Size / 256f); float x0 = (src.Width - side) / 2, y0 = (src.Height - side) / 2;
        using var bmp = new SKBitmap(new SKImageInfo(Size, Size, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var c = new SKCanvas(bmp)) using (var img = SKImage.FromBitmap(src))
        {
            c.Clear(SKColors.White);
            c.DrawImage(img, new SKRect(x0, y0, x0 + side, y0 + side), new SKRect(0, 0, Size, Size), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }
        var px = bmp.GetPixelSpan(); var t = new DenseTensor<float>([1, 3, Size, Size]); var b = t.Buffer.Span;
        for (var i = 0; i < Size * Size; i++) for (var ch = 0; ch < 3; ch++) b[ch * Size * Size + i] = (px[i * 4 + ch] / 255f - Mean[ch]) / Std[ch];
        return t;
    }
    public void Dispose() { _session?.Dispose(); _gate.Dispose(); }
}

/// <summary>Đặc trưng ảnh của các quầy đã đồng ý chia sẻ, giữ trong bộ nhớ 10 phút để không đọc lại ở mỗi lần cân.</summary>
public class SharedLearning
{
    const int PerProduct = 40; readonly System.Collections.Concurrent.ConcurrentDictionary<(string Model, Guid Catalog), (DateTime At, List<(Guid Stall, float[] V)> Items)> _cache = new();
    int _age;
    public void Clear() { Interlocked.Increment(ref _age); _cache.Clear(); }
    public async Task<List<(Guid Stall, float[] V)>> Get(AppDb db, string model, Guid catalog, CancellationToken ct)
    {
        if (_cache.TryGetValue((model, catalog), out var c) && DateTime.UtcNow - c.At < TimeSpan.FromMinutes(10)) return c.Items;
        var age = _age;
        var rows = await db.ProductSamples.AsNoTracking().Where(s => s.Model == model && s.StallProduct.CatalogProductId == catalog && s.StallProduct.Stall.ShareLearning && s.StallProduct.Stall.Status == StallStatus.Active)
            .OrderByDescending(s => s.CreatedAt).Take(PerProduct).Select(s => new { s.StallId, s.Vector }).ToListAsync(ct);
        var items = rows.Select(r => (r.StallId, MemoryMarshal.Cast<byte, float>(r.Vector).ToArray())).ToList();
        if (age == _age) _cache[(model, catalog)] = (DateTime.UtcNow, items);
        return items;
    }
}

/// <summary>Mỗi quầy tự dạy AI bằng chính hàng của mình: người bán chọn món là một lần dạy.</summary>
public class RecognitionService(AppDb db, Access access, IImageEmbedder ai, SharedLearning shared)
{
    // Đo bằng lệnh --measure trên 150 ảnh của 15 loại rau củ. Gặp món chưa dạy, mức 0.5 chọn bừa khoảng 25%, mức 0.65 còn 3% đến 9% tùy số ảnh đã dạy. Cần đo lại bằng ảnh ở chợ thật.
    const int MaxSamples = 40, EnoughOwn = 3; const double SureAt = 0.5, SureAtUnknown = 0.65, SureGap = 0.12;

    /// <summary>Xếp hạng các món theo độ giống. Sure: đủ chắc để cân tự chọn. all: quầy đã dạy hết các món; chưa thì phải giống hơn hẳn mới tự chọn, vì hàng trên cân có thể là món AI chưa biết. Bộ đo AI dùng đúng hàm này nên số đo ra là số của màn hình cân.</summary>
    public static (List<(T Key, double Score)> Ranked, bool Sure) Rank<T>(float[] photo, IEnumerable<KeyValuePair<T, List<float[]>>> learned, bool all)
    {
        // Trung bình 3 ảnh giống nhất để một ảnh dạy nhầm không kéo sai kết quả.
        var r = learned.Select(g => (g.Key, Score: g.Value.Select(x => Dot(photo, x)).OrderDescending().Take(3).Average())).OrderByDescending(x => x.Score).ToList();
        return (r, r.Count > 0 && r[0].Score >= (all ? SureAt : SureAtUnknown) && (r.Count == 1 || r[0].Score - r[1].Score >= SureGap));
    }

    public async Task<RecognitionDto> Recognize(Guid stallId, byte[] image, CancellationToken ct)
    {
        await access.RequireMember(stallId);
        var samples = await db.ProductSamples.AsNoTracking().Where(s => s.StallId == stallId && s.Model == ai.Model && s.StallProduct.IsActive)
            .Select(s => new { s.StallProductId, s.StallProduct.Name, s.Vector }).ToListAsync(ct);
        var own = samples.GroupBy(s => s.StallProductId).ToDictionary(g => g.Key, g => g.Select(s => MemoryMarshal.Cast<byte, float>(s.Vector).ToArray()).ToList());
        var names = samples.DistinctBy(s => s.StallProductId).ToDictionary(s => s.StallProductId, s => s.Name);
        var pool = own.ToDictionary(x => x.Key, x => x.Value.ToList());
        var goods = 0;
        // Món quầy chưa dạy đủ thì mượn thêm từ các quầy đồng ý chia sẻ, khớp theo danh mục chuẩn.
        foreach (var p in await db.StallProducts.AsNoTracking().Where(p => p.StallId == stallId && p.IsActive).Select(p => new { p.Id, p.Name, p.CatalogProductId }).ToListAsync(ct))
        {
            goods++; if (p.CatalogProductId is not { } catalog || own.TryGetValue(p.Id, out var mine) && mine.Count >= EnoughOwn) continue;
            var more = (await shared.Get(db, ai.Model, catalog, ct)).Where(x => x.Stall != stallId).Select(x => x.V).ToList();
            if (more.Count == 0) continue;
            names[p.Id] = p.Name; pool[p.Id] = [.. mine ?? [], .. more];
        }
        if (pool.Count == 0) return new([], 0, []);
        var v = await ai.Embed(image, ct);
        var (ranked, sure) = Rank(v, pool, pool.Count >= goods);
        var top = ranked.Take(3).Select((x, i) => new RecognizedDto(x.Key, names[x.Key], Math.Round(Math.Clamp(x.Score, 0, 1), 3), i == 0 && sure)).ToList();
        return new(top, ranked.Count, own.Keys.ToList());
    }

    static double Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b) { if (a.Length != b.Length) return 0; double s = 0; for (var i = 0; i < a.Length; i++) s += a[i] * b[i]; return s; }

    async Task RequireProduct(Guid stallId, Guid productId)
    {
        await access.RequireMember(stallId);
        if (!await db.StallProducts.AnyAsync(p => p.Id == productId && p.StallId == stallId)) throw AppException.NotFound("món hàng");
    }

    public async Task Learn(Guid stallId, Guid productId, byte[] image, CancellationToken ct)
    {
        await RequireProduct(stallId, productId);
        var v = await ai.Embed(image, ct);
        db.ProductSamples.Add(new() { StallId = stallId, StallProductId = productId, Model = ai.Model, Vector = MemoryMarshal.AsBytes(v.AsSpan()).ToArray() });
        await db.SaveChangesAsync(ct);
        // Giữ ảnh mới nhất: hàng và ánh sáng thay đổi theo mùa.
        var old = await db.ProductSamples.Where(s => s.StallProductId == productId).OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).Select(s => s.Id).Skip(MaxSamples).Take(1000).ToListAsync(ct);
        if (old.Count > 0) await db.ProductSamples.Where(s => old.Contains(s.Id)).ExecuteDeleteAsync(ct);
    }

    /// <summary>Dạy nhầm thì xóa để dạy lại.</summary>
    public async Task Forget(Guid stallId, Guid productId) { await RequireProduct(stallId, productId); await db.ProductSamples.Where(s => s.StallProductId == productId).ExecuteDeleteAsync(); }
}
