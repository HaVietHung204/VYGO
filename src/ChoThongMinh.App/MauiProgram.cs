using ChoThongMinh.Ui.Services;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace ChoThongMinh.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var b = MauiApp.CreateBuilder(); b.UseMauiApp<MobileApp>(); b.Services.AddMauiBlazorWebView();
#if DEBUG
        b.Services.AddBlazorWebViewDeveloperTools();
#endif
#if ANDROID
        b.ConfigureMauiHandlers(h => h.AddHandler<BlazorWebView, WebHandler>());
#endif
        // Mỗi lần mở lại trang (đổi máy chủ) là một phạm vi mới, nên địa chỉ luôn là địa chỉ vừa chọn.
        b.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(ServerAddress.Saved!), Timeout = TimeSpan.FromMinutes(5) });
        b.Services.AddScoped<IAppHost, PhoneHost>().AddScoped<LocalStore>().AddScoped<Ui.Services.Api>().AddScoped<Outbox>().AddScoped<Printer>().AddScoped<Toasts>().AddScoped<Cart>()
            .AddScoped<Speaker>().AddScoped<ScaleSwitch>().AddScoped<IScale>(s => s.GetRequiredService<ScaleSwitch>());
        return b.Build();
    }
}

public class MobileApp : Application
{
    protected override Window CreateWindow(IActivationState? state) => new(ServerAddress.Saved is null ? new ConnectPage() : new WebPage());
    public static void Show(Page p) => Current!.Windows[0].Page = p;

    /// <summary>
    /// MAUI để kích thước tối thiểu là NaN khi không đặt. Trên máy ảo Android x64, NaN đổi sang số nguyên thành số rất lớn và mọi thứ tràn khỏi màn hình.
    /// Đặt hẳn 0 thì chạy đúng ở mọi máy.
    /// </summary>
    public static void NoMinimum(params IEnumerable<VisualElement> all) { foreach (var v in all) v.MinimumWidthRequest = v.MinimumHeightRequest = 0; }
}

/// <summary>Cất mã phiên trong kho bảo mật của điện thoại (Android Keystore).</summary>
public class PhoneHost : IAppHost
{
    const string Key = "ctm_phien";
    // Khôi phục máy từ bản sao lưu thì khóa cũ không mở được nữa: coi như chưa đăng nhập.
    public async Task<string?> GetToken() { try { return await SecureStorage.GetAsync(Key); } catch (Exception) { SecureStorage.Remove(Key); return null; } }
    public async Task SetToken(string? token) { if (token is null) SecureStorage.Remove(Key); else await SecureStorage.SetAsync(Key, token); }
    public void ChangeServer() => MainThread.BeginInvokeOnMainThread(() => MobileApp.Show(new ConnectPage()));
}

public class WebPage : ContentPage
{
    readonly BlazorWebView _web = new() { HostPage = "wwwroot/index.html" };
    public WebPage() { _web.RootComponents.Add(new() { Selector = "#app", ComponentType = typeof(Ui.App) }); Content = _web; SafeAreaEdges = SafeAreaEdges.All; MobileApp.NoMinimum(this, _web); }
    /// <summary>Nút quay lại của điện thoại: về trang trước, hết trang thì mới thoát.</summary>
    protected override bool OnBackButtonPressed()
    {
#if ANDROID
        if (_web.Handler?.PlatformView is Android.Webkit.WebView v && v.CanGoBack()) { v.GoBack(); return true; }
#endif
        return base.OnBackButtonPressed();
    }
}
