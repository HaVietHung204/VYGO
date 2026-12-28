using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.ScaleAgent;

/// <summary>Đóng gói và kiểm tra bản cập nhật. Khóa bí mật chỉ nằm ở máy lập trình, máy chủ không có, nên máy chủ bị chiếm cũng không đưa được mã lạ vào cân.</summary>
public static class Release
{
    public const string Exe = "ChoThongMinh.ScaleAgent", VersionFile = "version.txt";
    public static string Platform => (OperatingSystem.IsWindows() ? "win-" : OperatingSystem.IsMacOS() ? "osx-" : "linux-") + RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
    /// <summary>Bản cài đầu tiên không có version.txt.</summary>
    public static string VersionOf(string dir) { var f = Path.Combine(dir, VersionFile); return File.Exists(f) ? File.ReadAllText(f).Trim() : "1.0.0"; }
    public static bool Newer(string a, string b) => Version.TryParse(a, out var x) && Version.TryParse(b, out var y) && x > y;

    // Ký cả số bản và loại máy, để không ai lấy gói cũ rồi gắn số bản mới.
    static byte[] Signed(string version, string platform, string sha) => Encoding.UTF8.GetBytes($"chothongminh-can|{version}|{platform}|{sha}");
    public static string NewKey(string file)
    {
        if (File.Exists(file)) throw new IOException($"Đã có {file}. Không ghi đè: mất khóa cũ là các cân đã cài không nhận bản mới nữa.");
        using var k = ECDsa.Create(ECCurve.NamedCurves.nistP256); File.WriteAllText(file, k.ExportPkcs8PrivateKeyPem());
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        return Convert.ToBase64String(k.ExportSubjectPublicKeyInfo());
    }

    public static bool Verify(string publicKey, string version, string platform, string sha, string signature)
    {
        try { using var k = ECDsa.Create(); k.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _); return k.VerifyData(Signed(version, platform, sha), Convert.FromBase64String(signature), HashAlgorithmName.SHA256); }
        catch (Exception e) when (e is FormatException or CryptographicException) { return false; }
    }

    /// <summary>Gói là tệp zip gồm release.json và app.zip.</summary>
    public static string Pack(string folder, string version, string platform, string keyFile, string output)
    {
        if (!Version.TryParse(version, out var v) || v.ToString() != version) throw new IOException("Số bản phải có dạng 1.2.0.");
        if (!File.Exists(Path.Combine(folder, Exe + (platform.StartsWith("win") ? ".exe" : "")))) throw new IOException($"Không thấy {Exe} cho {platform} trong {folder}. Hãy chạy dotnet publish trước.");
        var app = Path.GetTempFileName();
        try
        {
            using (var f = File.Create(app)) using (var zip = new ZipArchive(f, ZipArchiveMode.Create))
            {
                // Cấu hình và các bản đã tải là của từng cân, không đóng vào gói.
                foreach (var x in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    var name = Path.GetRelativePath(folder, x).Replace('\\', '/');
                    if (name is not ("scale.json" or VersionFile) && !name.StartsWith("versions/")) zip.CreateEntryFromFile(x, name);
                }
                using var w = new StreamWriter(zip.CreateEntry(VersionFile).Open()); w.Write(version);
            }
            string sha; using (var f = File.OpenRead(app)) sha = Convert.ToHexStringLower(SHA256.HashData(f));
            using var k = ECDsa.Create(); k.ImportFromPem(File.ReadAllText(keyFile));
            var info = new ReleaseInfo(version, platform, sha, Convert.ToBase64String(k.SignData(Signed(version, platform, sha), HashAlgorithmName.SHA256)));
            var to = Path.Combine(output, $"can-{version}-{platform}.zip");
            using var pack = new ZipArchive(File.Create(to), ZipArchiveMode.Create);
            using (var w = pack.CreateEntry("release.json").Open()) JsonSerializer.Serialize(w, info, JsonSerializerOptions.Web);
            pack.CreateEntryFromFile(app, "app.zip", CompressionLevel.NoCompression); return to;
        }
        finally { File.Delete(app); }
    }
}
