using ChoThongMinh.Contracts;

namespace ChoThongMinh.Core.Data;

// Mọi mã là GUID v7: sinh được ở máy khách khi mất mạng và vẫn xếp theo thời gian.
public abstract class Entity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Market : Entity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class User : Entity
{
    public string Phone { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public int FailedLogins { get; set; }
    public DateTime? LockedUntil { get; set; }
    public List<UserRole> Roles { get; set; } = [];
}

public class UserRole : Entity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Role Role { get; set; }
    public Guid? MarketId { get; set; }
    public Market? Market { get; set; }
    public Guid? StallId { get; set; }
    public Stall? Stall { get; set; }
}

public class RefreshToken : Entity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    /// <summary>Chỉ lưu mã băm; lộ cơ sở dữ liệu cũng không đăng nhập được.</summary>
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    /// <summary>true khi bị thay bằng mã mới, false khi đăng xuất hoặc bị thu hồi.</summary>
    public bool Rotated { get; set; }
}

public class Stall : Entity
{
    public Guid MarketId { get; set; }
    public Market Market { get; set; } = null!;
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Zone { get; set; } = "";
    public string Description { get; set; } = "";
    public string Phone { get; set; } = "";
    public string BankCode { get; set; } = "";
    public string BankAccount { get; set; } = "";
    public string BankAccountName { get; set; } = "";
    public StallStatus Status { get; set; } = StallStatus.Pending;
    public string? StatusNote { get; set; }
    public bool IsOpen { get; set; }
    /// <summary>Chủ quầy đồng ý cho quầy khác dùng đặc trưng ảnh mà quầy này đã dạy AI.</summary>
    public bool ShareLearning { get; set; }
    /// <summary>Giờ dọn hàng, tính bằng phút từ 0 giờ theo giờ địa phương.</summary>
    public int? ClosesAt { get; set; }
}

public class Category : Entity
{
    public string Name { get; set; } = "";
    /// <summary>Hàng tươi, để qua ngày thì mất giá.</summary>
    public bool Fresh { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>Danh mục chuẩn dùng chung cho mọi chợ.</summary>
public class CatalogProduct : Entity
{
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Aliases { get; set; } = "";
    public string SearchText { get; set; } = "";
    public Unit DefaultUnit { get; set; }
}

public class StallProduct : Entity
{
    public Guid MarketId { get; set; }
    public Guid StallId { get; set; }
    public Stall Stall { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public Guid? CatalogProductId { get; set; }
    public CatalogProduct? CatalogProduct { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string SearchText { get; set; } = "";
    public Unit Unit { get; set; }
    public decimal Price { get; set; }
    public DateTime PriceUpdatedAt { get; set; } = DateTime.UtcNow;
    public decimal? CostPrice { get; set; }
    public Availability Availability { get; set; } = Availability.InStock;
    public StockMode StockMode { get; set; } = StockMode.StatusOnly;
    public decimal Quantity { get; set; }
    public decimal LowStockThreshold { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool Fresh { get; set; }
    /// <summary>Người bán xác nhận hàng bị dập, héo.</summary>
    public DateTime? DamagedAt { get; set; }
    /// <summary>Giá trước khi giảm cuối ngày, để hôm sau trả lại.</summary>
    public decimal? PriceBefore { get; set; }
    public DateTime? PriceBeforeAt { get; set; }
    /// <summary>Tăng mỗi lần sửa thông tin; chống hai người ghi đè nhau.</summary>
    public int Version { get; set; } = 1;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class PriceHistory : Entity
{
    public Guid MarketId { get; set; }
    public Guid StallProductId { get; set; }
    public decimal OldPrice { get; set; }
    public decimal NewPrice { get; set; }
    public Guid ChangedById { get; set; }
    public User ChangedBy { get; set; } = null!;
}

public class StockMovement : Entity
{
    public Guid MarketId { get; set; }
    public Guid StallProductId { get; set; }
    /// <summary>Khóa chống ghi trùng khi máy khách gửi lại.</summary>
    public Guid RequestId { get; set; }
    public StockMovementType Type { get; set; }
    public decimal Change { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Note { get; set; }
    public Guid CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
}

/// <summary>Một máy cân đang dùng, tự báo về máy chủ để nhận bản mới.</summary>
public class ScaleDevice : Entity
{
    public string Name { get; set; } = "";
    /// <summary>Chỉ giữ mã băm. Khóa thật hiện một lần khi tạo.</summary>
    public string KeyHash { get; set; } = "";
    public bool Pilot { get; set; }
    public string Version { get; set; } = "";
    public string Platform { get; set; } = "";
    public DateTime? SeenAt { get; set; }
    public string? Error { get; set; }
    public string? Note { get; set; }
}

public class ScaleRelease : Entity
{
    public string Version { get; set; } = "";
    public string Platform { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string Signature { get; set; } = "";
    public long Size { get; set; }
    public ReleaseStage Stage { get; set; } = ReleaseStage.Held;
}

/// <summary>Nhật ký chỉ thêm, không sửa, không xóa.</summary>
public class AuditLog : Entity
{
    public Guid? UserId { get; set; }
    public Guid? MarketId { get; set; }
    public string Action { get; set; } = "";
    public string TargetId { get; set; } = "";
    public string Detail { get; set; } = "";
}
