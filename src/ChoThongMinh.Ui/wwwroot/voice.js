// Đọc to bằng giọng có sẵn của máy. Ưu tiên giọng cài trên máy để không phụ thuộc mạng.
const vi = () => { const v = speechSynthesis.getVoices().filter(x => x.lang.toLowerCase().startsWith("vi")); return v.find(x => x.localService) ?? v[0]; };
export async function ready() {
    if (!window.speechSynthesis) return false;
    for (let i = 0; i < 10 && !vi(); i++) await new Promise(r => setTimeout(r, 200)); // trình duyệt nạp danh sách giọng hơi chậm
    return !!vi();
}
export function say(text) {
    const v = vi(); if (!v) return;
    speechSynthesis.cancel(); // món mới thì bỏ câu cũ, không đọc dồn
    const u = new SpeechSynthesisUtterance(text); u.voice = v; u.lang = v.lang; speechSynthesis.speak(u);
}
