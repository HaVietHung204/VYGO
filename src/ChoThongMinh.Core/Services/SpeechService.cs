using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;
using Whisper.net;

namespace ChoThongMinh.Core.Services;

/// <summary>Đổi tiếng nói thành chữ. Đầu vào: âm thanh 16 kHz một kênh, giá trị từ -1 đến 1. hint: các từ có thể gặp, giúp nghe đúng tên món.</summary>
public interface ISpeechModel { Task<string> Read(float[] samples, string? hint, CancellationToken ct); }

/// <summary>Whisper large-v3-turbo (MIT) chạy bằng CPU ngay trên máy. Lần đầu tự tải 574 MB, sau đó không cần mạng.</summary>
public sealed class WhisperSpeech(string dir) : ISpeechModel, IDisposable
{
    const string Url = "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-large-v3-turbo-q5_0.bin";
    const string Sha = "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2";
    readonly SemaphoreSlim _gate = new(1); WhisperFactory? _factory; Task? _download;
    string File => Path.Combine(dir, "whisper-large-v3-turbo-q5.bin");

    async Task Download()
    {
        Directory.CreateDirectory(dir); var tmp = File + ".tmp";
        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        await using (var f = System.IO.File.Create(tmp)) await using (var s = await http.GetStreamAsync(Url)) await s.CopyToAsync(f);
        await using (var f = System.IO.File.OpenRead(tmp))
            if (!Convert.ToHexString(await SHA256.HashDataAsync(f)).Equals(Sha, StringComparison.OrdinalIgnoreCase)) throw new HttpRequestException("Tệp mô hình không đúng mã kiểm tra.");
        System.IO.File.Move(tmp, File, true);
    }

    public async Task<string> Read(float[] samples, string? hint, CancellationToken ct)
    {
        await _gate.WaitAsync(ct); // mỗi lúc một câu, vì mỗi câu đã dùng nhiều nhân CPU
        try
        {
            if (_factory is null)
            {
                if (!System.IO.File.Exists(File))
                {
                    // Tải ngầm để khách không phải chờ; lần sau bấm là dùng được.
                    if (_download is null or { IsFaulted: true }) { var failed = _download is not null; _download = Task.Run(Download); if (failed) throw new AppException(503, "speech_not_ready", "Chưa tải được mô hình nghe. Kiểm tra mạng của máy chủ, máy đang thử tải lại."); }
                    if (!_download.IsCompletedSuccessfully) throw new AppException(503, "speech_not_ready", "Máy đang tải mô hình nghe lần đầu (574 MB). Vài phút nữa hãy thử lại.");
                }
                _factory = WhisperFactory.FromPath(File);
            }
            var b = _factory.CreateBuilder().WithLanguage("vi").WithThreads(Math.Min(8, Environment.ProcessorCount)).WithNoContext();
            if (hint is not null) b.WithPrompt(hint);
            await using var p = b.Build();
            var text = new StringBuilder();
            await foreach (var s in p.ProcessAsync(samples, ct)) if (s.NoSpeechProbability < 0.6f) text.Append(s.Text);
            return text.ToString().Trim();
        }
        finally { _gate.Release(); }
    }
    public void Dispose() { _factory?.Dispose(); _gate.Dispose(); }
}

public class SpeechService(AppDb db, Access access, ISpeechModel model)
{
    public async Task<string> Read(byte[] wav, CancellationToken ct)
    {
        await access.RequireUser();
        return await Hear(wav, null, ct);
    }

    /// <summary>Người bán nói tên món và giá. Chỉ hiểu câu nói, không tự đổi gì.</summary>
    public async Task<VoiceCommandDto> Command(Guid stallId, byte[] wav, CancellationToken ct)
    {
        await access.RequireMember(stallId);
        var list = (await db.StallProducts.AsNoTracking().Where(p => p.StallId == stallId && p.IsActive).OrderBy(p => p.Name).Select(p => new { p.Id, p.Name, Aliases = p.CatalogProduct == null ? "" : p.CatalogProduct.Aliases }).ToListAsync(ct)).Select(p => (p.Id, p.Name, p.Aliases)).ToList();
        if (list.Count == 0) throw AppException.Conflict("no_products", "Quầy chưa có món nào.");
        return VoiceCommand.Parse(await Hear(wav, Hint(list.Select(p => p.Name)), ct), list);
    }
    /// <summary>Câu mẫu viết số bằng chữ, để máy nghe viết theo cách đó. Viết chữ số thì "hai lăm nghìn" hay thành "2, 5.000".</summary>
    static string Hint(IEnumerable<string> names)
    {
        var all = names.ToList(); var list = string.Join(", ", all); if (list.Length > 300) list = list[..300];
        return $"Các món: {list}. {all[0]} ba mươi mốt nghìn, {all[^1]} bốn mươi ba nghìn một ký, sáu bó bảy nghìn.";
    }

    async Task<string> Hear(byte[] wav, string? hint, CancellationToken ct)
    {
        var s = Samples(wav);
        // Whisper hay bịa chữ khi nghe khoảng lặng, nên chặn trước.
        if (s.Length < 16000 * 3 / 10 || Math.Sqrt(s.Average(x => (double)x * x)) < 0.002) throw AppException.Invalid("no_speech", "Chưa nghe rõ. Hãy nói gần micro hơn.");
        // Nói ngay khi vừa bấm thì âm đầu hay bị nghe sai; chèn nửa giây im lặng phía trước.
        var text = await model.Read([.. new float[8000], .. s], hint, ct);
        return text.Any(char.IsLetterOrDigit) ? text.Length > 500 ? text[..500] : text : throw AppException.Invalid("no_speech", "Chưa nghe rõ. Hãy nói gần micro hơn.");
    }

    /// <summary>Chỉ nhận WAV 16-bit, 16 kHz, một kênh, tối đa 30 giây.</summary>
    public static float[] Samples(byte[] b)
    {
        static AppException Bad() => AppException.Invalid("bad_audio", "Âm thanh phải là WAV 16-bit, 16 kHz, một kênh.");
        if (b.Length < 44 || !b.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !b.AsSpan(8, 4).SequenceEqual("WAVE"u8)) throw Bad();
        var ok = false;
        for (var i = 12; i + 8 <= b.Length;)
        {
            var len = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(i + 4)); var d = b.AsSpan(i + 8);
            if (b.AsSpan(i, 4).SequenceEqual("fmt "u8) && d.Length >= 16)
                ok = BinaryPrimitives.ReadInt16LittleEndian(d) == 1 && BinaryPrimitives.ReadInt16LittleEndian(d[2..]) == 1 && BinaryPrimitives.ReadInt32LittleEndian(d[4..]) == 16000 && BinaryPrimitives.ReadInt16LittleEndian(d[14..]) == 16;
            else if (b.AsSpan(i, 4).SequenceEqual("data"u8))
            {
                var n = (int)Math.Min(len, (uint)d.Length) / 2;
                if (!ok) throw Bad();
                if (n > 16000 * 30) throw AppException.Invalid("too_long", "Mỗi lần nói tối đa 30 giây.");
                var r = new float[n];
                for (var k = 0; k < n; k++) r[k] = BinaryPrimitives.ReadInt16LittleEndian(d[(k * 2)..]) / 32768f;
                return r;
            }
            var next = i + 8L + len + (len & 1);
            if (next > b.Length) break;
            i = (int)next;
        }
        throw Bad();
    }
}
