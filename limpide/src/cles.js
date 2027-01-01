// Connexions : prévient Limpide qu'un champ de mot de passe est là, et propose de garder ce qui vient d'être envoyé. Ne remplit jamais rien tout seul.
(() => {
  if (window !== top || !window.chrome || !chrome.webview) return; const dire = chrome.webview.postMessage.bind(chrome.webview), vu = e => e.getClientRects().length > 0;
  const mots = () => [...document.querySelectorAll('input[type=password]')].filter(vu);
  const noms = () => [...document.querySelectorAll('input')].filter(e => vu(e) && /^(text|email|tel|)$/.test(e.getAttribute('type') || ''));
  // L'identifiant : un champ marqué comme tel, sinon le dernier champ de texte avant le mot de passe.
  const nom = m => { const l = noms(), a = l.filter(e => !m || e.compareDocumentPosition(m) & 4); return l.find(e => /username|email/.test(e.autocomplete || '')) || (m ? a[a.length - 1] : l.find(e => e.type === 'email' || /user|login|mail|identifi/i.test(e.name + e.id))) };
  let garde = '', dit = '', dernier = '';
  const noter = () => { const m = mots().filter(e => e.value); const n = nom(m[0]); if (n && n.value) garde = n.value; if (!m.length) return; const mot = m[m.length - 1].value, k = garde + '\n' + mot; if (k === dernier) return; dernier = k; dire(JSON.stringify({ quoi: 'mot', nom: garde, mot })) };
  addEventListener('submit', noter, true);
  addEventListener('keydown', e => { if (e.key === 'Enter' && e.target && e.target.tagName === 'INPUT') noter() }, true);
  addEventListener('click', e => { const b = e.target && e.target.closest && e.target.closest('button,input[type=submit],[role=button]'); if (b) noter() }, true);
  const regarder = () => { const k = mots().length ? 'mot' : nom(null) ? 'nom' : ''; if (k && k !== dit) { dit = k; dire(JSON.stringify({ quoi: 'champ' })) } };
  let n = 0; const tour = () => { regarder(); if (++n < 20) setTimeout(tour, n < 8 ? 500 : 2000) }; if (document.readyState === 'loading') addEventListener('DOMContentLoaded', tour, { once: true }); else tour(); addEventListener('focusin', regarder, true);
})();
