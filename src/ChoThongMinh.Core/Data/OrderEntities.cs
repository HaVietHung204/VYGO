using ChoThongMinh.Contracts;

namespace ChoThongMinh.Core.Data;

public class Order : Entity
{
    public Guid MarketId { get; set; }
    public Market Market { get; set; } = null!;
    public Guid RequestId { get; set; }
    /// <summary>Số thứ tự trong chợ, khách đọc số này cho từng quầy.</summary>
    public int Number { get; set; }
    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public Guid? AtStallId { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Note { get; set; } = "";
    public List<OrderPart> Parts { get; set; } = [];
}

public class OrderPart : Entity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public Guid StallId { get; set; }
    public Stall Stall { get; set; } = null!;
    public OrderPartStatus Status { get; set; } = OrderPartStatus.New;
    public string? Reason { get; set; }
    public decimal Total { get; set; }
    public Guid? SaleId { get; set; }
    public Sale? Sale { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}

public class OrderItem : Entity
{
    public Guid OrderPartId { get; set; }
    public OrderPart OrderPart { get; set; } = null!;
    public Guid StallProductId { get; set; }
    public StallProduct StallProduct { get; set; } = null!;
    /// <summary>false: khách đặt. true: hàng cân thật.</summary>
    public bool Packed { get; set; }
    public int Position { get; set; }
    public string Name { get; set; } = "";
    public Unit Unit { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
}
