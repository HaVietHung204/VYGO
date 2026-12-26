// Mở camera và chụp một khung hình. Trình duyệt chỉ cho dùng camera trên localhost hoặc HTTPS.
export async function start(video) {
    if (!navigator.mediaDevices) return "Trình duyệt chặn camera. Hãy mở trang bằng localhost hoặc HTTPS.";
    try {
        video.srcObject = await navigator.mediaDevices.getUserMedia({ video: { width: { ideal: 640 }, facingMode: "environment" } });
        await video.play();
        return null;
    } catch (e) {
        return e.name === "NotFoundError" ? "Không thấy camera nào." : e.name === "NotAllowedError" ? "Chưa cho phép dùng camera." : "Không mở được camera. Có thể chương trình khác đang dùng.";
    }
}
export async function grab(video) {
    if (!video.videoWidth) return null;
    const side = Math.min(video.videoWidth, video.videoHeight), c = document.createElement("canvas");
    c.width = c.height = 320;
    c.getContext("2d").drawImage(video, (video.videoWidth - side) / 2, (video.videoHeight - side) / 2, side, side, 0, 0, 320, 320);
    const b = await new Promise(r => c.toBlob(r, "image/jpeg", 0.9));
    return new Uint8Array(await b.arrayBuffer());
}
export function stop(video) { video?.srcObject?.getTracks().forEach(t => t.stop()); }
