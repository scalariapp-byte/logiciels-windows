// Allège les pages des moteurs de recherche : la barre, les résultats, et les quelques onglets qui servent. Rien n'est retiré : tout est caché, et un bouton déplie les annonces.
(() => {
  const sauf = __SAUF__, h = location.hostname.replace(/^www\./, ''); if (window !== top || sauf.includes(location.hostname)) return;
  const qui = /^google\.[a-z.]+$/.test(h) ? 'google' : h === 'duckduckgo.com' ? 'duck' : h === 'bing.com' ? 'bing' : h === 'qwant.com' ? 'qwant' : null; if (!qui) return;
  if (qui === 'google' && !/^\/(search|webhp)?$/.test(location.pathname) || qui === 'bing' && !/^\/(search|images|videos|news)?/.test(location.pathname)) return;
  const css = {
    google: '#gbwa',
    bing: '#id_rh_w,#rh_rwm,#id_rh,#sb_tool_drawer,#b-scopeListItem-copilotsearch,#b-scopeListItem-conv,#b-scopeListItem-menu,#b_tween_searchResults,#b_pole .b_copilot,#b_opalpers,.b_rewards,#b_notificationContainer',
    duck: '[data-testid="feedback-prompt"],[data-testid="serp-atb-banner"]',
    qwant: '[data-testid="shoppingNavItem"]'
  }[qui];
  // Les annonces restent dans la page, à leur place : repliées tant qu'on ne demande pas à les voir.
  const pubs = {
    google: ['#tads', '#tadsb', '#bottomads', '.commercial-unit-desktop-top', '.commercial-unit-desktop-rhs'],
    bing: ['.b_ad'], duck: ['[data-layout="ad"]', '[data-layout="products"]', '[data-testid="ad"]'], qwant: ['[data-testid="adResult"]', '[data-testid="heroTiles"]']
  }[qui], racine = 'data-limpide-pubs'; let bouton;
  const annonces = () => {
    const l = pubs.join(','), n = [...document.querySelectorAll(l)].filter(e => e.childElementCount && !e.parentElement.closest(l)).length; if (!n || !document.body) { if (bouton) bouton.remove(); return }
    if (!bouton) { bouton = document.createElement('button'); bouton.id = 'limpide-pubs'; bouton.type = 'button'; bouton.style.cssText = 'all:initial;position:fixed;right:16px;bottom:16px;z-index:2147483000;padding:8px 13px;border-radius:9px;background:#1b1d21;color:#fff;font:13px "Segoe UI",sans-serif;cursor:pointer;box-shadow:0 2px 8px #0005'; bouton.onclick = () => { document.documentElement.toggleAttribute(racine); annonces() } }
    const vu = document.documentElement.hasAttribute(racine), t = (vu ? 'Replier les annonces' : 'Afficher les annonces') + ' (' + n + ')'; if (bouton.textContent !== t) bouton.textContent = t; if (!bouton.isConnected) document.body.appendChild(bouton);
  };
  const poser = () => { const s = document.createElement('style'); s.textContent = css + ',[data-limpide-cache],' + pubs.map(p => 'html:not([' + racine + ']) ' + p).join(',') + '{display:none!important}'; (document.head || document.documentElement).appendChild(s) };
  if (document.documentElement) poser(); else addEventListener('DOMContentLoaded', poser, { once: true });

  const net = t => (t || '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, ' ').trim();
  const onglets = new Set(['mode ia', 'ai mode', 'shopping', 'produits', 'products', 'livres', 'books', 'vols', 'flights', 'finance', 'voyages', 'travel', 'forums', 'videos courtes', 'short videos', 'ask duck ai', 'duck ai', 'demander a duck ai', 'search assist', 'assistant de recherche', 'copilot', 'jeux', 'games']);
  const promos = new Set(['download browser', 'add to edge', 'ajouter a edge', 'add to chrome', 'ajouter a chrome', 'se connecter avec microsoft', 'sign in with microsoft', 'telecharger le navigateur', 'share feedback', 'donner votre avis', 'partager vos commentaires', 'envoyer des commentaires', 'partager un commentaire']);
  const cacher = e => e.setAttribute('data-limpide-cache', '');
  const passer = () => {
    for (const e of document.querySelectorAll('a,button,[role=button],[role=tab],[role=link],[role=listitem],li')) {
      if (e.closest('[data-limpide-cache]')) continue; const brut = e.textContent; if (!brut || brut.length > 60) continue; const t = net(e.innerText || brut), y = e.getBoundingClientRect().top + scrollY;
      if (onglets.has(t) && y < 260) cacher(e.closest('li,[role=listitem]') || e);
      else if (promos.has(t)) { let p = e; for (let i = 0; p && p !== document.body && i < 10; i++, p = p.parentElement) { const s = getComputedStyle(p).position, r = p.getBoundingClientRect(); if ((s === 'fixed' || s === 'absolute' || s === 'sticky') && r.width < innerWidth * .6 && !p.querySelector('input[type=text],input[type=search],textarea')) { cacher(p); break } } }
    }
  };
  let n = 0; const quand = [0, 250, 700, 1500, 3000, 6000]; const tour = () => { try { passer(); annonces() } catch { } if (++n < quand.length) setTimeout(tour, quand[n]) };
  if (document.readyState === 'loading') addEventListener('DOMContentLoaded', tour, { once: true }); else tour();
})();
