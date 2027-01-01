// Remplace le texte d'une page par sa traduction. Seul le texte change : ni les liens, ni les boutons, ni la mise en page.
(() => {
  if (window.__limpideTraduit) return; const dire = chrome.webview.postMessage.bind(chrome.webview), avant = new Map(), fait = new WeakSet(), file = [], enRoute = new Map(); let n = 0, actif = true, compte = 0;
  const hors = 'script,style,noscript,textarea,input,select,code,pre,kbd,samp,svg,math,canvas,[contenteditable=""],[contenteditable=true],[translate=no],.notranslate', enLigne = new Set(['A', 'ABBR', 'B', 'BDI', 'CITE', 'EM', 'FONT', 'I', 'INS', 'DEL', 'MARK', 'Q', 'S', 'SMALL', 'SPAN', 'STRONG', 'SUB', 'SUP', 'TIME', 'U', 'WBR', 'YT-FORMATTED-STRING']);
  const bloc = t => { let e = t.parentElement; while (e && enLigne.has(e.tagName) && e.parentElement && getComputedStyle(e).display.startsWith('inline')) e = e.parentElement; return e };
  const echapper = t => t.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  const ramasser = racine => {
    if (!racine.isConnected) return; const g = new Map(), w = document.createTreeWalker(racine, NodeFilter.SHOW_TEXT);
    for (let t; t = w.nextNode();) { if (fait.has(t) || !/\p{L}{2}/u.test(t.data) || !t.parentElement || t.parentElement.closest(hors)) continue; const b = bloc(t); if (!b) continue; if (!g.has(b)) g.set(b, []); g.get(b).push(t) }
    for (const [b, l] of g) { l.forEach(t => fait.add(t)); for (let i = 0; i < l.length; i += 40) file.push({ b, l: l.slice(i, i + 40) }) }
  };
  const loin = x => { const r = x.b.getBoundingClientRect(); return r.bottom < 0 ? 1e6 - r.bottom : r.top };
  const envoyer = () => {
    if (!actif || enRoute.size >= 2 || !file.length) return; file.sort((a, b) => loin(a) - loin(b)); const lot = []; let t = 0; while (file.length && lot.length < 24 && t < 4000) { const x = file.shift(); x.l = x.l.filter(e => e.isConnected); if (!x.l.length) continue; lot.push(x); t += x.l.reduce((a, e) => a + e.data.length, 0) } if (!lot.length) return;
    const id = ++n; enRoute.set(id, lot); dire(JSON.stringify({ quoi: 'traduire', id, textes: lot.map(x => x.l.length === 1 ? echapper(x.l[0].data.trim()) : x.l.map((e, i) => '<b i="' + i + '">' + echapper(e.data.replace(/\s+/g, ' ')) + '</b>').join('')) })); envoyer();
  };
  const poser = (e, t) => { if (!avant.has(e)) avant.set(e, e.data); const a = avant.get(e); e.data = (/^\s/.test(a) ? ' ' : '') + t.trim() + (/\s$/.test(a) ? ' ' : '') };
  const recevoir = (id, textes) => {
    const lot = enRoute.get(id); enRoute.delete(id); if (!lot || !actif) return; if (textes) lot.forEach((x, k) => { const d = new DOMParser().parseFromString(textes[k] || '', 'text/html'); if (x.l.length === 1) { if (d.body.textContent.trim()) poser(x.l[0], d.body.textContent); return }
      const r = x.l.map(() => ''), ordre = []; for (const b of d.querySelectorAll('b[i]')) { const i = +b.getAttribute('i'); if (!(i in r)) continue; if (!r[i]) ordre.push(i); r[i] += (r[i] ? ' ' : '') + b.textContent } if (!r.join('').trim()) return;
      // L'ordre des mots change d'une langue à l'autre : on suit, quand tous les morceaux sont côte à côte.
      const h = x.l.map(e => { let c = e; while (c.parentElement && c.parentElement !== x.b) c = c.parentElement; return c }); if (new Set(h).size === h.length && ordre.length === h.length && h.every(c => c.parentNode === x.b) && ordre.some((v, i) => v !== i)) { const marques = h.map(c => { const m = document.createComment(''); c.before(m); return m }); deplaces.push([h, x.b]); ordre.forEach((v, i) => marques[i].after(h[v])); marques.forEach(m => m.remove()) }
      x.l.forEach((e, i) => { avant.has(e) || avant.set(e, e.data); e.data = r[i] ? (/^\s/.test(avant.get(e)) || ordre[0] !== i ? ' ' : '') + r[i].trim() + (/\s$/.test(avant.get(e)) ? ' ' : '') : '' });
    }); compte += lot.length; envoyer();
  };
  const deplaces = []; let attend = 0; const neuf = new Set(), oeil = new MutationObserver(l => { for (const m of l) for (const e of m.addedNodes) { const x = e.nodeType === 1 ? e : e.parentElement; if (x) neuf.add(x) } if (neuf.size && !attend) attend = setTimeout(() => { attend = 0; const l = [...neuf]; neuf.clear(); l.forEach(ramasser); envoyer() }, 400) });
  window.__limpideTraduit = { recevoir, rendre() { actif = false; oeil.disconnect(); clearTimeout(attend); for (const [h, b] of deplaces) { const m = h.filter(c => c.parentNode === b); if (m.length !== h.length) continue; const places = [...b.childNodes].filter(c => h.includes(c)).map(c => { const k = document.createComment(''); c.before(k); return k }); h.forEach((c, i) => places[i].after(c)); places.forEach(k => k.remove()) } for (const [e, t] of avant) e.data = t; delete window.__limpideTraduit } };
  ramasser(document.body); envoyer(); oeil.observe(document.body, { childList: true, subtree: true });
})();
