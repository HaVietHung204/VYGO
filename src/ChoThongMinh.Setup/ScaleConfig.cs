using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>Điền câu trả lời vào scale.json mẫu mà vẫn giữ các dòng giải thích trong đó.</summary>
public static class ScaleConfig
{
    public static string Fill(string text, string port, string baud, string server, string key, string publicKey)
    {
        void Set(string name, string json) { var re = new Regex($"(\"{name}\"\\s*:\\s*)(\"[^\"]*\"|\\[[^\\]]*\\]|[\\d.]+)"); if (!re.IsMatch(text)) throw new IOException($"scale.json thiếu mục {name}."); text = re.Replace(text, m => m.Groups[1].Value + json, 1); }
        static string S(string s) => JsonSerializer.Serialize(s, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        Set("Port", S(port)); Set("Baud", baud); Set("Origins", $"[ {S(server)} ]"); Set("Server", S(key == "" ? "" : server)); Set("Key", S(key)); Set("PublicKey", S(publicKey));
        return text;
    }
}
