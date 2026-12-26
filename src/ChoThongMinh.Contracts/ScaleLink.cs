namespace ChoThongMinh.Contracts;

/// <summary>Chương trình đọc cân gửi cho màn hình, ít nhất hai lần mỗi giây. Có Error thì số cân không dùng được.</summary>
public record ScaleMessage(decimal Kg, bool Stable, string? Error);
