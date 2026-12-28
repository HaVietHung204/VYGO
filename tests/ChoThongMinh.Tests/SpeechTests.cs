using System.Net;
using System.Net.Http.Headers;
using ChoThongMinh.Contracts;
using ChoThongMinh.Core.Services;

namespace ChoThongMinh.Tests;

public class FakeSpeech : ISpeechModel { public string Text = "Bốn người, hai trăm nghìn."; public int Length; public string? Hint; public Task<string> Read(float[] s, string? hint, CancellationToken ct) { (Length, Hint) = (s.Length, hint); return Task.FromResult(Text); } }

[Collection("app")]
public class SpeechTests(AppFixture app)
{
    public static byte[] Wav(double seconds, int rate = 16000, short level = 8000)
    {
        var n = (int)(seconds * rate); using var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n * 2);
        for (var i = 0; i < n; i++) w.Write((short)(level * Math.Sin(i * 0.1)));
        return ms.ToArray();
    }
    async Task<HttpResponseMessage> Send(byte[] b, string? token) { var q = new HttpRequestMessage(HttpMethod.Post, "api/v1/speech") { Content = new MultipartFormDataContent { { new ByteArrayContent(b), "file", "noi.wav" } } }; if (token is not null) q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token); return await app.CreateClient().SendAsync(q); }

    [Fact]
    public async Task Speech_becomes_text_and_silence_is_refused()
    {
        var t = app.Admin.Auth.AccessToken;
        Assert.Equal(app.Speech.Text, (await (await Send(Wav(2), t)).Read<SpeechDto>()).Text); Assert.Equal(40000, app.Speech.Length);
        foreach (var bad in new[] { Wav(2, level: 0), Wav(0.1), Wav(31), Wav(2, 44100), "không phải âm thanh"u8.ToArray(), Wav(2)[..40], [.. "RIFF"u8, 0, 0, 0, 0, .. "WAVEfmt "u8, 255, 255, 255, 255, .. new byte[40]] })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send(bad, t)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(Wav(2), null)).StatusCode);
    }
}
