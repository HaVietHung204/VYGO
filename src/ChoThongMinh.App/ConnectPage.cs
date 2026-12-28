using ChoThongMinh.Contracts;

namespace ChoThongMinh.App;

public static class ServerAddress
{
    public static string? Saved { get => Preferences.Get("may-chu", null as string); set => Preferences.Set("may-chu", value); }
}

/// <summary>Nhập địa chỉ máy chủ. Thử nối được rồi mới lưu.</summary>
public class ConnectPage : ContentPage
{
    readonly Entry _url = new() { Text = ServerAddress.Saved, Placeholder = "Ví dụ: 192.168.1.10:5080", Keyboard = Keyboard.Url, FontSize = 18 };
    readonly Label _error = new() { TextColor = Color.FromArgb("#b3261e"), FontSize = 16 };
    readonly Button _go = new() { Text = "Nối", FontSize = 18 };

    public ConnectPage()
    {
        _go.Clicked += async (_, _) => await Connect();
        var stack = new VerticalStackLayout { Padding = 24, Spacing = 16, VerticalOptions = LayoutOptions.Start, Children = { new Label { Text = "Chợ thông minh", FontSize = 28, FontAttributes = FontAttributes.Bold }, new Label { Text = "Địa chỉ máy chủ của chợ. Hỏi ban quản lý nếu bạn chưa có.", FontSize = 16 }, _url, _error, _go } };
        if (ServerAddress.Saved is not null) { var back = new Button { Text = "Quay lại", FontSize = 18 }; back.Clicked += (_, _) => MobileApp.Show(new WebPage()); stack.Children.Add(back); }
        Content = stack; SafeAreaEdges = SafeAreaEdges.All; MobileApp.NoMinimum([this, stack, .. stack.Children.Cast<VisualElement>()]);
    }

    async Task Connect()
    {
        if (ServerUrl.Clean(_url.Text) is not { } url) { _error.Text = "Địa chỉ chưa đúng. Máy chủ ngoài mạng nội bộ phải dùng https."; return; }
        _go.IsEnabled = false; _error.Text = "";
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            if (!(await http.GetStringAsync(url + "api/v1/version")).Contains("\"build\"")) throw new HttpRequestException();
            // Phiên của máy chủ cũ không được gửi sang máy chủ khác.
            if (url != ServerAddress.Saved) await new PhoneHost().SetToken(null);
            ServerAddress.Saved = url; MobileApp.Show(new WebPage());
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { _error.Text = "Không thấy máy chủ ở địa chỉ này. Kiểm tra Wi-Fi và địa chỉ."; }
        finally { _go.IsEnabled = true; }
    }
}
