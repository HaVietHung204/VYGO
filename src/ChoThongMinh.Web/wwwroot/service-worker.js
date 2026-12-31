// Giữ bản sao trang web trên máy để màn hình cân mở được khi mất mạng. Không bao giờ giữ dữ liệu /api.
const CACHE = "ctm-1", HASHED = /\/_framework\/.+\.[a-z0-9]{10}\.\w+$/; // tên có mã băm: nội dung không đổi
self.addEventListener("install", () => self.skipWaiting());
self.addEventListener("activate", e => e.waitUntil(self.clients.claim()));
const skip = u => u.origin !== location.origin || /^\/(api|api-docs|openapi|health|ket-noi|chung-chi\.crt)(\/|$)/.test(u.pathname);

self.addEventListener("fetch", e => {
    const u = new URL(e.request.url);
    if (e.request.method !== "GET" || skip(u)) return;
    e.respondWith(answer(e.request, u));
});
async function answer(req, u) {
    const c = await caches.open(CACHE), key = req.mode === "navigate" ? "/index.html" : u.pathname, old = await c.match(key);
    if (old && HASHED.test(u.pathname)) return old;
    const net = fetch(req).then(async r => { if (r.ok) await c.put(key, r.clone()).catch(() => { }); return r; });
    if (!old) return net;
    // Mạng chập chờn thì đợi tối đa 3 giây rồi dùng bản đã giữ.
    return Promise.race([net.then(r => r.ok ? r : old).catch(() => old), new Promise(r => setTimeout(r, 3000, old))]);
}
// Trang báo các tệp nó đã dùng: giữ đủ tệp cho lần mở sau, bỏ tệp của bản cũ.
self.addEventListener("message", e => e.waitUntil((async () => {
    const c = await caches.open(CACHE), used = new Set(e.data.map(x => new URL(x)).filter(u => !skip(u)).map(u => u.pathname));
    if (!await c.match("/index.html")) { const r = await fetch("/index.html"); if (r.ok) await c.put("/index.html", r); }
    for (const p of used) if (!await c.match(p)) { const r = await fetch(p).catch(() => null); if (r?.ok) await c.put(p, r); }
    for (const k of await c.keys()) { const p = new URL(k.url).pathname; if (HASHED.test(p) && !used.has(p)) await c.delete(k); }
})()));
