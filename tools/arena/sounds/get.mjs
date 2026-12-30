// node get.mjs <freesound id>...   fetches recordings into sources, only CC0 ones, and notes who made them in sources/credits.json
import fs from 'fs';
const dir = new URL('./sources/', import.meta.url), notes = new URL('credits.json', dir), have = fs.existsSync(notes) ? JSON.parse(fs.readFileSync(notes)) : {};
const ids = process.argv.slice(2), ua = { headers: { 'User-Agent': 'Mozilla/5.0' } };
async function one(id) {
  const file = new URL(id + '.mp3', dir); if (fs.existsSync(file) && have[id]) return;
  const page = await (await fetch(`https://freesound.org/s/${id}/`, ua)).text();
  const cc0 = /creativecommons\.org\/publicdomain\/zero/.test(page), mp3 = (page.match(/https:\/\/cdn\.freesound\.org\/previews\/[^"]+?-[lh]q\.mp3/) || [])[0];
  const title = (page.match(/<title>\s*Freesound - ([\s\S]*?)<\/title>/) || page.match(/<title>([\s\S]*?)<\/title>/) || [])[1]?.trim();
  if (!cc0 || !mp3) { console.log(id, 'left out:', cc0 ? 'no preview' : 'not CC0', title); return; }
  const r = await fetch(mp3.replace('-lq', '-hq'), ua); if (!r.ok) { console.log(id, r.status); return; }
  fs.writeFileSync(file, Buffer.from(await r.arrayBuffer())); have[id] = title; console.log(id, title);
}
for (let i = 0; i < ids.length; i += 2) { await Promise.all(ids.slice(i, i + 2).map(id => one(id).catch(e => console.log(id, e.message)))); await new Promise(r => setTimeout(r, 700)); }
fs.writeFileSync(notes, JSON.stringify(have, null, 1));
