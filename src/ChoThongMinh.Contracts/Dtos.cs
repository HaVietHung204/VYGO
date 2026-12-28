using System.ComponentModel.DataAnnotations;

namespace ChoThongMinh.Contracts;

public record Page<T>(IReadOnlyList<T> Items, int Total, int PageNumber, int PageSize);

// ---- Tài khoản ----
public class RegisterRequest
{
    [Required(ErrorMessage = "Hãy nhập họ tên."), StringLength(100)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Hãy nhập số điện thoại.")] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Hãy nhập mật khẩu."), StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu cần từ 8 ký tự.")] public string Password { get; set; } = "";
}
public class SetupRequest : RegisterRequest
{
    /// <summary>Tạo chợ mẫu và hai quầy mẫu để thử ngay.</summary>
    public bool CreateSampleData { get; set; }
}
public class LoginRequest
{
    [Required(ErrorMessage = "Hãy nhập số điện thoại.")] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Hãy nhập mật khẩu.")] public string Password { get; set; } = "";
}
public class RefreshRequest { public string? RefreshToken { get; set; } }
public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Hãy nhập mật khẩu hiện tại.")] public string CurrentPassword { get; set; } = "";
    [Required(ErrorMessage = "Hãy nhập mật khẩu mới."), StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu cần từ 8 ký tự.")] public string NewPassword { get; set; } = "";
}
public class UpdateProfileRequest { [Required(ErrorMessage = "Hãy nhập họ tên."), StringLength(100)] public string FullName { get; set; } = ""; }

/// <summary>RefreshToken chỉ có khi gọi từ app. Web nhận qua cookie HttpOnly.</summary>
public record AuthResponse(string AccessToken, DateTime AccessTokenExpiresAt, string? RefreshToken, MeDto User);
public record MeDto(Guid Id, string Phone, string FullName, IReadOnlyList<RoleDto> Roles);
public record RoleDto(Role Role, Guid? MarketId, Guid? StallId, string? ScopeName);
public record SetupStatusDto(bool NeedsSetup);

// ---- Quản trị người dùng ----
public record UserDto(Guid Id, string Phone, string FullName, bool IsActive, DateTime CreatedAt, IReadOnlyList<RoleDto> Roles);
public class AssignRoleRequest { [EnumDataType(typeof(Role))] public Role Role { get; set; } public Guid? MarketId { get; set; } }
public class SetActiveRequest { public bool IsActive { get; set; } }
public record TemporaryPasswordDto(string Password);

