using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using ChoThongMinh.Contracts;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;

namespace ChoThongMinh.Core.Services;

public record BackupOptions(string Connection, string Folder, string FilesDir, bool Enabled, int Keep, string? ToolsDir);

/// <summary>Mỗi ngày một tệp zip gồm toàn bộ dữ liệu và ảnh món hàng. Dùng mysqldump và mysql đi kèm MySQL.</summary>
public class BackupService(BackupOptions o, ILogger<BackupService> log) : BackgroundService
{
    const string Prefix = "chothongminh-", EndMark = "-- Dump completed";
    readonly SemaphoreSlim _one = new(1); string? _error;

    public BackupStatusDto Status() => new(o.Enabled, o.Folder, _error, Files().Select(f => new BackupDto(f.Name, f.LastWriteTimeUtc, f.Length)).ToList());
    IEnumerable<FileInfo> Files() => Directory.Exists(o.Folder) ? new DirectoryInfo(o.Folder).GetFiles(Prefix + "*.zip").OrderByDescending(f => f.Name) : [];

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!o.Enabled) return;
        try
        {
            while (true)
            {
                if (Files().FirstOrDefault() is not { } last || DateTime.UtcNow - last.LastWriteTimeUtc > TimeSpan.FromHours(23))
                    try { await Run(ct); } catch (AppException) { /* Đã ghi lỗi; một giờ sau thử lại. */ }
                await Task.Delay(TimeSpan.FromHours(1), ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    public async Task<string> Run(CancellationToken ct)
    {
        await _one.WaitAsync(ct); string? tmp = null;
        try
        {
            Directory.CreateDirectory(o.Folder);
            var name = $"{Prefix}{DateTime.Now:yyyyMMdd-HHmmss}.zip"; tmp = Path.Combine(o.Folder, name + ".tmp");
            var db = new MySqlConnectionStringBuilder(o.Connection).Database;
            await using (var file = File.Create(tmp)) using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                string tail;
                await using (var sql = zip.CreateEntry("db.sql", CompressionLevel.Fastest).Open())
                    tail = await Tool("mysqldump", ["--single-transaction", "--hex-blob", "--no-tablespaces", "--set-gtid-purged=OFF", "--default-character-set=utf8mb4", db], null, sql, ct);
                // Đứt giữa chừng thì không có dòng kết thúc: bản đó không được coi là sao lưu.
                if (!tail.Contains(EndMark)) throw new IOException("Dữ liệu xuất ra không đầy đủ.");
                if (Directory.Exists(o.FilesDir)) foreach (var f in Directory.GetFiles(o.FilesDir, "*", SearchOption.AllDirectories)) zip.CreateEntryFromFile(f, "files/" + Path.GetRelativePath(o.FilesDir, f).Replace('\\', '/'), CompressionLevel.NoCompression);
            }
            File.Move(tmp, Path.Combine(o.Folder, name)); _error = null;
            foreach (var f in Files().Skip(Math.Max(1, o.Keep)).ToList()) f.Delete();
            return name;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _error = e.Message; log.LogError(e, "Không sao lưu được"); throw new AppException(500, "backup_failed", "Không sao lưu được: " + e.Message);
        }
        finally { if (tmp is not null && File.Exists(tmp)) File.Delete(tmp); _one.Release(); }
    }

    /// <summary>Chỉ khôi phục vào cơ sở dữ liệu trống, để không bao giờ ghi đè dữ liệu đang dùng.</summary>
    public async Task Restore(string zipFile, CancellationToken ct)
    {
        if (!File.Exists(zipFile)) throw new IOException("Không thấy tệp " + zipFile);
        var cs = new MySqlConnectionStringBuilder(o.Connection);
        await using (var c = new MySqlConnection(o.Connection))
        {
            await c.OpenAsync(ct); await using var q = new MySqlCommand("select count(*) from information_schema.tables where table_schema = database()", c);
            if (Convert.ToInt64(await q.ExecuteScalarAsync(ct)) > 0) throw new IOException($"Cơ sở dữ liệu {cs.Database} đang có dữ liệu. Hãy tạo cơ sở dữ liệu trống rồi khôi phục vào đó.");
        }
        using var zip = ZipFile.OpenRead(zipFile);
        var entry = zip.GetEntry("db.sql") ?? throw new IOException("Tệp này không phải bản sao lưu của Chợ thông minh.");
        await using (var sql = entry.Open()) await Tool("mysql", ["--default-character-set=utf8mb4", cs.Database], sql, null, ct);
        var root = Path.GetFullPath(o.FilesDir) + Path.DirectorySeparatorChar;
        foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("files/") && e.Name != ""))
        {
            var to = Path.GetFullPath(Path.Combine(root, e.FullName[6..])); if (!to.StartsWith(root)) continue; // tên tệp trỏ ra ngoài thư mục
            Directory.CreateDirectory(Path.GetDirectoryName(to)!); if (!File.Exists(to)) e.ExtractToFile(to);
        }
    }

    /// <summary>Trả về đoạn cuối của kết quả. Mật khẩu đưa qua tệp tạm để không lộ trong danh sách tiến trình.</summary>
    async Task<string> Tool(string name, string[] args, Stream? input, Stream? output, CancellationToken ct)
    {
        var cs = new MySqlConnectionStringBuilder(o.Connection); var dir = Directory.CreateTempSubdirectory("ctm-").FullName; var cnf = Path.Combine(dir, "my.cnf");
        try
        {
            static string Q(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            await File.WriteAllTextAsync(cnf, $"[client]\nhost={Q(cs.Server)}\nport={cs.Port}\nuser={Q(cs.UserID)}\npassword={Q(cs.Password)}\n", ct);
            var info = new ProcessStartInfo(Find(name)) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            info.ArgumentList.Add("--defaults-extra-file=" + cnf); foreach (var a in args) info.ArgumentList.Add(a);
            using var p = Process.Start(info)!;
            using var kill = ct.Register(() => { try { p.Kill(true); } catch (InvalidOperationException) { } });
            var err = p.StandardError.ReadToEndAsync(ct); var tail = "";
            var read = Task.Run(async () =>
            {
                var buf = new byte[81920]; int n;
                while ((n = await p.StandardOutput.BaseStream.ReadAsync(buf, ct)) > 0) { if (output is not null) await output.WriteAsync(buf.AsMemory(0, n), ct); tail += Encoding.UTF8.GetString(buf, 0, n); if (tail.Length > 300) tail = tail[^300..]; }
            }, ct);
            // Lệnh dừng sớm thì ống dẫn đóng; lỗi thật nằm ở mã thoát bên dưới.
            try { if (input is not null) await input.CopyToAsync(p.StandardInput.BaseStream, ct); p.StandardInput.Close(); } catch (IOException) { }
            await read; await p.WaitForExitAsync(ct);
            return p.ExitCode == 0 ? tail : throw new IOException($"{name} báo lỗi: {(await err).Trim()}");
        }
        finally { Directory.Delete(dir, true); }
    }

    string Find(string name)
    {
        if (OperatingSystem.IsWindows()) name += ".exe";
        var dirs = new List<string>(); if (!string.IsNullOrEmpty(o.ToolsDir)) dirs.Add(o.ToolsDir);
        dirs.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries));
        var mysql = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "MySQL");
        if (OperatingSystem.IsWindows() && Directory.Exists(mysql)) dirs.AddRange(Directory.GetDirectories(mysql, "MySQL Server*").OrderDescending().Select(d => Path.Combine(d, "bin")));
        return dirs.Select(d => Path.Combine(d, name)).FirstOrDefault(File.Exists) ?? throw new IOException($"Không thấy {name}. Hãy ghi thư mục bin của MySQL vào Backup:ToolsDir.");
    }
}
