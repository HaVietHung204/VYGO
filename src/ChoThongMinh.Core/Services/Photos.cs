using SkiaSharp;

namespace ChoThongMinh.Core.Services;

public static class Photos
{
    /// <summary>Vẽ lại ảnh thành JPG, cạnh dài tối đa max. Vẽ lại thì mất hết thông tin ẩn trong tệp, nhất là vị trí GPS điện thoại ghi vào ảnh.</summary>
    public static byte[] Clean(byte[] image, int max, int quality = 88)
    {
        using var codec = SKCodec.Create(new MemoryStream(image));
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > 40_000_000) throw AppException.Invalid("bad_image", "Ảnh không đọc được hoặc quá lớn.");
        using var src = SKBitmap.Decode(codec) ?? throw AppException.Invalid("bad_image", "Ảnh không đọc được.");
        float w = src.Width, h = src.Height; var k = Math.Min(1f, max / Math.Max(w, h)); var o = codec.EncodedOrigin; var turned = o >= SKEncodedOrigin.LeftTop;
        int W = Math.Max(1, (int)((turned ? h : w) * k)), H = Math.Max(1, (int)((turned ? w : h) * k));
        using var bmp = new SKBitmap(new SKImageInfo(W, H, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var c = new SKCanvas(bmp)) using (var img = SKImage.FromBitmap(src))
        {
            c.Clear(SKColors.White); c.Scale(W / (turned ? h : w), H / (turned ? w : h));
            // Điện thoại chụp dọc thường lưu ảnh nằm ngang kèm hướng xoay; bỏ thông tin ẩn thì phải xoay thật.
            c.Concat(o switch
            {
                SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1), SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
                SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1), SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
                SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1), SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
                SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1), _ => SKMatrix.Identity
            });
            c.DrawImage(img, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }
        using var data = bmp.Encode(SKEncodedImageFormat.Jpeg, quality);
        return data.ToArray();
    }
}
