using System.ComponentModel.DataAnnotations;

namespace ChoThongMinh.Contracts;

/// <summary>Gợi ý giảm giá cuối ngày. Expected: số thường bán được từ giờ này tới cuối ngày; null khi chưa đủ dữ liệu. BelowCost chỉ chủ quầy thấy.</summary>
public record MarkdownDto(Guid ProductId, string Name, Unit Unit, decimal Price, decimal Suggested, decimal? Quantity, decimal? Expected, bool Damaged, bool BelowCost);
/// <summary>Days: số ngày có bán trong 14 ngày qua. Dưới 3 ngày thì chưa đoán được sức bán.</summary>
public record MarkdownListDto(int Days, IReadOnlyList<MarkdownDto> Items);
public class ApplyMarkdownRequest { public Guid ProductId { get; set; } [Range(1, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")] public decimal Price { get; set; } }
/// <summary>Restore = true thì trả giá cũ, false thì giữ giá đang bán.</summary>
public class EndMarkdownsRequest { [MinLength(1), MaxLength(500)] public List<Guid> ProductIds { get; set; } = []; public bool Restore { get; set; } }

/// <summary>Câu nói của người bán đã hiểu thành món, giá và số lượng. Nhiều ProductIds nghĩa là chưa rõ món nào, người bán chọn. Sure = false khi chỉ đoán theo tên gần giống.</summary>
public record VoiceCommandDto(string Text, IReadOnlyList<Guid> ProductIds, decimal? Price, int? Count, bool Sure);
