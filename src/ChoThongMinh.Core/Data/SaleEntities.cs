using ChoThongMinh.Contracts;

namespace ChoThongMinh.Core.Data;

public class Sale : Entity
{
    public Guid MarketId { get; set; }
    public Guid StallId { get; set; }
    public Stall Stall { get; set; } = null!;
    public Guid RequestId { get; set; }
    /// <summary>Số thứ tự trong quầy, tăng liên tục.</summary>
    public int Number { get; set; }
    public PaymentMethod Payment { get; set; }
    public SaleStatus Status { get; set; } = SaleStatus.Completed;
    public decimal Total { get; set; }
    public Guid CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public List<SaleItem> Items { get; set; } = [];
}

/// <summary>Chép lại tên và giá lúc bán để hóa đơn cũ không đổi khi quầy sửa món.</summary>
public class SaleItem : Entity
{
    public Guid SaleId { get; set; }
    public Sale Sale { get; set; } = null!;
    public Guid StallProductId { get; set; }
    public StallProduct StallProduct { get; set; } = null!;
    public int Position { get; set; }
    public string Name { get; set; } = "";
    public Unit Unit { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Giá vốn lúc bán, để tính lãi. null khi quầy chưa nhập.</summary>
    public decimal? UnitCost { get; set; }
    /// <summary>Camera thấy món khác nhưng người bán vẫn giữ món đã chọn.</summary>
    public string? SeenAs { get; set; }
    /// <summary>Số đã trừ kho thật, để hủy hóa đơn trả lại đúng.</summary>
    public decimal StockTaken { get; set; }
}

/// <summary>Đặc trưng của một ảnh đã được người bán xác nhận. Không lưu ảnh.</summary>
public class ProductSample : Entity
{
    public Guid StallId { get; set; }
    public Guid StallProductId { get; set; }
    public StallProduct StallProduct { get; set; } = null!;
    /// <summary>Đổi mô hình AI thì đặc trưng cũ không so được nữa.</summary>
    public string Model { get; set; } = "";
    public byte[] Vector { get; set; } = [];
}
