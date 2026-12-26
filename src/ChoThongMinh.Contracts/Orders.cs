using System.ComponentModel.DataAnnotations;

namespace ChoThongMinh.Contracts;

// Một đơn gồm nhiều phần, mỗi quầy một phần. Quầy tự cân và nhận tiền phần của mình; hệ thống không giữ tiền.
public class CreateOrderRequest
{
    /// <summary>Mã do máy khách sinh. Gửi lại cùng mã thì không tạo đơn thứ hai.</summary>
    public Guid RequestId { get; set; } = Guid.CreateVersion7();
    public Guid MarketId { get; set; }
    /// <summary>Có giá trị khi người bán đặt hộ khách ngay tại cân của quầy này.</summary>
    public Guid? AtStallId { get; set; }
    [Required(ErrorMessage = "Hãy nhập tên người nhận."), MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(15)] public string Phone { get; set; } = "";
    [MaxLength(300)] public string Note { get; set; } = "";
    [MinLength(1, ErrorMessage = "Giỏ chưa có món nào."), MaxLength(60, ErrorMessage = "Mỗi đơn tối đa 60 món.")] public List<OrderLineRequest> Items { get; set; } = [];
}
public class OrderLineRequest
{
    public Guid ProductId { get; set; }
    [Range(0.01, 1000, ErrorMessage = "Số lượng không hợp lệ.")] public decimal Quantity { get; set; }
}
public class PackOrderRequest { [MinLength(1, ErrorMessage = "Chưa cân món nào."), MaxLength(200)] public List<SaleLineRequest> Items { get; set; } = []; }
public class RejectOrderRequest { [Required(ErrorMessage = "Hãy ghi lý do để khách biết."), MaxLength(200)] public string Reason { get; set; } = ""; }

public record OrderLineDto(Guid ProductId, string Name, Unit Unit, decimal Quantity, decimal UnitPrice, decimal Amount);
/// <summary>Items là khách đặt, Packed là hàng cân thật. Total là tiền tạm tính cho tới khi cân xong.</summary>
public record OrderPartDto(Guid Id, Guid StallId, string StallCode, string StallName, OrderPartStatus Status, string? Reason, decimal Total, IReadOnlyList<OrderLineDto> Items, IReadOnlyList<OrderLineDto> Packed);
public record OrderDto(Guid Id, int Number, DateTime At, string MarketName, string Name, string Note, decimal Total, IReadOnlyList<OrderPartDto> Parts);
/// <summary>Quầy chỉ thấy phần của mình.</summary>
public record StallOrderDto(int Number, DateTime At, string Name, string Phone, string Note, OrderPartDto Part);

public record SpeechDto(string Text);
