// Thu một câu nói thành WAV 16 kHz, tự dừng khi người nói ngừng. Trình duyệt chỉ cho dùng micro trên localhost hoặc HTTPS.
const RATE = 16000, MAX = 15, QUIET = 1.2, WAIT = 6;
let done = null;

const worklet = URL.createObjectURL(new Blob([`registerProcessor("tap", class extends AudioWorkletProcessor {
    process(i) { if (i[0][0]) this.port.postMessage(i[0][0].slice()); return true; }
});`], { type: "text/javascript" }));

/** Trả về {error} hoặc {wav}. Bấm lần nữa thì gọi stop() để kết thúc sớm. */
export async function record() {
    if (!navigator.mediaDevices) return { error: "Trình duyệt chặn micro. Hãy mở trang bằng localhost hoặc HTTPS." };
    let stream, ctx;
    try {
        stream = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true } });
        ctx = new AudioContext({ sampleRate: RATE });
        await ctx.audioWorklet.addModule(worklet);
        const parts = [], tap = new AudioWorkletNode(ctx, "tap", { channelCount: 1, channelCountMode: "explicit" });
        let count = 0, sum = 0, n = 0, floor = 1, peak = 0, quiet = 0, spoke = false;
        await new Promise(resolve => {
            done = resolve;
            stream.getAudioTracks()[0].onended = resolve; // rút micro giữa chừng
            tap.port.onmessage = e => {
                const d = e.data; parts.push(d); count += d.length;
                for (const x of d) sum += x * x;
                n += d.length;
                if (n >= RATE / 10) {
                    // Mức ồn nền lấy từ lúc êm nhất, vì chợ không bao giờ im hẳn.
                    const level = Math.sqrt(sum / n); sum = n = 0;
                    floor = Math.min(floor, Math.max(level, 0.001)); peak = Math.max(peak, level);
                    if (level > Math.max(floor * 3, 0.01)) spoke = true;
                    quiet = level < Math.max(floor * 2, peak * 0.15) ? quiet + 0.1 : 0;
                }
                const t = count / RATE;
                if (t >= MAX || spoke && quiet >= QUIET || !spoke && t >= WAIT) resolve();
            };
            ctx.createMediaStreamSource(stream).connect(tap);
        });
        return { wav: wav(parts, count) };
    } catch (e) {
        return { error: e.name === "NotFoundError" ? "Không thấy micro nào." : e.name === "NotAllowedError" ? "Chưa cho phép dùng micro." : "Không mở được micro. Có thể chương trình khác đang dùng." };
    } finally {
        done = null;
        stream?.getTracks().forEach(t => t.stop());
        await ctx?.close();
    }
}
export function stop() { done?.(); }

function wav(parts, count) {
    const b = new DataView(new ArrayBuffer(44 + count * 2)), text = (p, s) => [...s].forEach((c, i) => b.setUint8(p + i, c.charCodeAt(0)));
    text(0, "RIFF"); b.setUint32(4, 36 + count * 2, true); text(8, "WAVEfmt "); b.setUint32(16, 16, true); b.setUint16(20, 1, true); b.setUint16(22, 1, true);
    b.setUint32(24, RATE, true); b.setUint32(28, RATE * 2, true); b.setUint16(32, 2, true); b.setUint16(34, 16, true); text(36, "data"); b.setUint32(40, count * 2, true);
    let p = 44;
    for (const d of parts) for (const x of d) { b.setInt16(p, Math.max(-1, Math.min(1, x)) * 32767, true); p += 2; }
    return new Uint8Array(b.buffer);
}
