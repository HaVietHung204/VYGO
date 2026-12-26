// In một mảnh HTML trên khổ giấy riêng, không đụng tới trang đang mở.
export function print(html, page) {
    const f = document.createElement("iframe"); f.style.cssText = "position:fixed;width:0;height:0;border:0"; f.title = "In";
    f.srcdoc = `<!DOCTYPE html><meta charset="utf-8"><style>@page{size:${page};margin:0}${css}</style>${html}`;
    f.onload = () => { f.contentWindow.onafterprint = () => setTimeout(() => f.remove(), 500); f.contentWindow.focus(); f.contentWindow.print(); };
    document.body.append(f);
}
const css = `*{box-sizing:border-box}body{margin:0;color:#000;font:12px/1.35 Arial,sans-serif}h1{font-size:15px;margin:0}p{margin:2px 0}.c{text-align:center}
.r{padding:3mm 3mm 8mm}table{width:100%;border-collapse:collapse;margin:4px 0;border-block:1px dashed #000}td{padding:2px 0;vertical-align:top}td:last-child{text-align:right;white-space:nowrap;padding-left:6px}.t{font-size:17px;font-weight:700;display:flex;justify-content:space-between}svg{display:block;width:36mm;margin:2mm auto}
.l{padding:1.5mm 2mm;height:100vh;overflow:hidden;display:flex;flex-direction:column;justify-content:space-between;font-size:10px;line-height:1.2}.l b{font-size:14px;max-height:2.4em;overflow:hidden}.l .t{font-size:16px}`;
