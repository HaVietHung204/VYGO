using System.Globalization;
using System.Text;

namespace ChoThongMinh.Contracts;

/// <summary>Quy ước hiển thị và chuẩn hóa chữ, dùng chung cho máy chủ, web và app.</summary>
public static class Texts
{
    static readonly NumberFormatInfo Vn = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberGroupSizes = [3] };

    public static string Money(decimal v) => v.ToString("#,0", Vn) + " đ";
    public static string Number(decimal v) => v.ToString("#,0.###", Vn);

    public static string Name(this Unit u) => u switch
    {
        Unit.Kilogram => "kg", Unit.Piece => "cái", Unit.Bunch => "bó", Unit.Pack => "gói",
        Unit.Box => "hộp", Unit.Liter => "lít", Unit.Bottle => "chai", _ => u.ToString()
    };
    public static string Name(this Availability a) => a switch { Availability.InStock => "Còn hàng", Availability.Low => "Sắp hết", _ => "Hết hàng" };
    public static string Name(this OrderPartStatus s) => s switch { OrderPartStatus.New => "Chờ quầy cân", OrderPartStatus.Packed => "Đã cân, chờ trả tiền", OrderPartStatus.Paid => "Đã trả tiền", OrderPartStatus.Rejected => "Quầy từ chối", _ => "Đã hủy" };
    public static string Name(this StallStatus s) => s switch { StallStatus.Pending => "Chờ duyệt", StallStatus.Active => "Đang hoạt động", StallStatus.Suspended => "Tạm khóa", _ => "Bị từ chối" };
    public static string Name(this Role r) => r switch
    {
        Role.SystemAdmin => "Quản trị hệ thống", Role.MarketManager => "Ban quản lý chợ", Role.OperationsStaff => "Nhân viên vận hành",
        Role.StallOwner => "Chủ quầy", _ => "Nhân viên quầy"
    };
    public static string Name(this StockMovementType t) => t switch
    {
        StockMovementType.Receive => "Nhập hàng", StockMovementType.Sale => "Bán", StockMovementType.Waste => "Hủy, hao hụt",
        StockMovementType.Count => "Kiểm kê", _ => "Khách trả"
    };

    /// <summary>Bỏ dấu và viết thường để tìm "ca chua" vẫn ra "Cà chua".</summary>
    public static string Searchable(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c == 'đ' ? 'd' : c);
        return string.Join(' ', sb.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Đưa số di động Việt Nam về dạng 0xxxxxxxxx. Trả về null nếu sai.</summary>
    public static string? NormalizePhone(string? s)
    {
        if (s is null || s.Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '.' or '-' or '+' or '(' or ')'))) return null;
        var d = new string(s.Where(char.IsAsciiDigit).ToArray());
        if (d.StartsWith("84") && d.Length == 11) d = "0" + d[2..];
        return d.Length == 10 && d[0] == '0' && "35789".Contains(d[1]) ? d : null;
    }
}
