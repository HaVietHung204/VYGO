namespace ChoThongMinh.Contracts;

/// <summary>Profit chỉ tính trên các món đã có giá vốn lúc bán; NoCostRevenue là phần doanh thu chưa tính được lãi.</summary>
public record ReportDto(decimal Revenue, decimal PreviousRevenue, int Bills, decimal Cash, decimal Transfer, decimal Profit, decimal NoCostRevenue, int Cancelled, int Mismatches,
    IReadOnlyList<ReportDayDto> Days, IReadOnlyList<ReportProductDto> Products, IReadOnlyList<ReportWasteDto> Waste);
public record ReportDayDto(DateOnly Day, decimal Revenue, int Bills);
public record ReportProductDto(Guid ProductId, string Name, Unit Unit, decimal Quantity, decimal Revenue, decimal? Profit);
/// <summary>Cost tính theo giá vốn hiện tại, null khi chưa nhập.</summary>
public record ReportWasteDto(Guid ProductId, string Name, Unit Unit, decimal Quantity, decimal? Cost);

public record BackupDto(string Name, DateTime At, long Bytes);
public record BackupStatusDto(bool Enabled, string Folder, string? LastError, IReadOnlyList<BackupDto> Files);
