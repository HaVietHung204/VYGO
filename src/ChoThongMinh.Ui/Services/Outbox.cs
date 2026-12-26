using ChoThongMinh.Contracts;

namespace ChoThongMinh.Ui.Services;

/// <summary>Hóa đơn đã thu tiền nhưng máy chủ chưa nhận. Error: lần gửi gần nhất bị máy chủ từ chối.</summary>
public class PendingSale
{
    public Guid StallId { get; set; } public DateTime At { get; set; } public CreateSaleRequest Request { get; set; } = null!; public List<string> Names { get; set; } = []; public List<Unit> Units { get; set; } = []; public string? Error { get; set; }
    /// <summary>Dạng hóa đơn để xem và in. Số 0 nghĩa là chưa có số.</summary>
    public SaleDto ToDto() => new(Request.RequestId, 0, At, Request.Payment, SaleStatus.Completed, Request.Items.Sum(i => SaleMath.Amount(i.Quantity, i.UnitPrice)), "",
        Request.Items.Select((i, n) => new SaleItemDto(i.ProductId, Names[n], Units[n], i.Quantity, i.UnitPrice, SaleMath.Amount(i.Quantity, i.UnitPrice), null)).ToList());
}

/// <summary>
/// Ghi hóa đơn xuống máy trước rồi mới gửi, gửi được mới xóa. Mỗi hóa đơn một khóa riêng để hai cửa sổ không ghi đè nhau.
/// Gửi lại nhiều lần vẫn chỉ ra một hóa đơn vì máy chủ nhận ra RequestId.
/// </summary>
public class Outbox(Api api, LocalStore store)
{
    const string Prefix = "ctm_ban_"; bool _sending; readonly HashSet<Guid> _busy = [];
    public List<PendingSale> Items { get; private set; } = [];

    public async Task Load()
    {
        var list = new List<PendingSale>();
        foreach (var k in await store.Keys(Prefix)) if (await store.Get<PendingSale>(k) is { Request: not null } p) list.Add(p);
        Items = list.OrderBy(p => p.At).ToList();
    }

    /// <summary>Trả về hóa đơn của máy chủ, hoặc null khi đã giữ lại trên máy để gửi sau.</summary>
    public async Task<SaleDto?> Send(PendingSale p)
    {
        var id = p.Request.RequestId; _busy.Add(id);
        try
        {
            var kept = await store.Set(Prefix + id, p);
            try { var s = await api.Post<SaleDto>($"stalls/{p.StallId}/sales", p.Request, 8); await store.Remove(Prefix + id); Items.RemoveAll(x => x.Request.RequestId == id); return s; }
            catch (ApiException e) when (kept && Later(e)) { Items.RemoveAll(x => x.Request.RequestId == id); Items.Add(p); return null; }
            // Máy chủ từ chối thì hóa đơn vẫn nằm trên màn hình để người bán sửa.
            catch (ApiException) { await store.Remove(Prefix + id); throw; }
        }
        finally { _busy.Remove(id); }
    }
    /// <summary>Mất mạng, máy chủ hỏng hoặc hết phiên đăng nhập: không phải lỗi của hóa đơn.</summary>
    static bool Later(ApiException e) => e.Status is 0 or 401 or 429 or >= 500;

    /// <summary>Gửi các hóa đơn còn giữ. Trả về số hóa đơn vừa gửi được.</summary>
    public async Task<int> Flush()
    {
        if (_sending) return 0;
        _sending = true; var sent = 0;
        try
        {
            await Load();
            foreach (var p in Items.Where(p => !_busy.Contains(p.Request.RequestId)).ToList())
            {
                p.Request.SecondsAgo = (int)Math.Clamp((DateTime.UtcNow - p.At).TotalSeconds, 1, 60 * 60 * 24 * 60);
                try { await api.Post($"stalls/{p.StallId}/sales", p.Request, 15); await store.Remove(Prefix + p.Request.RequestId); Items.Remove(p); sent++; }
                catch (ApiException e) when (e.Status is 0 or 401 or 429) { break; }
                // Một hóa đơn bị từ chối không được chặn các hóa đơn sau. Vẫn giữ lại và báo cho người bán.
                catch (ApiException e) { if (p.Error != e.Message) { p.Error = e.Message; await store.Set(Prefix + p.Request.RequestId, p); } }
            }
            return sent;
        }
        finally { _sending = false; }
    }
    public async Task Drop(PendingSale p) { await store.Remove(Prefix + p.Request.RequestId); Items.Remove(p); }
}
