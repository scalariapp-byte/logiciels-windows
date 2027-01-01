((hote, nom, mot) => {
  if (location.hostname.replace(/^www\./, '').toLowerCase() !== hote) return false; const vu = e => e.getClientRects().length > 0 && !e.disabled && !e.readOnly;
  const mettre = (e, v) => { Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(e, v); e.dispatchEvent(new Event('input', { bubbles: true })); e.dispatchEvent(new Event('change', { bubbles: true })) };
  const m = [...document.querySelectorAll('input[type=password]')].filter(vu)[0], l = [...document.querySelectorAll('input')].filter(e => vu(e) && /^(text|email|tel|)$/.test(e.getAttribute('type') || '')), a = m ? l.filter(e => e.compareDocumentPosition(m) & 4) : [];
  const n = l.find(e => /username|email/.test(e.autocomplete || '')) || (m ? a[a.length - 1] : l.find(e => e.type === 'email' || /user|login|mail|identifi/i.test(e.name + e.id)));
  if (n && nom) mettre(n, nom); if (m) { mettre(m, mot); m.focus() } else if (n) n.focus(); return !!(m || n);
})(__ARGS__)
