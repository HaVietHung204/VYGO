namespace ChoThongMinh.Contracts;

/// <summary>Vai trò được cấp thêm. Mọi tài khoản đều mua hàng được mà không cần vai trò nào.</summary>
public enum Role { SystemAdmin = 1, MarketManager = 2, OperationsStaff = 3, StallOwner = 4, StallStaff = 5 }

public enum StallStatus { Pending = 1, Active = 2, Suspended = 3, Rejected = 4 }

/// <summary>Đơn vị tính. Kilogram là món bán theo cân.</summary>
public enum Unit { Kilogram = 1, Piece = 2, Bunch = 3, Pack = 4, Box = 5, Liter = 6, Bottle = 7 }

public enum Availability { InStock = 1, Low = 2, OutOfStock = 3 }

/// <summary>StatusOnly: chỉ báo còn/hết. Quantity: theo dõi số lượng.</summary>
public enum StockMode { StatusOnly = 1, Quantity = 2 }

public enum StockMovementType { Receive = 1, Sale = 2, Waste = 3, Count = 4, Return = 5 }

public enum PaymentMethod { Cash = 1, Transfer = 2 }
public enum SaleStatus { Completed = 1, Cancelled = 2 }

/// <summary>Phần của một quầy trong đơn. Packed: đã cân xong, chờ khách trả tiền.</summary>
public enum OrderPartStatus { New = 1, Packed = 2, Paid = 3, Rejected = 4, Cancelled = 5 }
