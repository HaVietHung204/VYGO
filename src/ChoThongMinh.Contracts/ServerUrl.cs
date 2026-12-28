using System.Net;
using System.Net.Sockets;

namespace ChoThongMinh.Contracts;

public static class ServerUrl
{
    /// <summary>Sửa địa chỉ người dùng gõ. Ngoài mạng nội bộ thì bắt buộc HTTPS, vì mật khẩu đi qua đường này. Null là không dùng được.</summary>
    public static string? Clean(string? text)
    {
        var s = (text ?? "").Trim(); if (s == "") return null;
        if (!s.Contains("://")) s = (Local(s.Split('/')[0].Split(':')[0]) ? "http://" : "https://") + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || u.Host == "" || u.UserInfo != "") return null;
        return u.Scheme == "https" || u.Scheme == "http" && Local(u.Host) ? u.GetLeftPart(UriPartial.Authority) + "/" : null;
    }

    static bool Local(string host)
    {
        if (host == "localhost") return true;
        if (!IPAddress.TryParse(host, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = ip.GetAddressBytes(); return b[0] is 10 or 127 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] is >= 16 and <= 31;
    }
}
