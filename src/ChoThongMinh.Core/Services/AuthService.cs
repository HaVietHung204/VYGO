using System.Security.Cryptography;
using System.Text;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

public interface IAccessTokenIssuer { (string Token, DateTime ExpiresAt) Issue(Guid userId); }

public class AuthService(AppDb db, Access access, IAccessTokenIssuer issuer, SampleData sample)
{
    static readonly PasswordHasher<User> Hasher = new();
    static readonly string DummyHash = Hasher.HashPassword(new(), "không dùng");
    static readonly TimeSpan RefreshLife = TimeSpan.FromDays(30);
    const int MaxFailures = 5;

    public async Task<bool> NeedsSetup() => !await db.Users.AnyAsync();

    /// <summary>Tạo quản trị viên đầu tiên. Chỉ chạy được khi chưa có tài khoản nào.</summary>
    public async Task<AuthResponse> Setup(SetupRequest r)
    {
        if (!await NeedsSetup()) throw AppException.Conflict("already_setup", "Hệ thống đã được cài đặt.");
        var user = NewUser(r);
        user.Roles.Add(new() { Role = Role.SystemAdmin });
        db.Users.Add(user);
        if (r.CreateSampleData) await sample.AddMarket(user);
        await db.SaveChangesAsync();
        return await SignIn(user);
    }

    public async Task<AuthResponse> Register(RegisterRequest r)
    {
        if (await NeedsSetup()) throw AppException.Conflict("needs_setup", "Hệ thống chưa được cài đặt lần đầu.");
        var user = NewUser(r);
        if (await db.Users.AnyAsync(u => u.Phone == user.Phone)) throw AppException.Conflict("phone_taken", "Số điện thoại này đã có tài khoản.");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return await SignIn(user);
    }

    static User NewUser(RegisterRequest r)
    {
        var u = new User { FullName = r.FullName.Trim(), Phone = Texts.NormalizePhone(r.Phone) ?? throw AppException.Invalid("bad_phone", "Số điện thoại không đúng.") };
        u.PasswordHash = Hasher.HashPassword(u, r.Password);
        return u;
    }

