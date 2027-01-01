#!/usr/bin/env node
// Place 1 à 3 captures dans des cadres de téléphone (tel:) ou de fenêtre (pc:), sur un disque de couleur.
//   node visuel.js --couleurs "#ff4d6d,#a3123a" --sortie docs/readme/accueil.webp tel:a.png tel:b.png
// Fond transparent : l'image va sur GitHub clair et sombre.
const fs = require('fs'), path = require('path');
const fin = m => { console.error(m); process.exit(1); };
const args = process.argv.slice(2), o = { couleurs: '#8b8cf8,#5b4bd6', sortie: '' }, vues = [];
while (args.length) {
  const a = args.shift();
  if (a === '--couleurs' || a === '--sortie') o[a.slice(2)] = args.shift() || '';
  else {
    const m = a.match(/^(tel|pc):(.+)$/);
    if (!m) fin(`Argument non compris : ${a} (attendu tel:image ou pc:image)`);
    if (!fs.existsSync(m[2])) fin(`Image introuvable : ${m[2]}`);
    vues.push({ pc: m[1] === 'pc', f: m[2] });
  }
}
const [c1, c2 = c1] = o.couleurs.split(',').map(s => s.trim());
if (![c1, c2].every(c => /^#([\da-f]{3}|[\da-f]{6})$/i.test(c))) fin('Couleurs attendues : "#ff4d6d,#a3123a"');
if (!vues.length || vues.length > 3) fin('Il faut 1 à 3 images.');
if (!/\.(webp|png)$/i.test(o.sortie)) fin('--sortie doit finir par .webp ou .png');
let chromium;
try { ({ chromium } = require('playwright')); } catch { fin("Playwright n'est pas installé (npm i playwright). Sinon, utilise les captures telles quelles."); }

const n = vues.length, pcs = vues.filter(v => v.pc).length;
if (n === 3 && pcs) fin('Avec 3 images, utilise seulement des téléphones.');
const type = f => ({ '.webp': 'webp', '.jpg': 'jpeg', '.jpeg': 'jpeg' })[path.extname(f).toLowerCase()] || 'png';
const uri = f => `data:image/${type(f)};base64,${fs.readFileSync(f).toString('base64')}`;
let tels = 0;
function cadre(v, i) {
  let g, t, l, r, z = 1;
  if (v.pc) [g, t, l, r] = n === 1 ? [70, 55, 680, -7] : pcs === 2 ? [[30, 40, 520, 7], [300, 190, 490, -7]][i] : [40, 95, 600, 5];
  else if (n === 1) [g, t, l, r] = [299, 30, 222, -12];
  else if (pcs) { [g, t, l, r] = [590, 60, 190, -10]; z = 3; }
  else if (n === 2) [g, t, l, r] = [[164, 30, 204, 13], [452, 68, 204, -13]][tels++];
  else { [g, t, l, r] = [[86, 112, 176, 20], [305, 36, 210, 0], [558, 112, 176, -20]][tels]; z = tels++ === 1 ? 3 : 1; }
  return `<div class="d ${v.pc ? 'pc' : 'tel'}" style="left:${g}px;top:${t}px;width:${l}px;z-index:${z};transform:rotateY(${r}deg)">${v.pc ? '<div class=b><i></i><i></i><i></i></div>' : ''}<img src="${uri(v.f)}"></div>`;
}
const [x, y, d] = n === 3 ? [175, 14, 470] : n === 2 ? [210, 70, 400] : pcs ? [470, 8, 330] : [440, 120, 360];
const html = `<style>*{margin:0;box-sizing:border-box}body{background:transparent;width:820px;height:540px;overflow:hidden;perspective:1300px;position:relative}
.so{position:absolute;border-radius:50%}.sol{position:absolute;left:150px;right:150px;bottom:6px;height:44px;border-radius:50%;background:#000;opacity:.4;filter:blur(18px)}
.d{position:absolute;overflow:hidden;background:#0b0b0e;box-shadow:0 0 0 1.5px #8d8d96,0 0 0 6px #17171b,0 0 0 7.5px #55555e,0 18px 34px #0007}
.tel{border-radius:26px;max-height:466px}.pc{border-radius:14px;max-height:${n > 1 && pcs === 2 ? 320 : 440}px}.d img{display:block;width:100%}
.b{height:26px;background:#1b1b20;display:flex;gap:7px;align-items:center;padding-left:13px}.b i{width:9px;height:9px;border-radius:9px;background:#55555f}
.d:after{content:"";position:absolute;inset:0;background:linear-gradient(115deg,#ffffff1f,transparent 32%)}</style>
<div class=so style="left:${x}px;top:${y}px;width:${d}px;height:${d}px;background:linear-gradient(${c1},${c2})"></div><div class=sol></div>${vues.map(cadre).join('')}`;

(async () => {
  const b = await chromium.launch();
  try {
    const p = await b.newPage({ viewport: { width: 820, height: 540 }, deviceScaleFactor: 2 });
    await p.setContent(html);
    await p.evaluate(() => Promise.all([...document.images].map(i => i.decode())));
    let out = await p.screenshot({ omitBackground: true });
    if (/webp$/i.test(o.sortie)) out = Buffer.from((await p.evaluate(async s => {
      const i = new Image(); i.src = s; await i.decode();
      const c = document.createElement('canvas'); c.width = i.width; c.height = i.height;
      c.getContext('2d').drawImage(i, 0, 0); return c.toDataURL('image/webp', .86);
    }, 'data:image/png;base64,' + out.toString('base64'))).split(',')[1], 'base64');
    fs.mkdirSync(path.dirname(path.resolve(o.sortie)), { recursive: true });
    fs.writeFileSync(o.sortie, out);
    console.log(`${o.sortie} (${Math.round(out.length / 1024)} Ko)`);
  } finally { await b.close(); }
})().catch(e => fin(e.message));
