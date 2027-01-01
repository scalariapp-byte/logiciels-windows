#!/usr/bin/env node
// Photographie un README à la largeur d'un téléphone : node apercu.js README.md apercu.png [clair]
// Rendu proche de GitHub, pas identique. Utilise Playwright et « marked » (téléchargé par npx).
const fs = require('fs'), path = require('path'), { execSync } = require('child_process');
const fin = m => { console.error(m); process.exit(1); };
const [md, sortie = 'apercu.png', theme] = process.argv.slice(2);
if (!md || !fs.existsSync(md)) fin('Usage : node apercu.js README.md apercu.png [clair]');
let chromium;
try { ({ chromium } = require('playwright')); } catch { fin("Playwright n'est pas installé (npm i playwright)."); }
let corps;
try { corps = execSync('npx --yes marked@15 --gfm', { input: fs.readFileSync(md), encoding: 'utf8', stdio: ['pipe', 'pipe', 'inherit'] }); }
catch { fin('Impossible de lancer « marked » (réseau fermé ?).'); }
corps = corps.replace(/<script[\s\S]*?<\/script>/gi, '');
const clair = theme === 'clair', dossier = path.dirname(path.resolve(md));
const page = `<!doctype html><meta charset=utf-8><style>body{background:${clair ? '#fff' : '#0d1117'};color:${clair ? '#1f2328' : '#f0f6fc'};font:16px/1.5 -apple-system,"Segoe UI",Inter,Helvetica,Arial,sans-serif;margin:16px;overflow-wrap:break-word}img{max-width:100%}a{color:${clair ? '#0969da' : '#4493f8'};text-decoration:none}h1,h2{border-bottom:1px solid #8885;padding-bottom:.3em}pre{background:#8882;padding:16px;overflow:auto;border-radius:6px}table{display:block;overflow:auto;border-collapse:collapse}td,th{border:1px solid #8885;padding:6px 13px}hr{border:0;height:4px;background:#8885}</style>${corps}`;
const tmp = path.join(dossier, `.apercu-${process.pid}.html`);
(async () => {
  let b;
  try {
    fs.writeFileSync(tmp, page);
    b = await chromium.launch();
    const p = await b.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, colorScheme: clair ? 'light' : 'dark', javaScriptEnabled: true });
    await p.goto(require('url').pathToFileURL(tmp).href, { waitUntil: 'load', timeout: 20000 }).catch(() => {});
    const r = await p.evaluate(() => ({ l: document.documentElement.scrollWidth, img: [...document.images].filter(i => !i.naturalWidth).map(i => i.getAttribute('src')), t: [...document.querySelectorAll('table')].filter(t => t.scrollWidth > t.clientWidth).length }));
    await p.screenshot({ path: sortie, fullPage: true });
    if (r.l > 390) console.log(`La page déborde : ${r.l} px au lieu de 390.`);
    if (r.t) console.log(`${r.t} tableau(x) coupé(s) sur téléphone.`);
    if (r.img.length) console.log('Images non affichées : ' + r.img.join(', '));
    console.log(sortie);
  } finally { if (b) await b.close(); fs.rmSync(tmp, { force: true }); }
})().catch(e => fin(e.message));
