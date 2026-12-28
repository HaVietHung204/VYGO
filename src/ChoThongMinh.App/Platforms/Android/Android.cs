using Android.App;
using Android.Content.PM;
using Android.Runtime;
using Android.Webkit;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace ChoThongMinh.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity;

[Application]
public class MainApplication(nint handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

/// <summary>Cho giao diện dùng micro và camera sau khi người dùng đồng ý, và hiện ảnh từ máy chủ trong mạng nội bộ.</summary>
public class WebHandler : BlazorWebViewHandler
{
    protected override void ConnectHandler(Android.Webkit.WebView view)
    {
        base.ConnectHandler(view);
        view.Settings.MediaPlaybackRequiresUserGesture = false;
        // Chỉ khi máy chủ là http trong mạng nội bộ thì mới cho tải ảnh http.
        if (ServerAddress.Saved?.StartsWith("http://") == true) view.Settings.MixedContentMode = MixedContentHandling.CompatibilityMode;
        view.SetWebChromeClient(new Chrome(view.WebChromeClient));
    }

    /// <summary>Giữ nguyên phần chọn tệp có sẵn của MAUI, chỉ thêm phần xin quyền.</summary>
    class Chrome(WebChromeClient? inner) : WebChromeClient
    {
        public override bool OnShowFileChooser(Android.Webkit.WebView? view, IValueCallback? callback, FileChooserParams? p) => inner?.OnShowFileChooser(view, callback, p) ?? base.OnShowFileChooser(view, callback, p);
        public override bool OnCreateWindow(Android.Webkit.WebView? view, bool dialog, bool gesture, Android.OS.Message? m) => inner?.OnCreateWindow(view, dialog, gesture, m) ?? base.OnCreateWindow(view, dialog, gesture, m);
        public override void OnPermissionRequest(PermissionRequest? request)
        {
            if (request is null) return;
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                var ok = new List<string>();
                foreach (var r in request.GetResources() ?? [])
                    if (r == PermissionRequest.ResourceAudioCapture && await Permissions.RequestAsync<Permissions.Microphone>() == PermissionStatus.Granted
                        || r == PermissionRequest.ResourceVideoCapture && await Permissions.RequestAsync<Permissions.Camera>() == PermissionStatus.Granted) ok.Add(r);
                if (ok.Count > 0) request.Grant([.. ok]); else request.Deny();
            });
        }
    }
}
