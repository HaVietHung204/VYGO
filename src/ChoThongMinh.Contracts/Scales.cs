using System.ComponentModel.DataAnnotations;

namespace ChoThongMinh.Contracts;

/// <summary>Held: mới tải lên, chưa phát. Pilot: chỉ các cân thử. All: mọi cân.</summary>
public enum ReleaseStage { Held = 1, Pilot = 2, All = 3 }

/// <summary>SeenAt: lần cuối cân báo về. Error: cân đang không đọc được số. Note: kết quả lần cập nhật gần nhất.</summary>
public record ScaleDeviceDto(Guid Id, string Name, bool Pilot, string Version, string Platform, DateTime? SeenAt, string? Error, string? Note);
public record ScaleKeyDto(Guid Id, string Key);
public class SaveScaleDeviceRequest { [Required(ErrorMessage = "Hãy đặt tên cho cân."), MaxLength(100)] public string Name { get; set; } = ""; public bool Pilot { get; set; } }

/// <summary>Running: số cân đang chạy ổn bản này.</summary>
public record ScaleReleaseDto(Guid Id, string Version, string Platform, long Size, ReleaseStage Stage, DateTime At, int Running);
public class SetReleaseStageRequest { public ReleaseStage Stage { get; set; } }

public class ScaleHeartbeat
{
    [MaxLength(30)] public string Version { get; set; } = ""; [MaxLength(30)] public string Platform { get; set; } = "";
    [MaxLength(300)] public string? Error { get; set; } [MaxLength(300)] public string? Note { get; set; }
}
public record ScaleOfferDto(Guid Id, string Version, string Sha256, string Signature, long Size);
public record ScaleHeartbeatReply(ScaleOfferDto? Update);

/// <summary>Tệp release.json trong gói cập nhật.</summary>
public record ReleaseInfo(string Version, string Platform, string Sha256, string Signature);

/// <summary>Bản web đang chạy trên máy chủ. Khác lúc mở trang thì màn hình cân nên tải lại.</summary>
/// <summary>Để máy cân biết địa chỉ HTTPS. Fingerprint là mã SHA-256 của chứng chỉ gốc.</summary>
public record HttpsInfoDto(bool On, int Port, string Fingerprint, IReadOnlyList<string> Addresses);
public record AppVersionDto(string Build, DemoDto? Demo = null);
/// <summary>Chỉ có ở chế độ trình diễn: các tài khoản mẫu để bấm là vào.</summary>
public record DemoDto(List<DemoAccountDto> Accounts);
public record DemoAccountDto(string Name, string Phone, string Password, string Page);
