using System.Net;
using System.Text;
using ChoThongMinh.Contracts;
using Microsoft.JSInterop;

namespace ChoThongMinh.Ui.Services;

public class PrintSettings { public int Paper { get; set; } = 58; public string Label { get; set; } = "50x30"; public bool Auto { get; set; } }

/// <summary>In phiếu và tem qua máy in cài trên máy tính. Chạy Chrome với --kiosk-printing thì in thẳng, không hỏi.</summary>
public class Printer(IJSRuntime js, LocalStore store)
{
    IJSObjectReference? _js; bool _loaded;
    public PrintSettings Settings { get; private set; } = new();
    public async Task Load() { if (_loaded) return; _loaded = true; Settings = await store.Get<PrintSettings>("ctm_in") ?? new(); }
    public Task Save() => store.Set("ctm_in", Settings);

    async Task Print(string html, string page) { _js ??= await js.InvokeAsync<IJSObjectReference>("import", "./_content/ChoThongMinh.Ui/print.js"); await _js.InvokeVoidAsync("print", html, page); }
    public Task Receipt(StallDto s, SaleDto sale) => Print(ReceiptHtml(s, sale), $"{Settings.Paper}mm auto");
    public Task Qr(StallDto s, PaymentQrDto q) => Print($"<div class='r c'><h1>{E(s.Name)}</h1><p>Quét để trả tiền</p>{q.Svg}<p>{E(q.BankName)}, {E(q.Account)}<br>{E(q.AccountName)}</p><p class='t'><span>Số tiền</span><span>{Texts.Money(q.Amount)}</span></p></div>", $"{Settings.Paper}mm auto");
    public Task Label(StallDto s, string name, Unit unit, decimal quantity, decimal price)
    {
        var wh = Settings.Label.Split('x');
        return Print(LabelHtml(s, name, unit, quantity, price, DateTime.Now), $"{wh[0]}mm {wh[1]}mm");
    }

    static string E(string s) => WebUtility.HtmlEncode(s);
    public static string ReceiptHtml(StallDto s, SaleDto sale)
    {
        var b = new StringBuilder($"<div class='r'><div class='c'><h1>{E(s.Name)}</h1><p>Quầy {E(s.Code)}, {E(s.MarketName)}</p></div>");
        b.Append($"<p>{(sale.Number == 0 ? "Chờ gửi, chưa có số" : "Số " + sale.Number)}, {sale.At.ToLocalTime():HH:mm dd/MM/yyyy}</p><table>");
        foreach (var i in sale.Items) b.Append($"<tr><td>{E(i.Name)}<br>{Texts.Number(i.Quantity)} {i.Unit.Name()} × {Texts.Number(i.UnitPrice)}</td><td>{Texts.Number(i.Amount)}</td></tr>");
        b.Append($"</table><p class='t'><span>Tổng</span><span>{Texts.Money(sale.Total)}</span></p><p>{(sale.Payment == PaymentMethod.Cash ? "Tiền mặt" : "Chuyển khoản")}{(sale.Status == SaleStatus.Cancelled ? ", ĐÃ HỦY" : "")}</p>");
        return b.Append("<p class='c'>Phiếu tính tiền, không phải hóa đơn thuế.<br>Cảm ơn quý khách.</p></div>").ToString();
    }
    public static string LabelHtml(StallDto s, string name, Unit unit, decimal quantity, decimal price, DateTime at) =>
        $"<div class='l'><b>{E(name)}</b><span>{Texts.Number(quantity)} {unit.Name()} × {Texts.Number(price)} đ</span><span class='t'><span>{Texts.Money(SaleMath.Amount(quantity, price))}</span></span><span>{E(s.Name)}, {at:HH:mm dd/MM/yyyy}</span></div>";
}
