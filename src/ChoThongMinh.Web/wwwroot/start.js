// Chỉ chạy ở localhost hoặc HTTPS. Đợi trang tải xong mới báo danh sách tệp.
if ("serviceWorker" in navigator) navigator.serviceWorker.register("service-worker.js").then(() => navigator.serviceWorker.ready).then(r => {
    const tell = () => document.querySelector("main") ? setTimeout(() => r.active.postMessage([location.origin + "/", ...performance.getEntriesByType("resource").map(x => x.name),
        ...["voice", "camera", "mic", "print"].map(x => `${location.origin}/_content/ChoThongMinh.Ui/${x}.js`)]), 3000) : setTimeout(tell, 500);
    tell();
}).catch(() => { });
