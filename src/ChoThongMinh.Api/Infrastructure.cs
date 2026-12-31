using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using ChoThongMinh.Core.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace ChoThongMinh.Api;

public class JwtIssuer : IAccessTokenIssuer
{
    public const string Issuer = "chothongminh";
    readonly int _minutes;
    public SymmetricSecurityKey Key { get; }

    /// <summary>Không cấu hình khóa thì tự sinh và cất trong App_Data (không đưa lên Git).</summary>
    public JwtIssuer(IConfiguration cfg, string dataDir)
    {
        _minutes = cfg.GetValue("Jwt:Minutes", 15);
        var key = cfg["Jwt:Key"];
        if (string.IsNullOrEmpty(key))
        {
            var file = Path.Combine(dataDir, "jwt.key");
            if (!File.Exists(file)) File.WriteAllText(file, Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
            key = File.ReadAllText(file);
        }
        if (key.Length < 32) throw new InvalidOperationException("Jwt:Key phải dài từ 32 ký tự.");
        Key = new(System.Text.Encoding.UTF8.GetBytes(key));
    }

    public (string Token, DateTime ExpiresAt) Issue(Guid userId)
    {
        var exp = DateTime.UtcNow.AddMinutes(_minutes);
        var t = new JwtSecurityToken(Issuer, Issuer, [new Claim("sub", userId.ToString())], expires: exp, signingCredentials: new(Key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(t), exp);
    }
}

public class DiskFileStore(string dir) : IFileStore
{
    public async Task<string> Save(Stream content, string extension, CancellationToken ct)
    {
        var name = Guid.NewGuid().ToString("N") + extension;
        await using var f = File.Create(Path.Combine(dir, name));
        await content.CopyToAsync(f, ct);
        return "/files/" + name;
    }
    public void Delete(string url)
    {
        if (!url.StartsWith("/files/")) return;
        try { File.Delete(Path.Combine(dir, Path.GetFileName(url))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Đang có người xem ảnh cũ: để lại, không ảnh hưởng gì. */ }
    }
}

/// <summary>Mọi lỗi trả về ProblemDetails có "code" cố định và "detail" tiếng Việt.</summary>
public class ErrorHandler(ILogger<ErrorHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, code, msg) = ex switch
        {
            AppException a => (a.Status, a.Code, a.Message),
            DbUpdateConcurrencyException => (409, "version_conflict", "Dữ liệu vừa được sửa ở máy khác. Hãy tải lại."),
            DbUpdateException { InnerException: MySql.Data.MySqlClient.MySqlException { Number: 1062 } } => (409, "duplicate", "Dữ liệu này đã tồn tại."),
            BadHttpRequestException b => (b.StatusCode, "bad_request", b.StatusCode == 413 ? "Tệp quá lớn." : "Dữ liệu gửi lên không đúng."),
            _ => (500, "server_error", "Hệ thống gặp lỗi. Hãy thử lại.")
        };
        if (status == 500) log.LogError(ex, "Lỗi chưa xử lý ở {Path}", ctx.Request.Path);
        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = code, Detail = msg, Extensions = { ["code"] = code } }, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", ct);
        return true;
    }
}

/// <summary>Kiểm tra DataAnnotations cho mọi dữ liệu gửi lên, kể cả danh sách con.</summary>
public class ValidationFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext c, EndpointFilterDelegate next)
    {
        foreach (var a in c.Arguments)
            if (a?.GetType() is { Namespace: "ChoThongMinh.Contracts", IsClass: true }) Check(a);
        return next(c);
    }

    static void Check(object o)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(o, new(o), errors, true)) throw AppException.Invalid("validation", string.Join(" ", errors.Select(e => e.ErrorMessage)));
        foreach (var p in o.GetType().GetProperties())
            if (p.PropertyType.IsGenericType && p.GetValue(o) is System.Collections.IEnumerable list)
                foreach (var i in list) if (i is null) throw AppException.Invalid("validation", "Danh sách có dòng trống."); else Check(i);
    }
}