// ---- Chợ ----
public record MarketDto(Guid Id, string Code, string Name, string Address, bool IsActive);
public class SaveMarketRequest
{
    [Required(ErrorMessage = "Hãy nhập mã chợ."), RegularExpression("^[A-Z0-9-]{2,20}$", ErrorMessage = "Mã chợ gồm 2–20 chữ in hoa, số hoặc dấu gạch.")] public string Code { get; set; } = "";
    [Required(ErrorMessage = "Hãy nhập tên chợ."), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(300)] public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

// ---- Quầy ----
public record StallDto(Guid Id, Guid MarketId, string MarketName, string Code, string Name, string Zone, string Description, StallStatus Status, bool IsOpen);
/// <summary>Thông tin chỉ người của quầy hoặc ban quản lý thấy.</summary>
public record StallDetailDto(StallDto Stall, string Phone, string BankCode, string BankAccount, string BankAccountName, string? StatusNote, bool ShareLearning = false, int? ClosesAt = null);
public class SaveStallRequest
{
    [Required(ErrorMessage = "Hãy nhập số quầy."), StringLength(20)] public string Code { get; set; } = "";
    [Required(ErrorMessage = "Hãy nhập tên quầy."), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(100)] public string Zone { get; set; } = "";
    [StringLength(500)] public string Description { get; set; } = "";
    [StringLength(20)] public string Phone { get; set; } = "";
    [StringLength(20)] public string BankCode { get; set; } = "";
    [RegularExpression("^[0-9A-Za-z]{0,30}$", ErrorMessage = "Số tài khoản chỉ gồm chữ và số.")] public string BankAccount { get; set; } = "";
    [StringLength(100)] public string BankAccountName { get; set; } = "";
    /// <summary>Cho quầy khác dùng những gì AI đã học từ hàng của quầy này. Chỉ có dãy số đặc trưng, không có ảnh.</summary>
    public bool ShareLearning { get; set; }
    /// <summary>Giờ dọn hàng: số phút từ 0 giờ. Để trống thì không nhắc giảm giá.</summary>
    [Range(0, 1439, ErrorMessage = "Giờ dọn hàng không đúng.")] public int? ClosesAt { get; set; }
}
public class SetStallStatusRequest { [EnumDataType(typeof(StallStatus))] public StallStatus Status { get; set; } [StringLength(300)] public string? Note { get; set; } }
public class SetStallOpenRequest { public bool IsOpen { get; set; } }
public record StallMemberDto(Guid UserId, string FullName, string Phone, Role Role);
public class AddMemberRequest { [Required(ErrorMessage = "Hãy nhập số điện thoại.")] public string Phone { get; set; } = ""; }

// ---- Danh mục và sản phẩm ----
public record CategoryDto(Guid Id, string Name, int SortOrder, bool Fresh = false);
public class SaveCategoryRequest { [Required(ErrorMessage = "Hãy nhập tên nhóm hàng."), StringLength(100)] public string Name { get; set; } = ""; public int SortOrder { get; set; } public bool Fresh { get; set; } }
public record CatalogProductDto(Guid Id, Guid CategoryId, string CategoryName, string Name, string Aliases, Unit DefaultUnit);
public class SaveCatalogProductRequest
{
    public Guid CategoryId { get; set; }
    [Required(ErrorMessage = "Hãy nhập tên sản phẩm."), StringLength(150)] public string Name { get; set; } = "";
    /// <summary>Tên gọi khác, cách nhau bằng dấu phẩy.</summary>
    [StringLength(500)] public string Aliases { get; set; } = "";
    [EnumDataType(typeof(Unit))] public Unit DefaultUnit { get; set; } = Unit.Kilogram;
}

/// <summary>Thông tin ai cũng xem được.</summary>
public record ProductDto(Guid Id, Guid StallId, string StallCode, string StallName, Guid CategoryId, string CategoryName, Guid? CatalogProductId,
    string Name, string Description, Unit Unit, decimal Price, DateTime PriceUpdatedAt, Availability Availability, string? ImageUrl);
/// <summary>Thêm thông tin riêng của quầy: giá vốn, tồn kho.</summary>
public record StallProductDto(ProductDto Product, decimal? CostPrice, StockMode StockMode, decimal Quantity, decimal LowStockThreshold, bool IsActive, int Version,
    bool Fresh = false, decimal? PriceBefore = null, DateTime? PriceBeforeAt = null);
public class SaveProductRequest
{
    /// <summary>Lấy từ danh mục chuẩn thì tìm kiếm và AI nhận đúng hơn.</summary>
    public Guid? CatalogProductId { get; set; }
    public Guid CategoryId { get; set; }
    [Required(ErrorMessage = "Hãy nhập tên món."), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(500)] public string Description { get; set; } = "";
    [EnumDataType(typeof(Unit))] public Unit Unit { get; set; } = Unit.Kilogram;
    [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")] public decimal Price { get; set; }
    [Range(0, 1_000_000_000, ErrorMessage = "Giá vốn không hợp lệ.")] public decimal? CostPrice { get; set; }
    [EnumDataType(typeof(StockMode))] public StockMode StockMode { get; set; } = StockMode.StatusOnly;
    [Range(0, 1_000_000, ErrorMessage = "Ngưỡng không hợp lệ.")] public decimal LowStockThreshold { get; set; }
    /// <summary>Hàng tươi, nên bán hết trong ngày. Bỏ trống thì theo nhóm hàng.</summary>
    public bool? Fresh { get; set; }
    /// <summary>Phiên bản đang sửa. Bỏ qua khi tạo mới.</summary>
    public int Version { get; set; }
}
public class SetPriceRequest { [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")] public decimal Price { get; set; } }
public class SetAvailabilityRequest { [EnumDataType(typeof(Availability))] public Availability Availability { get; set; } }

/// <summary>Cập nhật nhanh nhiều món mỗi sáng.</summary>
public class DailyUpdateRequest { [MinLength(1), MaxLength(500)] public List<DailyUpdateItem> Items { get; set; } = []; }
public class DailyUpdateItem
{
    public Guid ProductId { get; set; }
    [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")] public decimal? Price { get; set; }
    [EnumDataType(typeof(Availability))] public Availability? Availability { get; set; }
}
public record PriceHistoryDto(decimal OldPrice, decimal NewPrice, DateTime ChangedAt, string ChangedBy);

// ---- Tồn kho ----
public class StockMovementRequest
{
    /// <summary>Mã do máy khách sinh. Gửi lại cùng mã thì không ghi hai lần.</summary>
    public Guid RequestId { get; set; } = Guid.CreateVersion7();
    [EnumDataType(typeof(StockMovementType))] public StockMovementType Type { get; set; } = StockMovementType.Receive;
    /// <summary>Nhập, hủy: số lượng thay đổi. Kiểm kê: số lượng thực tế đếm được.</summary>
    [Range(0, 1_000_000, ErrorMessage = "Số lượng không hợp lệ.")] public decimal Quantity { get; set; }
    [StringLength(300)] public string? Note { get; set; }
}
public record StockMovementDto(Guid Id, StockMovementType Type, decimal Change, decimal BalanceAfter, string? Note, DateTime At, string By);
