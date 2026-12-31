using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ChoThongMinh.Core.Services;

public class MarketService(AppDb db, Access access)
{
    static MarketDto Dto(Market m) => new(m.Id, m.Code, m.Name, m.Address, m.IsActive);

    public async Task<List<MarketDto>> List()
    {
        var all = await access.IsAdmin();
        return (await db.Markets.AsNoTracking().Where(m => all || m.IsActive).OrderBy(m => m.Name).ToListAsync()).Select(Dto).ToList();
    }

    public async Task<MarketDto> Save(Guid? id, SaveMarketRequest r)
    {
        await access.RequireAdmin();
        if (await db.Markets.AnyAsync(m => m.Code == r.Code && m.Id != id)) throw AppException.Conflict("market_code_taken", "Mã chợ đã được dùng.");
        var m = id is null ? new Market() : await db.Markets.FindAsync(id) ?? throw AppException.NotFound("chợ");
        if (id is null) db.Markets.Add(m);
        m.Code = r.Code; m.Name = r.Name.Trim(); m.Address = r.Address.Trim(); m.IsActive = r.IsActive;
        access.Audit("market.save", m.Id, m.Name, m.Id);
        await db.SaveChangesAsync();
        return Dto(m);
    }
}

public class StallService(AppDb db, Access access, SharedLearning shared)
{
    static readonly System.Linq.Expressions.Expression<Func<Stall, StallDto>> ToDto =
        s => new StallDto(s.Id, s.MarketId, s.Market.Name, s.Code, s.Name, s.Zone, s.Description, s.Status, s.IsOpen);

    /// <summary>Khách thấy quầy đang hoạt động; ban quản lý thấy tất cả.</summary>
    public async Task<List<StallDto>> List(Guid marketId, StallStatus? status)
    {
        var manager = await access.IsManager(marketId);
        var q = db.Stalls.AsNoTracking().Where(s => s.MarketId == marketId);
        if (!manager) q = q.Where(s => s.Status == StallStatus.Active && s.Market.IsActive);
        else if (status is not null) q = q.Where(s => s.Status == status);
        return await q.OrderBy(s => s.Zone).ThenBy(s => s.Code).Select(ToDto).ToListAsync();
    }

    public async Task<List<StallDto>> Mine()
    {
        await access.RequireUser(); var uid = access.UserId;
        return await db.Stalls.AsNoTracking().Where(s => db.UserRoles.Any(r => r.StallId == s.Id && r.UserId == uid)).OrderBy(s => s.Name).Select(ToDto).ToListAsync();
    }

    public async Task<StallDto> Get(Guid id)
    {
        var s = await db.Stalls.AsNoTracking().Where(x => x.Id == id).Select(ToDto).FirstOrDefaultAsync() ?? throw AppException.NotFound("quầy");
        if (s.Status != StallStatus.Active && !await access.IsMember(id) && !await access.IsManager(s.MarketId)) throw AppException.NotFound("quầy");
        return s;
    }

    public async Task<StallDetailDto> Detail(Guid id)
    {
        await access.RequireUser();
        var s = await db.Stalls.AsNoTracking().Include(x => x.Market).FirstOrDefaultAsync(x => x.Id == id) ?? throw AppException.NotFound("quầy");
        var member = await access.IsMember(id);
        if (!member && !await access.IsManager(s.MarketId)) throw AppException.Forbidden();
        // Ban quản lý không cần tài khoản ngân hàng của quầy.
        return new(ToDto.Compile()(s), s.Phone, member ? s.BankCode : "", member ? s.BankAccount : "", member ? s.BankAccountName : "", s.StatusNote, s.ShareLearning, s.ClosesAt);
    }

    public async Task<StallDetailDto> Register(Guid marketId, SaveStallRequest r)
    {
        await access.RequireUser(); var uid = access.UserId;
        if (!await db.Markets.AnyAsync(m => m.Id == marketId && m.IsActive)) throw AppException.NotFound("chợ");
        if (await db.UserRoles.CountAsync(x => x.UserId == uid && x.Role == Role.StallOwner && x.Stall!.Status == StallStatus.Pending) >= 5)
            throw AppException.Conflict("too_many_pending", "Bạn đang có quá nhiều quầy chờ duyệt.");
        var s = new Stall { MarketId = marketId };
        await Fill(s, r);
        // Ban quản lý tự tạo quầy thì không phải tự duyệt.
        if (await access.IsManager(marketId)) s.Status = StallStatus.Active;
        db.Stalls.Add(s);
        db.UserRoles.Add(new() { UserId = uid, Role = Role.StallOwner, StallId = s.Id, MarketId = marketId });
        access.Audit("stall.register", s.Id, s.Name, marketId);
        await db.SaveChangesAsync();
        return new(await db.Stalls.Where(x => x.Id == s.Id).Select(ToDto).FirstAsync(), s.Phone, s.BankCode, s.BankAccount, s.BankAccountName, null, s.ShareLearning, s.ClosesAt);
    }

