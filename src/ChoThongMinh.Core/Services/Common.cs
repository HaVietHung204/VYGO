using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

/// <summary>Lỗi nghiệp vụ có thông báo cho người dùng đọc. Code là khóa cố định để app xử lý.</summary>
public class AppException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
    public static AppException NotFound(string what) => new(404, "not_found", $"Không tìm thấy {what}.");
    public static AppException Forbidden() => new(403, "forbidden", "Bạn không có quyền làm việc này.");
    public static AppException Unauthorized() => new(401, "unauthorized", "Bạn cần đăng nhập.");
    public static AppException Conflict(string code, string message) => new(409, code, message);
    public static AppException Invalid(string code, string message) => new(400, code, message);
}

/// <summary>Người đang gọi. Lớp API điền vào từ mã đăng nhập.</summary>
public class CurrentUser { public Guid? Id { get; set; } }

/// <summary>Kiểm tra quyền. Vai trò đọc từ cơ sở dữ liệu mỗi yêu cầu nên thu hồi có hiệu lực ngay.</summary>
public class Access(AppDb db, CurrentUser current)
{
    List<UserRole>? _roles;
    public Guid UserId => current.Id ?? throw AppException.Unauthorized();

    async Task<List<UserRole>> Roles()
    {
        var id = UserId;
        if (_roles is null)
        {
            if (!await db.Users.AnyAsync(u => u.Id == id && u.IsActive)) throw AppException.Unauthorized();
            _roles = await db.UserRoles.AsNoTracking().Where(r => r.UserId == id).ToListAsync();
        }
        return _roles;
    }

    public async Task RequireUser() => await Roles();
    public async Task<bool> IsAdmin() => current.Id is not null && (await Roles()).Any(r => r.Role == Role.SystemAdmin);
    public async Task RequireAdmin() { await Roles(); if (!await IsAdmin()) throw AppException.Forbidden(); }

    public async Task<bool> IsManager(Guid marketId) =>
        await IsAdmin() || current.Id is not null && (await Roles()).Any(r => r.Role == Role.MarketManager && r.MarketId == marketId);
    public async Task RequireManager(Guid marketId) { await Roles(); if (!await IsManager(marketId)) throw AppException.Forbidden(); }

    public async Task<bool> IsOwner(Guid stallId) => current.Id is not null && (await Roles()).Any(r => r.Role == Role.StallOwner && r.StallId == stallId);
    public async Task<bool> IsMember(Guid stallId) => current.Id is not null && (await Roles()).Any(r => r.Role is Role.StallOwner or Role.StallStaff && r.StallId == stallId);
    public async Task RequireOwner(Guid stallId) { await Roles(); if (!await IsOwner(stallId)) throw AppException.Forbidden(); }
    /// <summary>Cố ý không cho ban quản lý hay quản trị viên vào: số liệu riêng của quầy chỉ quầy thấy.</summary>
    public async Task RequireMember(Guid stallId) { await Roles(); if (!await IsMember(stallId)) throw AppException.Forbidden(); }

    public void Audit(string action, object target, string detail = "", Guid? marketId = null) =>
        db.AuditLogs.Add(new() { UserId = current.Id, MarketId = marketId, Action = action, TargetId = target.ToString() ?? "", Detail = detail.Length > 2000 ? detail[..2000] : detail });
}

public static class Paging
{
    public static async Task<Page<T>> ToPage<T>(this IQueryable<T> q, int page, int size)
    {
        page = Math.Clamp(page, 1, 100_000); size = Math.Clamp(size, 1, 100);
        return new(await q.Skip((page - 1) * size).Take(size).ToListAsync(), await q.CountAsync(), page, size);
    }
    /// <summary>Tìm theo từng từ, không phân biệt dấu.</summary>
    public static IQueryable<T> WhereWords<T>(this IQueryable<T> q, string? text, Func<string, System.Linq.Expressions.Expression<Func<T, bool>>> match)
    {
        foreach (var w in Texts.Searchable(text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(8)) q = q.Where(match(w));
        return q;
    }
}