    public async Task<AuthResponse> Login(LoginRequest r)
    {
        var bad = new AppException(401, "bad_credentials", "Số điện thoại hoặc mật khẩu không đúng.");
        var phone = Texts.NormalizePhone(r.Phone);
        var user = phone is null ? null : await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        if (user is null) { Hasher.VerifyHashedPassword(new(), DummyHash, r.Password); throw bad; } // giữ thời gian trả lời như nhau
        if (user.LockedUntil > DateTime.UtcNow) throw new AppException(429, "locked", "Nhập sai nhiều lần. Hãy thử lại sau 15 phút.");
        var check = Hasher.VerifyHashedPassword(user, user.PasswordHash, r.Password);
        if (check == PasswordVerificationResult.Failed)
        {
            await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.FailedLogins, u => u.FailedLogins + 1));
            if (await db.Users.AnyAsync(u => u.Id == user.Id && u.FailedLogins >= MaxFailures))
                await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.FailedLogins, 0).SetProperty(u => u.LockedUntil, DateTime.UtcNow.AddMinutes(15)));
            throw bad;
        }
        if (!user.IsActive) throw new AppException(403, "account_disabled", "Tài khoản đã bị khóa.");
        user.FailedLogins = 0; user.LockedUntil = null;
        if (check == PasswordVerificationResult.SuccessRehashNeeded) user.PasswordHash = Hasher.HashPassword(user, r.Password);
        return await SignIn(user);
    }

    async Task<AuthResponse> SignIn(User user)
    {
        var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.RefreshTokens.Add(new() { UserId = user.Id, TokenHash = Hash(raw), ExpiresAt = DateTime.UtcNow + RefreshLife });
        await db.SaveChangesAsync();
        var (token, exp) = issuer.Issue(user.Id);
        return new(token, exp, raw, await Me(user.Id));
    }

    static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    /// <summary>Đổi mã làm mới. Mỗi mã dùng một lần; dùng lại mã cũ là dấu hiệu bị đánh cắp nên thu hồi tất cả.</summary>
    public async Task<AuthResponse> Refresh(string? raw)
    {
        var expired = new AppException(401, "session_expired", "Phiên đăng nhập đã hết. Hãy đăng nhập lại.");
        if (string.IsNullOrEmpty(raw)) throw expired;
        var hash = Hash(raw); var now = DateTime.UtcNow;
        var t = await db.RefreshTokens.AsNoTracking().Include(x => x.User).FirstOrDefaultAsync(x => x.TokenHash == hash);
        if (t is null || t.ExpiresAt < now || !t.User.IsActive) throw expired;
        var rotated = await db.RefreshTokens.Where(x => x.Id == t.Id && x.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.Rotated, true));
        if (rotated == 0)
        {
            t = await db.RefreshTokens.AsNoTracking().Include(x => x.User).FirstAsync(x => x.Id == t.Id);
            // Hai tab cùng làm mới một lúc là bình thường, cho qua trong 30 giây.
            if (!t.Rotated || t.RevokedAt < now.AddSeconds(-30)) { if (t.Rotated) await RevokeAll(t.UserId); throw expired; }
        }
        return await SignIn(t.User);
    }

    public async Task Logout(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return;
        var hash = Hash(raw);
        await db.RefreshTokens.Where(x => x.TokenHash == hash).ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, DateTime.UtcNow).SetProperty(x => x.Rotated, false));
    }

    // Đặt cả Rotated = false để mã vừa đổi không lọt qua khoảng cho phép 30 giây.
    Task RevokeAll(Guid userId) => db.RefreshTokens.Where(x => x.UserId == userId)
        .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, DateTime.UtcNow).SetProperty(x => x.Rotated, false));

    public async Task<MeDto> Me(Guid? id = null)
    {
        var uid = id ?? access.UserId;
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == uid && x.IsActive) ?? throw AppException.Unauthorized();
        return new(u.Id, u.Phone, u.FullName, await RolesOf(uid));
    }

    async Task<List<RoleDto>> RolesOf(Guid uid) => await db.UserRoles.Where(r => r.UserId == uid).OrderBy(r => r.Role)
        .Select(r => new RoleDto(r.Role, r.MarketId, r.StallId, r.Stall != null ? r.Stall.Name : r.Market != null ? r.Market.Name : null)).ToListAsync();

    public async Task<MeDto> UpdateProfile(UpdateProfileRequest r)
    {
        await access.RequireUser();
        (await db.Users.FirstAsync(u => u.Id == access.UserId)).FullName = r.FullName.Trim();
        await db.SaveChangesAsync();
        return await Me();
    }

    /// <summary>Đổi mật khẩu, đăng xuất mọi máy khác và cấp phiên mới cho máy này.</summary>
    public async Task<AuthResponse> ChangePassword(ChangePasswordRequest r)
    {
        await access.RequireUser();
        var u = await db.Users.FirstAsync(x => x.Id == access.UserId);
        if (Hasher.VerifyHashedPassword(u, u.PasswordHash, r.CurrentPassword) == PasswordVerificationResult.Failed)
            throw AppException.Invalid("wrong_password", "Mật khẩu hiện tại không đúng.");
        u.PasswordHash = Hasher.HashPassword(u, r.NewPassword);
        access.Audit("user.change_password", u.Id);
        await db.SaveChangesAsync();
        await RevokeAll(u.Id);
        return await SignIn(u);
    }

    // ---- Quản trị ----
    public async Task<Page<UserDto>> Users(string? q, int page, int size)
    {
        await access.RequireAdmin();
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q)) { q = q.Trim(); query = query.Where(u => u.Phone.Contains(q) || u.FullName.Contains(q)); }
        var p = await query.OrderByDescending(u => u.CreatedAt).ToPage(page, size);
        var ids = p.Items.Select(u => u.Id).ToList();
        var roles = (await db.UserRoles.Where(r => ids.Contains(r.UserId))
            .Select(r => new { r.UserId, r.Role, r.MarketId, r.StallId, Scope = r.Stall != null ? r.Stall.Name : r.Market != null ? r.Market.Name : null }).ToListAsync()).ToLookup(r => r.UserId);
        return new(p.Items.Select(u => new UserDto(u.Id, u.Phone, u.FullName, u.IsActive, u.CreatedAt,
            roles[u.Id].Select(r => new RoleDto(r.Role, r.MarketId, r.StallId, r.Scope)).ToList())).ToList(), p.Total, p.PageNumber, p.PageSize);
    }

    public async Task SetActive(Guid id, bool active)
    {
        await access.RequireAdmin();
        if (id == access.UserId) throw AppException.Invalid("self", "Bạn không thể khóa chính mình.");
        var u = await db.Users.FindAsync(id) ?? throw AppException.NotFound("tài khoản");
        u.IsActive = active;
        access.Audit(active ? "user.unlock" : "user.lock", id);
        await db.SaveChangesAsync();
        if (!active) await RevokeAll(id);
    }

    /// <summary>Chỉ cấp vai trò cấp chợ hoặc hệ thống. Vai trò quầy do quầy tự quản lý.</summary>
    public async Task AssignRole(Guid id, AssignRoleRequest r, bool remove)
    {
        await access.RequireAdmin();
        if (r.Role is Role.StallOwner or Role.StallStaff) throw AppException.Invalid("stall_role", "Vai trò trong quầy được quản lý ở trang của quầy.");
        if (r.Role == Role.SystemAdmin) r.MarketId = null;
        else if (r.MarketId is null || !await db.Markets.AnyAsync(m => m.Id == r.MarketId)) throw AppException.Invalid("market_required", "Hãy chọn chợ cho vai trò này.");
        if (!await db.Users.AnyAsync(u => u.Id == id)) throw AppException.NotFound("tài khoản");
        if (remove && r.Role == Role.SystemAdmin && id == access.UserId) throw AppException.Invalid("self", "Bạn không thể tự bỏ quyền quản trị.");
        var old = await db.UserRoles.Where(x => x.UserId == id && x.Role == r.Role && x.MarketId == r.MarketId).ToListAsync();
        if (remove) db.UserRoles.RemoveRange(old);
        else if (old.Count == 0) db.UserRoles.Add(new() { UserId = id, Role = r.Role, MarketId = r.MarketId });
        access.Audit(remove ? "user.remove_role" : "user.add_role", id, r.Role.ToString(), r.MarketId);
        await db.SaveChangesAsync();
    }

    /// <summary>Chưa có tin nhắn SMS nên quản trị viên cấp mật khẩu tạm.</summary>
    public async Task<TemporaryPasswordDto> ResetPassword(Guid id)
    {
        await access.RequireAdmin();
        var u = await db.Users.FindAsync(id) ?? throw AppException.NotFound("tài khoản");
        var pw = RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyz23456789", 10);
        u.PasswordHash = Hasher.HashPassword(u, pw); u.FailedLogins = 0; u.LockedUntil = null;
        access.Audit("user.reset_password", id);
        await db.SaveChangesAsync();
        await RevokeAll(id);
        return new(pw);
    }
}