    public async Task<StallDetailDto> Update(Guid id, SaveStallRequest r)
    {
        await access.RequireOwner(id);
        var s = await db.Stalls.FirstAsync(x => x.Id == id);
        var bank = $"{s.BankCode} {s.BankAccount}";
        await Fill(s, r);
        var changed = bank != $"{s.BankCode} {s.BankAccount}";
        access.Audit(changed ? "stall.change_bank" : "stall.update", id, changed ? "Đổi tài khoản nhận tiền" : "", s.MarketId);
        await db.SaveChangesAsync();
        shared.Clear(); // rút lại đồng ý thì có hiệu lực ngay
        return await Detail(id);
    }

    async Task Fill(Stall s, SaveStallRequest r)
    {
        var code = r.Code.Trim().ToUpperInvariant();
        if (await db.Stalls.AnyAsync(x => x.MarketId == s.MarketId && x.Code == code && x.Id != s.Id)) throw AppException.Conflict("stall_code_taken", "Số quầy này đã được đăng ký.");
        s.Code = code; s.Name = r.Name.Trim(); s.Zone = r.Zone.Trim(); s.Description = r.Description.Trim();
        s.Phone = r.Phone.Trim().Length == 0 ? "" : Texts.NormalizePhone(r.Phone) ?? throw AppException.Invalid("bad_phone", "Số điện thoại quầy không đúng.");
        s.BankCode = r.BankCode.Trim().ToUpperInvariant(); s.BankAccount = r.BankAccount; s.BankAccountName = r.BankAccountName.Trim();
        if (s.ShareLearning != r.ShareLearning) { s.ShareLearning = r.ShareLearning; access.Audit(r.ShareLearning ? "stall.share_ai" : "stall.unshare_ai", s.Id, "", s.MarketId); }
        s.ClosesAt = r.ClosesAt;
    }

    public async Task SetStatus(Guid id, SetStallStatusRequest r)
    {
        var s = await db.Stalls.FindAsync(id) ?? throw AppException.NotFound("quầy");
        await access.RequireManager(s.MarketId);
        s.Status = r.Status; s.StatusNote = r.Note?.Trim();
        if (r.Status != StallStatus.Active) s.IsOpen = false;
        access.Audit("stall.status", id, $"{r.Status} {r.Note}", s.MarketId);
        await db.SaveChangesAsync();
    }

    public async Task SetOpen(Guid id, bool open)
    {
        await access.RequireMember(id);
        var s = await db.Stalls.FirstAsync(x => x.Id == id);
        if (open && s.Status != StallStatus.Active) throw AppException.Conflict("stall_not_active", "Quầy chưa được duyệt nên chưa mở bán được.");
        s.IsOpen = open;
        await db.SaveChangesAsync();
    }

    public async Task<List<StallMemberDto>> Members(Guid id)
    {
        await access.RequireMember(id);
        return await db.UserRoles.Where(r => r.StallId == id).OrderBy(r => r.Role).ThenBy(r => r.User.FullName)
            .Select(r => new StallMemberDto(r.UserId, r.User.FullName, r.User.Phone, r.Role)).ToListAsync();
    }

    public async Task AddMember(Guid id, AddMemberRequest r)
    {
        await access.RequireOwner(id);
        // Ai cũng đăng ký được quầy; chưa duyệt mà thêm được nhân viên thì có thể dò tên người khác từ số điện thoại.
        if (!await db.Stalls.AnyAsync(s => s.Id == id && s.Status == StallStatus.Active)) throw AppException.Conflict("stall_not_active", "Quầy được duyệt rồi mới thêm được nhân viên.");
        var phone = Texts.NormalizePhone(r.Phone) ?? throw AppException.Invalid("bad_phone", "Số điện thoại không đúng.");
        var u = await db.Users.FirstOrDefaultAsync(x => x.Phone == phone) ?? throw new AppException(404, "user_not_found", "Số này chưa có tài khoản. Hãy nhờ người đó đăng ký trước.");
        if (await db.UserRoles.AnyAsync(x => x.UserId == u.Id && x.StallId == id)) throw AppException.Conflict("already_member", "Người này đã ở trong quầy.");
        var market = await db.Stalls.Where(s => s.Id == id).Select(s => s.MarketId).FirstAsync();
        db.UserRoles.Add(new() { UserId = u.Id, Role = Role.StallStaff, StallId = id, MarketId = market });
        access.Audit("stall.add_member", id, u.Id.ToString(), market);
        await db.SaveChangesAsync();
    }

    public async Task RemoveMember(Guid id, Guid userId)
    {
        await access.RequireOwner(id);
        var r = await db.UserRoles.FirstOrDefaultAsync(x => x.StallId == id && x.UserId == userId && x.Role == Role.StallStaff) ?? throw AppException.NotFound("nhân viên");
        db.UserRoles.Remove(r);
        access.Audit("stall.remove_member", id, userId.ToString(), r.MarketId);
        await db.SaveChangesAsync();
    }
}
