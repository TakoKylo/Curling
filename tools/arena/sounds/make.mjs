// Makes what curling sounds like out of recordings from freesound.org (all CC0, see README.md): a stone over the
// pebbles, a brush on the ice, granite on granite, a stone into the foam, and shoes.
//   node make.mjs [name...]     into out, with a table of what came out
import fs from 'fs';
import path from 'path';
import { load, saveWav, fft, spectrum, bands, envelope, loudness, low, high, bell, shelfHigh, db, power, RATE } from './lib.mjs';
const here = path.dirname(new URL(import.meta.url).pathname).replace(/^\/([A-Za-z]:)/, '$1');
const only = process.argv.slice(2), sounds = {};
const source = (id, from = 0, seconds = 0) => load(`${here}/sources/${id}.mp3`, 1, from, seconds)[0];
/// Its loudness (LUFS): of all of it, or of the loudest `window` seconds of it.
const make = (name, target, window, how) => { if (!only.length || only.some(o => name.startsWith(o))) sounds[name] = { target, window, how }; };

// ---- tools ----
const samples = s => Math.round(s * RATE);
const gain = (x, d) => { const g = power(d); return x.map(v => v * g); };
const level = (x, target, window = 0) => gain(x, target - loudness([x], window));
function mix(...list) {     // [sound, dB, later by seconds]
  const n = Math.max(...list.map(([x, , late = 0]) => x.length + samples(late))), out = new Float32Array(n);
  for (const [x, d = 0, late = 0] of list) { const g = power(d), s = samples(late); for (let i = 0; i < x.length; i++) out[i + s] += x[i] * g; }
  return out;
}
function part(x, from, seconds) { const y = new Float32Array(samples(seconds)), a = samples(from); for (let i = Math.max(0, -a); i < y.length && a + i < x.length; i++) y[i] = x[a + i]; return y; }
function fade(x, rise, fall) { const y = x.slice(), a = samples(rise), b = samples(fall); for (let i = 0; i < a && i < y.length; i++) y[i] *= Math.sin(Math.PI / 2 * i / a) ** 2; for (let i = 0; i < b && i < y.length; i++) y[y.length - 1 - i] *= Math.sin(Math.PI / 2 * i / b) ** 2; return y; }
function pitched(x, by) {       // 0.9 is deeper and longer
  if (by === 1) return x; if (by > 1) x = low(low(x, RATE / 2 / by * 0.9), RATE / 2 / by * 0.9);
  const y = new Float32Array(Math.floor(x.length / by)), n = 16;
  for (let i = 0; i < y.length; i++) { const at = i * by, k0 = Math.floor(at); let v = 0; for (let k = k0 - n + 1; k <= k0 + n; k++) { const d = at - k; if (k < 0 || k >= x.length) continue; v += x[k] * (d === 0 ? 1 : Math.sin(Math.PI * d) / (Math.PI * d)) * (0.5 + 0.5 * Math.cos(Math.PI * d / n)); } y[i] = v; }
  return y;
}
/// A stretch that goes on for ever: its end runs into its beginning.
function ring(x, from, seconds, cross) {
  const a = samples(from), n = samples(seconds), c = samples(cross);
  if (a + n + c > x.length) throw new Error('too short for a ring: ' + x.length / RATE);
  const y = x.slice(a, a + n); for (let i = 0; i < c; i++) { const t = Math.PI / 2 * i / c; y[i] = x[a + i] * Math.sin(t) + x[a + n + i] * Math.cos(t); }
  return y;
}
/// Always as loud: the game makes it louder and softer. Only `most` dB up or down, within about `seconds`.
function steady(x, seconds, most = 18) {
  const ms = 5, e = envelope(x, ms), w = Math.max(1, Math.round(seconds * 1000 / ms / 2)), step = e.step, d = [];
  const sums = [0]; for (const v of e) sums.push(sums[sums.length - 1] + v * v);
  const at = i => { const a = Math.max(0, i - w), b = Math.min(e.length, i + w + 1); return Math.sqrt((sums[b] - sums[a]) / (b - a)); };
  const middle = Array.from(e, (_, i) => at(i)).sort((a, b) => a - b)[e.length >> 1];
  for (let i = 0; i < e.length; i++) d.push(Math.max(-most, Math.min(most, db(middle) - db(at(i)))));
  return x.map((v, i) => { const p = i / step - 0.5, k = Math.floor(p), f = p - k, a = d[Math.max(0, Math.min(d.length - 1, k))], b = d[Math.max(0, Math.min(d.length - 1, k + 1))]; return v * power(a + (b - a) * f); });
}
/// Takes out what sings: stone on stone squeals, a stone on ice doesn't. No part of the sound may stick out of its neighbours.
function calm(x, most = 1.6) {
  const n = 4096, hop = n / 4, out = new Float32Array(x.length + n), re = new Float64Array(n), im = new Float64Array(n), size = new Float64Array(n / 2 + 1), win = Float64Array.from({ length: n }, (_, i) => 0.5 - 0.5 * Math.cos(2 * Math.PI * i / n));
  for (let a = -n + hop; a < x.length; a += hop) {
    for (let i = 0; i < n; i++) { re[i] = (x[a + i] ?? 0) * win[i]; im[i] = 0; } fft(re, im);
    for (let i = 0; i <= n / 2; i++) size[i] = Math.hypot(re[i], im[i]);
    for (let i = 1; i < n / 2; i++) { const w = Math.max(6, Math.round(i * 0.05)), near = Array.from(size.subarray(Math.max(1, i - w), Math.min(n / 2, i + w + 1))).sort((p, q) => p - q), usual = near[near.length >> 1], g = Math.min(1, usual * most / (size[i] + 1e-12)); re[i] *= g; im[i] *= g; re[n - i] *= g; im[n - i] *= g; }
    fft(im, re);        // swapped: the way back
    for (let i = 0; i < n; i++) if (a + i >= 0 && a + i < x.length) out[a + i] += re[i] * win[i] / n / 1.5;
  }
  return out.slice(0, x.length);
}
function random(seed) { return () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
function noise(seed, seconds) { const next = random(seed), x = new Float32Array(samples(seconds)); for (let i = 0; i < x.length; i++) x[i] = next() * 2 - 1; return x; }
/// What sticks out above -1.2 dB is rounded off.
const round = x => { const limit = power(-1.2), knee = limit * 0.7; return x.map(v => { const m = Math.abs(v); return m <= knee ? v : Math.sign(v) * (knee + (limit - knee) * Math.tanh((m - knee) / (limit - knee))); }); };
/// The hall answers: thousands of small echoes that die away.
function hall(x, seconds, dull, seed) {
  const next = random(seed), n = samples(seconds * 1.3), out = new Float32Array(x.length + n), wet = low(high(x, 120), dull);
  for (let k = 0; k < 900; k++) {
    const at = 0.018 + (seconds * 1.25) * (k / 900) ** 1.25, s = samples(at + next() * 0.002), g = power(-60 * at / seconds) * (next() < 0.5 ? -1 : 1) * (0.5 + 0.5 * next());
    for (let i = 0; i < wet.length && s + i < out.length; i++) out[s + i] += wet[i] * g;
  }
  return out;
}
/// One hit out of a recording: from 3 ms before it, with the recording's own noise taken down behind it.
function hit(id, at, seconds, { from = 60, to = 0, pitch = 1, fall = 0.08 } = {}) {
  let x = part(source(id), at - 0.1, seconds * pitch + 0.3); x = high(high(x, from), from); if (to) x = low(low(x, to), to);
  const e = envelope(x, 1); let top = 0, first = 40; for (let i = first; i < 260 && i < e.length; i++) top = Math.max(top, e[i]); while (first < 260 && e[first] < top * power(-24)) first++;
  return fade(pitched(x.slice(Math.max(0, first * e.step - samples(0.003))), pitch).slice(0, samples(seconds)), 0.001, fall);
}

// ---- a stone on its way ----
// Three things at once: the granite's running band grinding over the pebbles, the hollow rumble of 20 kilos on thin
// ice, and the hiss of what it scrapes off.
make('slide', -19, 0, () => {
  const grind = steady(calm(low(low(high(pitched(source('424169', 34, 16), 0.62), 90), 2600), 5200)), 0.5);
  const rumble = steady(calm(low(low(high(pitched(source('316688', 2, 16), 0.60), 48), 420), 700), 2.2), 0.35);
  const hiss = steady(calm(high(low(source('424169', 6, 16), 7500), 1800)), 0.3);
  const deep = low(low(high(noise(7, 16), 45), 110), 160);
  const all = mix([level(rumble, -20), 0], [level(grind, -20), -3.5], [level(hiss, -20), -17], [level(deep, -20), -7]);
  // No two seconds are the same: the ice isn't.
  const next = random(5), swell = Array.from({ length: 80 }, () => next() * 2 - 1);
  const moved = all.map((v, i) => { const p = i / RATE / 0.55, k = Math.floor(p), f = p - k, s = f * f * (3 - 2 * f); return v * power(1.6 * (swell[k % 80] * (1 - s) + swell[(k + 1) % 80] * s)); });
  return ring(moved, 0.4, 12, 1.2);
});

// ---- a brush ----
// All of one stroke's loudness is the game's: it knows how fast the brush goes. So this is one stroke that never ends.
make('sweep', -20, 0, () => {
  const brush = steady(low(high(pitched(source('481864', 1.5, 34), 0.9), 260), 6800), 0.035, 15);
  const cloth = steady(low(high(source('792565', 5, 14), 400), 3800), 0.05, 12);
  return ring(mix([level(brush, -20), 0], [level(cloth, -20), -9]), 0.5, 11, 0.6);
});

// ---- granite on granite ----
// The crack of it, and under that what a heavy hollow stone answers with. Then the hall.
const CRACK = '858891', BODY = '560966';
[
  [0.090, 0.60, 0.316, 0.86], [1.396, 0.57, 5.600, 0.80], [2.516, 0.62, 0.976, 0.84], [6.302, 0.64, 7.948, 0.88], [7.980, 0.55, 4.984, 0.82], [8.588, 0.61, 8.690, 0.78], [16.002, 0.66, 10.236, 0.90],
].forEach(([at, pitch, under, deep], i) => make(`clack-${i + 1}`, -11, 0.05, () => {
  const crack = bell(hit(CRACK, at, 0.20, { from: 140, to: 12000, pitch, fall: 0.12 }), 900, 0.9, 4);
  const body = hit(BODY, under, 0.28, { from: 55, to: 900, pitch: deep, fall: 0.18 });
  const dry = mix([level(crack, -12, 0.03), 0], [level(body, -12, 0.03), -1.5]);
  return fade(mix([dry, 0], [hall(dry, 0.85, 2600, 31 + i), -27]), 0, 0.25);
}));

// ---- a stone into the foam ----
[[4.552, 0.80, 7.048], [5.848, 0.74, 10.236], [0.666, 0.78, 7.948]].forEach(([at, pitch, under], i) => make(`bump-${i + 1}`, -15, 0.08, () => {
  const thud = hit('669719', at, 0.34, { from: 38, to: 520, pitch, fall: 0.2 }), knock = hit(BODY, under, 0.22, { from: 45, to: 300, pitch: 0.75, fall: 0.15 });
  const foam = fade(low(high(noise(90 + i, 0.24), 180), 900), 0.012, 0.2);
  const dry = mix([level(thud, -14, 0.05), 0], [level(knock, -14, 0.05), -4], [level(foam, -14, 0.05), -17, 0.004]);
  return fade(mix([dry, 0], [hall(dry, 0.7, 900, 61 + i), -30]), 0, 0.2);
}));

// ---- shoes on ice ----
// Rubber soles, and a little of the frost under them.
[[0], [1], [2], [3], [4], [5]].forEach(([i]) => make(`step-${i + 1}`, -25, 0.06, () => {
  const [id, at, pitch] = STEPS[i], step = hit(id, at, 0.26, { from: 70, to: 4200, pitch, fall: 0.16 });
  return shelfHigh(step, 2500, -4);
}));
const STEPS = JSON.parse(fs.existsSync(`${here}/steps.json`) ? fs.readFileSync(`${here}/steps.json`) : '[]');

// ---- out ----
fs.mkdirSync(`${here}/out`, { recursive: true });
for (const [name, { target, window, how }] of Object.entries(sounds)) {
  if (name.startsWith('step') && !STEPS.length) continue;
  let x = how(); x = round(level(x, target, window)); saveWav(`${here}/out/${name}.wav`, [x]);
  let top = 0; for (const v of x) top = Math.max(top, Math.abs(v)); const n = Math.min(x.length, 1 << 19);
  console.log(`${name.padEnd(9)} ${(x.length / RATE).toFixed(2).padStart(6)} s  peak ${db(top).toFixed(1).padStart(5)} dB  ${loudness([x], window).toFixed(1).padStart(6)} LUFS   31..16k: ${bands(spectrum(x, 0, n)).join(' ')}`);
}
