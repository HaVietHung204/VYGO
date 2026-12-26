using ChoThongMinh.Ui.Services;
using Microsoft.AspNetCore.Components;

namespace ChoThongMinh.Ui.Shared;

public abstract class PageBase : ComponentBase
{
    [Inject] protected Api Api { get; set; } = null!;
    [Inject] protected Toasts Toast { get; set; } = null!;
    [Inject] protected NavigationManager Nav { get; set; } = null!;
    /// <summary>Đang gửi: khóa nút để không bấm hai lần.</summary>
    protected bool Busy;

    protected async Task<bool> Run(Func<Task> work, string? done = null)
    {
        if (Busy) return false;
        Busy = true;
        try { await work(); if (done is not null) Toast.Show(done); return true; }
        catch (ApiException e) { Toast.Show(e.Message, true); return false; }
        finally { Busy = false; }
    }

    protected bool NeedLogin()
    {
        if (Api.User is not null) return false;
        Nav.NavigateTo("dang-nhap?ve=" + Uri.EscapeDataString(Nav.ToBaseRelativePath(Nav.Uri)));
        return true;
    }
}
