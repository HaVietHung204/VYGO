using System.Text.Json;
using ChoThongMinh.Contracts;
using Microsoft.JSInterop;

namespace ChoThongMinh.Ui.Services;

/// <summary>Giỏ hàng của khách, giữ trong trình duyệt nên tải lại trang không mất. Mỗi giỏ chỉ thuộc một chợ.</summary>
public class Cart(IJSRuntime js)
{
    public class Row { public ProductDto Product { get; set; } = null!; public decimal Quantity { get; set; } }
    class Saved { public Guid Market { get; set; } public Guid Request { get; set; } public List<Row> Rows { get; set; } = []; }
    const string Key = "ctm_gio"; Saved _s = new(); bool _loaded;

    public Guid Market => _s.Market;
    /// <summary>Đổi mỗi khi giỏ đổi, nên bấm đặt hai lần vẫn chỉ ra một đơn.</summary>
    public Guid Request => _s.Request;
    public IReadOnlyList<Row> Rows => _s.Rows;
    public decimal Total => _s.Rows.Sum(r => SaleMath.Amount(r.Quantity, r.Product.Price));
    public event Action? Changed;

    public async Task Load()
    {
        if (_loaded) return;
        _loaded = true;
        try { if (await js.InvokeAsync<string?>("localStorage.getItem", Key) is { } t) _s = JsonSerializer.Deserialize<Saved>(t) ?? new(); }
        catch (Exception e) when (e is JsonException or JSException) { /* Giỏ cũ hỏng hoặc trình duyệt chặn lưu: bắt đầu giỏ mới. */ }
        _s.Rows.RemoveAll(r => r.Product is null || r.Quantity <= 0);
        Changed?.Invoke();
    }

    static decimal Step(Unit u) => u is Unit.Kilogram ? 0.1m : u is Unit.Liter ? 0.5m : 1;
    public decimal Of(Guid product) => _s.Rows.FirstOrDefault(r => r.Product.Id == product)?.Quantity ?? 0;

    /// <summary>false khi giỏ đang có hàng của chợ khác.</summary>
    public async Task<bool> Add(Guid market, ProductDto p, int steps)
    {
        if (_s.Rows.Count > 0 && _s.Market != market) return false;
        var r = _s.Rows.FirstOrDefault(x => x.Product.Id == p.Id);
        if (r is null) { r = new() { Product = p, Quantity = p.Unit is Unit.Kilogram ? 0.5m : 1 }; _s.Rows.Add(r); }
        else { r.Product = p; r.Quantity = Math.Min(1000, r.Quantity + steps * Step(p.Unit)); }
        if (r.Quantity <= 0) _s.Rows.Remove(r);
        _s.Market = market; await Save(); return true;
    }
    public async Task Remove(Guid product) { _s.Rows.RemoveAll(r => r.Product.Id == product); await Save(); }
    public async Task Clear() { _s.Rows.Clear(); await Save(); }

    async Task Save()
    {
        _s.Request = Guid.CreateVersion7(); Changed?.Invoke();
        try { await js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(_s)); } catch (JSException) { }
    }
}
