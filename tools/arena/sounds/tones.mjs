// Humming in what should only be noise: where the spectrum sticks out of its surroundings.
import { load, fft, db, RATE } from './lib.mjs';
for (const f of process.argv.slice(2)) {
  const x = load(f)[0], n = 1 << 15, p = new Float64Array(n / 2); let c = 0;
  for (let a = 0; a + n <= x.length; a += n / 2, c++) { const re = new Float64Array(n), im = new Float64Array(n); for (let i = 0; i < n; i++) re[i] = x[a + i] * (0.5 - 0.5 * Math.cos(2 * Math.PI * i / n)); fft(re, im); for (let i = 0; i < n / 2; i++) p[i] += re[i] ** 2 + im[i] ** 2; }
  const out = []; for (let i = 20; i < n / 2 - 40; i++) { const w = Math.max(8, Math.round(i * 0.06)); let s = 0, k = 0; for (let j = Math.max(1, i - w); j <= i + w && j < n / 2; j++) if (Math.abs(j - i) > 3) { s += p[j]; k++; } const over = 10 * Math.log10(p[i] / (s / k)); if (over > 7 && p[i] >= p[i - 1] && p[i] >= p[i + 1]) out.push([i * RATE / n, over, 10 * Math.log10(p[i] / c)]); }
  console.log(f, c, 'parts:', out.sort((a, b) => b[1] - a[1]).slice(0, 14).map(([h, o, l]) => `${h.toFixed(0)}Hz +${o.toFixed(0)}dB(${l.toFixed(0)})`).join('  '));
}
