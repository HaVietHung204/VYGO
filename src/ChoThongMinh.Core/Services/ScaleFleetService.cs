using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

public record ReleaseFolder(string Path);

/// <summary>Các máy cân và bản cập nhật của chương trình đọc cân. Chữ ký do từng cân tự kiểm; máy chủ chỉ giữ và phát.</summary>
public class ScaleFleetService(AppDb db, Access access, ReleaseFolder folder)
{
    static string Hash(string key) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)));
    static bool Newer(string a, string b) => Version.TryParse(a, out var x) && (!Version.TryParse(b, out var y) || x > y);
    string FileOf(Guid id) => Path.Combine(folder.Path, id.ToString("N") + ".zip");

    // ---- Quản trị ----
    public async Task<List<ScaleDeviceDto>> Devices()
    {
        await access.RequireAdmin();
        return await db.ScaleDevices.AsNoTracking().OrderBy(d => d.Name).Select(d => new ScaleDeviceDto(d.Id, d.Name, d.Pilot, d.Version, d.Platform, d.SeenAt, d.Error, d.Note)).ToListAsync();
    }

    public async Task<ScaleKeyDto> Add(SaveScaleDeviceRequest r)
    {
        await access.RequireAdmin(); var key = NewKey(); var d = new ScaleDevice { Name = r.Name.Trim(), Pilot = r.Pilot, KeyHash = Hash(key) };
        db.Add(d); access.Audit("scale.add", d.Id, d.Name); await db.SaveChangesAsync(); return new(d.Id, key);
    }
    static string NewKey() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));

    public async Task Update(Guid id, SaveScaleDeviceRequest r) { var d = await Device(id); (d.Name, d.Pilot) = (r.Name.Trim(), r.Pilot); access.Audit("scale.update", id, d.Name); await db.SaveChangesAsync(); }
    /// <summary>Lộ khóa hoặc thay máy: khóa cũ hết dùng được ngay.</summary>
    public async Task<ScaleKeyDto> ChangeKey(Guid id) { var d = await Device(id); var key = NewKey(); d.KeyHash = Hash(key); access.Audit("scale.key", id, d.Name); await db.SaveChangesAsync(); return new(id, key); }
    public async Task Delete(Guid id) { var d = await Device(id); db.Remove(d); access.Audit("scale.delete", id, d.Name); await db.SaveChangesAsync(); }
    async Task<ScaleDevice> Device(Guid id) { await access.RequireAdmin(); return await db.ScaleDevices.FindAsync(id) ?? throw AppException.NotFound("cân"); }

    public async Task<List<ScaleReleaseDto>> Releases()
    {
        await access.RequireAdmin(); var devices = await db.ScaleDevices.AsNoTracking().Select(d => new { d.Version, d.Platform }).ToListAsync();
        return (await db.ScaleReleases.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync())
            .Select(r => new ScaleReleaseDto(r.Id, r.Version, r.Platform, r.Size, r.Stage, r.CreatedAt, devices.Count(d => d.Version == r.Version && d.Platform == r.Platform))).ToList();
    }

    public async Task Upload(Stream file, CancellationToken ct)
    {
        await access.RequireAdmin(); Directory.CreateDirectory(folder.Path);
        var bad = AppException.Invalid("bad_release", "Tệp này không phải gói cập nhật. Hãy tạo bằng lệnh --pack của chương trình đọc cân.");
        var tmp = Path.Combine(folder.Path, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            ReleaseInfo info; string sha; long size;
            try
            {
                using var zip = new ZipArchive(file, ZipArchiveMode.Read);
                await using (var s = (zip.GetEntry("release.json") ?? throw bad).Open()) info = await JsonSerializer.DeserializeAsync<ReleaseInfo>(s, JsonSerializerOptions.Web, ct) ?? throw bad;
                var app = zip.GetEntry("app.zip") ?? throw bad;
                await using (var s = app.Open()) await using (var f = File.Create(tmp)) await s.CopyToAsync(f, ct);
                await using (var f = File.OpenRead(tmp)) { sha = Convert.ToHexStringLower(await SHA256.HashDataAsync(f, ct)); size = f.Length; }
            }
            catch (Exception e) when (e is InvalidDataException or JsonException or ArgumentOutOfRangeException) { throw bad; } // tệp quá ngắn thì thư viện zip báo ArgumentOutOfRange
            if (sha != info.Sha256 || !Version.TryParse(info.Version, out var v) || v.ToString() != info.Version || info.Platform is not { Length: > 0 and <= 30 } || info.Signature is not { Length: > 0 and <= 200 }) throw bad;
            if (await db.ScaleReleases.AnyAsync(x => x.Version == info.Version && x.Platform == info.Platform, ct)) throw AppException.Conflict("release_exists", $"Đã có bản {info.Version} cho {info.Platform}. Hãy đóng gói với số bản mới.");
            var r = new ScaleRelease { Version = info.Version, Platform = info.Platform, Sha256 = sha, Signature = info.Signature, Size = size };
            File.Move(tmp, FileOf(r.Id)); db.Add(r); access.Audit("scale.release", r.Id, $"{r.Version} {r.Platform}"); await db.SaveChangesAsync(ct);
        }
        finally { File.Delete(tmp); }
    }

    /// <summary>Muốn phát cho mọi cân thì phải có ít nhất một cân đã chạy ổn bản đó.</summary>
    public async Task SetStage(Guid id, ReleaseStage stage)
    {
        await access.RequireAdmin(); var r = await db.ScaleReleases.FindAsync(id) ?? throw AppException.NotFound("bản cập nhật");
        if (!Enum.IsDefined(stage)) throw AppException.Invalid("bad_stage", "Cách phát không đúng.");
        if (stage == ReleaseStage.All && !await db.ScaleDevices.AnyAsync(d => d.Version == r.Version && d.Platform == r.Platform)) throw AppException.Conflict("not_tried", "Chưa có cân nào chạy ổn bản này. Hãy phát cho cân thử trước.");
        r.Stage = stage; access.Audit("scale.stage", id, $"{r.Version} {r.Platform}: {stage}"); await db.SaveChangesAsync();
    }

    // ---- Cân gọi ----
    async Task<ScaleDevice> ByKey(string? key) => key is { Length: > 0 and < 200 } && Hash(key) is var h && await db.ScaleDevices.SingleOrDefaultAsync(d => d.KeyHash == h) is { } d ? d : throw new AppException(401, "bad_scale_key", "Khóa của cân không đúng.");
    async Task<List<ScaleRelease>> Allowed(ScaleDevice d) => await db.ScaleReleases.AsNoTracking().Where(r => r.Platform == d.Platform && (r.Stage == ReleaseStage.All || r.Stage == ReleaseStage.Pilot && d.Pilot)).ToListAsync();

    public async Task<ScaleHeartbeatReply> Heartbeat(string? key, ScaleHeartbeat h)
    {
        var d = await ByKey(key); (d.Version, d.Platform, d.Error, d.Note, d.SeenAt) = (h.Version, h.Platform, h.Error, h.Note, DateTime.UtcNow); await db.SaveChangesAsync();
        var r = (await Allowed(d)).Where(r => Newer(r.Version, d.Version)).OrderByDescending(r => Version.Parse(r.Version)).FirstOrDefault();
        return new(r is null ? null : new(r.Id, r.Version, r.Sha256, r.Signature, r.Size));
    }
    public async Task<string> Download(string? key, Guid id)
    {
        var d = await ByKey(key); if ((await Allowed(d)).All(r => r.Id != id) || !File.Exists(FileOf(id))) throw AppException.NotFound("bản cập nhật");
        return FileOf(id);
    }
}
