// Fonts from Google's collection, all under the Open Font License, each with its licence: node getfonts.mjs
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
const to = path.join(path.dirname(fileURLToPath(import.meta.url)), 'fonts'); fs.mkdirSync(to, { recursive: true });
const want = { anton: ['Anton-Regular'], racingsansone: ['RacingSansOne-Regular'], sairacondensed: ['SairaCondensed-Bold', 'SairaCondensed-Medium'], alfaslabone: ['AlfaSlabOne-Regular'], kaushanscript: ['KaushanScript-Regular'],
  righteous: ['Righteous-Regular'], lobster: ['Lobster-Regular'], graduate: ['Graduate-Regular'] };
await Promise.all(Object.entries(want).map(async ([dir, files]) => {
  for (const [name, as] of [...files.map(f => [f + '.ttf', f.replace('-Regular', '') + '.ttf']), ['OFL.txt', 'OFL-' + files[0].split('-')[0] + '.txt']]) {
    if (fs.existsSync(path.join(to, as))) continue;
    const r = await fetch(`https://raw.githubusercontent.com/google/fonts/main/ofl/${dir}/${name}`, { signal: AbortSignal.timeout(40000) }).catch(e => ({ ok: false, status: e.message }));
    if (!r.ok) { console.log(dir, name, r.status); continue; }
    fs.writeFileSync(path.join(to, as), Buffer.from(await r.arrayBuffer()));
  }
}));
console.log(fs.readdirSync(to).join(' '));
