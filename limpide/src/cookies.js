// Refuse les cookies à ta place. N'accepte jamais : s'il n'y a pas de bouton pour refuser, la question reste affichée.
(() => {
  const sauf = __SAUF__, ou = location.ancestorOrigins, haut = ou && ou.length ? ou[ou.length - 1] : location.origin;
  let hote = ''; try { hote = new URL(haut).hostname } catch { }
  if (!/^https?:$/.test(location.protocol) || sauf.includes(hote)) return;
  // Le bouton « refuser » des bandeaux les plus répandus
  const connus = ['#onetrust-reject-all-handler', '#didomi-notice-disagree-button', '.didomi-continue-without-agreeing', '#axeptio_btn_dismiss', '#CybotCookiebotDialogBodyButtonDecline', '#CybotCookiebotDialogBodyLevelButtonLevelOptinDeclineAll', '#truste-consent-required', '#tarteaucitronAllDenied2', '#tarteaucitronAllDenied',
    '[data-testid="uc-deny-all-button"]', '.cmplz-deny', '.cky-btn-reject', '.osano-cm-denyAll', '.fc-cta-do-not-consent', '.iubenda-cs-reject-btn', '.cn-decline', '#cookiescript_reject', '.cc-deny', '#hs-eu-decline-button', '.termly-styles-decline', '#sp-cc-rejectall-link'];
  const surs = ['tout refuser', 'refuser tout', 'tout rejeter', 'rejeter tout', 'continuer sans accepter', 'refuser tous les cookies', 'refuser les cookies', 'refuser tout et fermer', 'refuser et fermer', 'reject all', 'refuse all', 'decline all', 'deny all', 'reject all cookies', 'reject cookies', 'decline cookies', 'continue without accepting', 'alle ablehnen', 'rechazar todo', 'rifiuta tutto', 'tout decliner'];
  const courts = ['refuser', 'je refuse', 'non merci', 'decliner', 'rejeter', 'reject', 'decline', 'refuse', 'deny', 'ablehnen', 'rechazar', 'rifiuta', 'necessaires uniquement', 'cookies necessaires uniquement', 'uniquement les cookies necessaires', 'only necessary', 'necessary only', 'necessary cookies only', 'essential only', 'essential cookies only', 'only essential cookies'];
  const sujet = /cookie|traceur|consentement|consent|vie privee|donnees personnelles|privacy/;
  const net = t => (t || '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, ' ').trim();
  const vu = e => { const r = e.getBoundingClientRect(); return r.width > 2 && r.height > 2 && getComputedStyle(e).visibility !== 'hidden' };
  const parle = e => { for (let p = e, i = 0; p && i < 9; p = p.parentElement || (p.getRootNode() && p.getRootNode().host), i++) { if (p === document.body || p === document.documentElement) return window !== top && sujet.test(net(p.innerText).slice(0, 4000)); if (/FORM|MAIN|ARTICLE/.test(p.tagName) && !sujet.test(net((p.id || '') + ' ' + p.className + ' ' + (p.action || '')))) return false; const t = net(p.innerText); if (t.length > 4000) return false; if (sujet.test(t)) return true } return false };
  // Lire le texte affiché (innerText) recalcule la mise en page : on ne le fait que s'il y a un doute, et jamais deux fois pour le même texte.
  const lus = new WeakMap(), bon = t => surs.includes(t) || courts.includes(t);
  const dit = e => { const b = e.value || e.textContent || e.getAttribute('aria-label') || ''; if (b.length > 300 || lus.get(e) === b) return false; if (bon(net(b)) || e.childElementCount && bon(net(e.innerText || e.getAttribute('aria-label')))) return true; lus.set(e, b); return false };
  const racines = () => { const l = [document]; for (const id of ['usercentrics-root', 'usercentrics-cmp-ui', 'axeptio_overlay', 'cmpwrapper', 'didomi-host']) { const e = document.getElementById(id); if (e && e.shadowRoot) l.push(e.shadowRoot) } return l };
  const chercher = () => {
    for (const r of racines()) {
      for (const s of connus) { const e = r.querySelector(s); if (e && vu(e)) return e }
      for (const e of r.querySelectorAll('button,a,[role=button],input[type=button],input[type=submit]')) {
        if (dit(e) && vu(e) && (/^consent\./.test(location.hostname) || parle(e))) return e;
      }
    }
  };
  // Quelques coups d'œil, puis plus rien : surveiller la page en permanence la ralentirait.
  let fois = 0; const essais = [300, 500, 700, 1000, 1500, 2000, 3000, 4000];
  const voir = () => { let e; try { e = document.body && chercher() } catch { } if (e && fois < 3) { fois++; e.click(); try { chrome.webview.postMessage('cookies') } catch { } setTimeout(voir, 1500); return } if (!fois && essais.length) setTimeout(voir, essais.shift()) };
  if (document.readyState === 'loading') addEventListener('DOMContentLoaded', voir, { once: true }); else voir();
})();
