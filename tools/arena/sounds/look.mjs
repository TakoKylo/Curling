// What a recording is made of: bands, and where its hits are. node look.mjs bands|hits|steady <id>...
import { load, spectrum, bands, envelope, onsets, db, loudness, RATE } from './lib.mjs';
const [what, ...ids] = process.argv.slice(2);
for (const id of ids) {
  const x = load(`sources/${id}.mp3`)[0], n = x.length;
  const len = Math.min(n, 1 << 21), p = spectrum(x, Math.floor((n - len) / 2), len);
  console.log(`${id}  ${(n / RATE).toFixed(1)} s  ${loudness([x]).toFixed(1)} LUFS   31..16k: ${bands(p).join(' ')}`);
  if (what === 'hits') {
    const e = envelope(x, 2), list = onsets(x, { over: 14, floor: -45, gap: 0.15, ms: 2 });
    console.log('   ' + list.map(t => {
      const a = Math.round(t * RATE), s = spectrum(x, a, Math.round(0.12 * RATE)); let c = 0, w = 0, top = 0;
      for (let i = 1; i < s.length; i++) { c += s[i] * i; w += s[i]; }
      for (let i = Math.round(t * 500); i < Math.min(e.length, Math.round(t * 500) + 30); i++) top = Math.max(top, e[i]);
      let end = Math.round(t * 500); let peak = end; for (let i = end; i < Math.min(e.length, end + 30); i++) if (e[i] > e[peak]) peak = i;
      end = peak; while (end < e.length && e[end] > e[peak] * 0.1) end++;
      return `${t.toFixed(3)}(${db(top).toFixed(0)}dB,${Math.round(c / w * RATE / s.n)}Hz,${((end - peak) * 2)}ms)`;
    }).join(' '));
  }
  if (what === 'steady') {        // the stretches of 6 s whose loudness changes least
    const e = envelope(x, 50), w = 120, out = [];
    for (let i = 0; i + w < e.length; i += 10) { let m = 0, s = 0; for (let k = 0; k < w; k++) m += db(e[i + k]); m /= w; for (let k = 0; k < w; k++) s += (db(e[i + k]) - m) ** 2; out.push([Math.sqrt(s / w), i * 0.05, m]); }
    out.sort((a, b) => a[0] - b[0]); console.log('   ' + out.slice(0, 5).map(([s, t, m]) => `${t.toFixed(1)}s ±${s.toFixed(1)}dB at ${m.toFixed(0)}`).join('   '));
  }
}
