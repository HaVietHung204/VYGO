using System.Security.Cryptography;

namespace ChoThongMinh.Api;

/// <summary>Mã của bản web đang phục vụ, lấy từ danh sách tệp có sẵn mã băm. Khởi động lại mà không đổi tệp thì mã không đổi.</summary>
public static class WebBuild
{
    public static string Read()
    {
        var f = Path.Combine(AppContext.BaseDirectory, "ChoThongMinh.Api.staticwebassets.endpoints.json");
        return File.Exists(f) ? Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f)))[..16] : typeof(WebBuild).Assembly.ManifestModule.ModuleVersionId.ToString("N")[..16];
    }
}
