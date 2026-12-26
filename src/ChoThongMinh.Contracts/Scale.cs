using System.ComponentModel.DataAnnotations;
using System.Text;
using QRCoder;

namespace ChoThongMinh.Contracts;

// ---- Hóa đơn tại cân ----
public class CreateSaleRequest
{
    /// <summary>Mã do máy khách sinh. Gửi lại cùng mã thì không tạo hóa đơn thứ hai.</summary>
    public Guid RequestId { get; set; } = Guid.CreateVersion7();
    /// <summary>Hóa đơn đã bán cách đây bao nhiêu giây, khi gửi trễ vì mất mạng. Dùng khoảng cách chứ không dùng giờ, để đồng hồ cân chạy sai cũng không ảnh hưởng.</summary>
    [Range(0, 60 * 60 * 24 * 60)] public int SecondsAgo { get; set; }
    /// <summary>Phần đơn đặt trước mà hóa đơn này giao. Lưu hóa đơn xong thì phần đơn thành đã trả tiền.</summary>
    public Guid? OrderPartId { get; set; }
    [EnumDataType(typeof(PaymentMethod))] public PaymentMethod Payment { get; set; } = PaymentMethod.Cash;
    [MinLength(1, ErrorMessage = "Hóa đơn chưa có món nào."), MaxLength(200)] public List<SaleLineRequest> Items { get; set; } = [];
}
public class SaleLineRequest
{
    public Guid ProductId { get; set; }
    [Range(0.001, 100_000, ErrorMessage = "Số lượng phải lớn hơn 0.")] public decimal Quantity { get; set; }
    /// <summary>Giá bán thực tế, có thể khác giá niêm yết khi người bán bớt cho khách.</summary>
    [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")] public decimal UnitPrice { get; set; }
    /// <summary>Món camera chắc chắn nhìn thấy khi nó khác món người bán chọn. Hóa đơn ghi lại để chủ quầy xem.</summary>
    public Guid? SeenProductId { get; set; }
}
public record SaleDto(Guid Id, int Number, DateTime At, PaymentMethod Payment, SaleStatus Status, decimal Total, string By, IReadOnlyList<SaleItemDto> Items);
public record SaleItemDto(Guid ProductId, string Name, Unit Unit, decimal Quantity, decimal UnitPrice, decimal Amount, string? SeenAs);
public record PaymentQrDto(string Payload, string Svg, string BankName, string Account, string AccountName, decimal Amount, string Note);

// ---- AI nhận diện món ----
/// <summary>Similarity từ 0 đến 1. Sure = đủ chắc để chọn sẵn; người bán vẫn là người xác nhận.</summary>
public record RecognizedDto(Guid ProductId, string Name, double Similarity, bool Sure);
/// <summary>Learned: các món quầy đã dạy. Món chưa dạy thì AI hay nhầm sang món gần giống, nên không dùng để cảnh báo.</summary>
public record RecognitionDto(IReadOnlyList<RecognizedDto> Items, int LearnedProducts, IReadOnlyList<Guid> Learned);

// ---- Gợi ý món ăn ----
public record DishDto(string Name, string HowTo, int People, decimal? Cost, int Have, IReadOnlyList<DishItemDto> Items);
/// <summary>Product null khi trong chợ chưa có quầy nào bán. Cost null khi không tính được.</summary>
public record DishItemDto(string Name, decimal Quantity, Unit Unit, bool InBill, ProductDto? Product, decimal? Cost);

public static class SaleMath { public static decimal Amount(decimal quantity, decimal price) => Math.Round(quantity * price, 0, MidpointRounding.AwayFromZero); }

/// <summary>Chuỗi QR chuyển khoản theo chuẩn VietQR (EMVCo, NAPAS).</summary>
public static class VietQr
{
    // Mã ngân hàng | số BIN | tên
    public static readonly (string Code, string Bin, string Name)[] Banks =
    [
        ("VCB", "970436", "Vietcombank"), ("CTG", "970415", "VietinBank"), ("BIDV", "970418", "BIDV"), ("VBA", "970405", "Agribank"), ("TCB", "970407", "Techcombank"),
        ("MB", "970422", "MB Bank"), ("ACB", "970416", "ACB"), ("VPB", "970432", "VPBank"), ("TPB", "970423", "TPBank"), ("STB", "970403", "Sacombank"),
        ("HDB", "970437", "HDBank"), ("VIB", "970441", "VIB"), ("SHB", "970443", "SHB"), ("EIB", "970431", "Eximbank"), ("MSB", "970426", "MSB"), ("OCB", "970448", "OCB")
    ];
    public static (string Bin, string Name)? Bank(string code)
    {
        code = code.Trim();
        foreach (var b in Banks) if (code.Equals(b.Code, StringComparison.OrdinalIgnoreCase) || code.Equals(b.Name, StringComparison.OrdinalIgnoreCase) || code == b.Bin) return (b.Bin, b.Name);
        return code.Length == 6 && code.All(char.IsAsciiDigit) ? (code, code) : null;
    }
    static string F(string id, string v) => id + v.Length.ToString("00") + v;
    public static string Payload(string bin, string account, decimal amount, string note)
    {
        var s = F("00", "01") + F("01", "12") + F("38", F("00", "A000000727") + F("01", F("00", bin) + F("01", account)) + F("02", "QRIBFTTA"))
            + F("53", "704") + F("54", decimal.Truncate(amount).ToString("0")) + F("58", "VN") + F("62", F("08", note)) + "6304";
        return s + Crc(s).ToString("X4");
    }
    /// <summary>Mã QR đầy đủ, tạo được cả khi mất mạng. null khi quầy chưa có tài khoản đúng.</summary>
    public static PaymentQrDto? Create(string bankCode, string account, string accountName, string stallCode, decimal amount, string prefix = "")
    {
        if (account == "" || Bank(bankCode) is not { } bank) return null;
        var note = prefix + "QUAY " + new string(Texts.Searchable(stallCode).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        if (note.Length > 25) note = note[..25]; // giới hạn của nhiều ngân hàng
        var payload = Payload(bank.Bin, account, amount, note);
        using var data = QRCodeGenerator.GenerateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var m = data.ModuleMatrix; var path = new StringBuilder();
        for (var y = 0; y < m.Count; y++) for (var x = 0; x < m.Count; x++) if (m[y][x]) path.Append($"M{x} {y}h1v1h-1z");
        var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {m.Count} {m.Count}\" shape-rendering=\"crispEdges\" role=\"img\" aria-label=\"Mã QR chuyển khoản\"><rect width=\"100%\" height=\"100%\" fill=\"#fff\"/><path d=\"{path}\"/></svg>";
        return new(payload, svg, bank.Name, account, accountName, amount, note);
    }
    public static ushort Crc(string s)
    {
        ushort c = 0xFFFF;
        foreach (var b in Encoding.ASCII.GetBytes(s)) { c ^= (ushort)(b << 8); for (var i = 0; i < 8; i++) c = (ushort)((c & 0x8000) != 0 ? c << 1 ^ 0x1021 : c << 1); }
        return c;
    }
}

// ---- Trợ lý AI: hiểu câu nói và ảnh ----
/// <summary>Bữa ăn AI đề xuất. Giá và tổng tiền do máy chủ tính theo giá thật, không lấy từ AI.</summary>
public record AssistantReplyDto(string Message, int People, decimal? Budget, IReadOnlyList<string> Avoid, IReadOnlyList<string> Seen, IReadOnlyList<DishDto> Dishes, decimal? Total, string? Note);
/// <summary>AI đọc ảnh hàng trên cân. ProductId null khi quầy không bán món này; khi đó Name là tên AI tự gọi.</summary>
public record PhotoAnalysisDto(Guid? ProductId, string Name, int? Count, string Condition, bool Damaged);
