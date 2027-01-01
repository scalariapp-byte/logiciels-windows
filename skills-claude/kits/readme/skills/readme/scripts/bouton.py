#!/usr/bin/env python3
"""Dessine un gros bouton SVG pour un README. Python seul, aucune dépendance.

Le texte est converti en tracés : GitHub n'affiche pas les polices externes dans un SVG.
"""
import argparse, json, os, sys
from xml.sax.saxutils import escape, quoteattr

ICONES = {
    "telecharger": '<path d="M12 3v11m-4.5-4.5L12 14l4.5-4.5M4 16v2.5A2.5 2.5 0 0 0 6.5 21h11a2.5 2.5 0 0 0 2.5-2.5V16"/>',
    "site": '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3 3.8 6 3.8 9s-.8 6-3.8 9c-3-3-3.8-6-3.8-9S9 6 12 3z"/>',
    "lecture": '<path d="M7 4.5v15l12-7.5z" fill="currentColor"/>',
    "terminal": '<rect x="3" y="4" width="18" height="16" rx="3"/><path d="m7 9 3 3-3 3m5.5 0H17"/>',
    "code": '<path d="m8 7-5 5 5 5m8-10 5 5-5 5M13.5 5l-3 14"/>',
    "coeur": '<path d="M12 20s-8-4.8-8-10.5A4.3 4.3 0 0 1 12 7a4.3 4.3 0 0 1 8 2.5C20 15.2 12 20 12 20z"/>',
    "etoile": '<path d="m12 3 2.7 5.7 6.3.8-4.6 4.3 1.2 6.2L12 17l-5.6 3 1.2-6.2L3 9.5l6.3-.8z"/>',
    "livre": '<path d="M12 6c-2-1.5-5-2-9-2v14c4 0 7 .5 9 2 2-1.5 5-2 9-2V4c-4 0-7 .5-9 2zm0 0v14"/>',
    "discord": '<path stroke="none" fill="currentColor" d="M20.317 4.37a19.791 19.791 0 0 0-4.885-1.515.074.074 0 0 0-.079.037c-.21.375-.444.864-.608 1.25a18.27 18.27 0 0 0-5.487 0 12.64 12.64 0 0 0-.617-1.25.077.077 0 0 0-.079-.037A19.736 19.736 0 0 0 3.677 4.37a.07.07 0 0 0-.032.027C.533 9.046-.32 13.58.099 18.057a.082.082 0 0 0 .031.057 19.9 19.9 0 0 0 5.993 3.03.078.078 0 0 0 .084-.028c.462-.63.874-1.295 1.226-1.994a.076.076 0 0 0-.041-.106 13.107 13.107 0 0 1-1.872-.892.077.077 0 0 1-.008-.128 10.2 10.2 0 0 0 .372-.292.074.074 0 0 1 .077-.01c3.928 1.793 8.18 1.793 12.062 0a.074.074 0 0 1 .078.01c.12.098.246.198.373.292a.077.077 0 0 1-.006.127 12.299 12.299 0 0 1-1.873.892.077.077 0 0 0-.041.107c.36.698.772 1.362 1.225 1.993a.076.076 0 0 0 .084.028 19.839 19.839 0 0 0 6.002-3.03.077.077 0 0 0 .032-.054c.5-5.177-.838-9.674-3.549-13.66a.061.061 0 0 0-.031-.03zM8.02 15.33c-1.183 0-2.157-1.085-2.157-2.419 0-1.333.956-2.419 2.157-2.419 1.21 0 2.176 1.096 2.157 2.42 0 1.333-.956 2.418-2.157 2.418zm7.975 0c-1.183 0-2.157-1.085-2.157-2.419 0-1.333.955-2.419 2.157-2.419 1.21 0 2.176 1.096 2.157 2.42 0 1.333-.946 2.418-2.157 2.418z"/>',
    "aucune": "",
}


def rgb(c):
    c = c.strip().lstrip("#")
    if len(c) == 3:
        c = "".join(x * 2 for x in c)
    try:
        if len(c) != 6:
            raise ValueError
        return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))
    except ValueError:
        sys.exit(f"Couleur invalide : {c} (exemple : #ff4d6d)")


def hexa(t):
    return "#%02x%02x%02x" % tuple(max(0, min(255, round(x))) for x in t)


def melange(c, vers, part):
    return tuple(a + (b - a) * part for a, b in zip(c, vers))


def lumiere(c):
    l = [v / 255 / 12.92 if v / 255 <= .04045 else ((v / 255 + .055) / 1.055) ** 2.4 for v in c]
    return .2126 * l[0] + .7152 * l[1] + .0722 * l[2]


def contraste(a, b):
    x, y = sorted((lumiere(a), lumiere(b)), reverse=True)
    return (x + .05) / (y + .05)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--texte", required=True)
    p.add_argument("--sortie", required=True)
    p.add_argument("--icone", choices=ICONES, default="telecharger")
    p.add_argument("--fond", default="#ffffff", help="couleur du bouton")
    p.add_argument("--fond2", help="couleur du bas, pour un dégradé")
    p.add_argument("--encre", help="couleur du texte (choisie toute seule sinon)")
    p.add_argument("--rayon", type=float, default=24, help="0 = carré, 30 = pilule")
    a = p.parse_args()

    here = os.path.dirname(os.path.abspath(__file__))
    with open(os.path.join(here, "..", "assets", "lettres.json"), encoding="utf-8") as f:
        police = json.load(f)["lettres"]
    manque = sorted({c for c in a.texte if c not in police})
    if manque:
        sys.exit("Lettres non prises en charge : " + " ".join(manque))

    fond = rgb(a.fond)
    fond2 = rgb(a.fond2) if a.fond2 else melange(fond, (0, 0, 0), .08)
    pire = lambda e: min(contraste(e, fond), contraste(e, fond2))
    encre = rgb(a.encre) if a.encre else max(((17, 17, 17), (255, 255, 255)), key=pire)
    if pire(encre) < 4.5:
        print(f"Attention : texte peu lisible (contraste {pire(encre):.1f}, 4,5 conseillé).", file=sys.stderr)
    bord = melange(fond, (0, 0, 0) if lumiere(fond) > .5 else (255, 255, 255), .22)

    taille, place = 21.0, 39 if ICONES[a.icone] else 0
    largeur = lambda t: sum(police[c][0] for c in a.texte) * t
    while place + largeur(taille) > 400 and taille > 14:
        taille -= .5
    total = place + largeur(taille)
    if total > 400:
        sys.exit("Texte trop long pour un bouton : raccourcis-le.")
    x0 = (440 - total) / 2
    x, lettres = x0 + place, ""
    for c in a.texte:
        avance, trace = police[c]
        if trace:
            lettres += f'<path transform="translate({x:.1f} {31.5 + taille * .364:.1f}) scale({taille / 1000:.4f})" d="{trace}"/>'
        x += avance * taille
    e, r = hexa(encre), max(0, min(30, a.rayon))
    icone = (f'<g color="{e}" fill="none" stroke="{e}" stroke-width="2.3" stroke-linecap="round" stroke-linejoin="round" '
             f'transform="translate({x0:.1f} 18.5) scale(1.08)">{ICONES[a.icone]}</g>') if ICONES[a.icone] else ""
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 440 66" width="440" height="66" role="img" aria-label={quoteattr(a.texte)}>'
           f'<title>{escape(a.texte)}</title><defs><linearGradient id="g" x2="0" y2="1"><stop stop-color="{hexa(fond)}"/>'
           f'<stop offset="1" stop-color="{hexa(fond2)}"/></linearGradient></defs>'
           f'<rect x="2" y="4" width="436" height="60" rx="{r:g}" opacity=".18"/>'
           f'<rect x="1.5" y="1.5" width="437" height="60" rx="{r:g}" fill="url(#g)" stroke="{hexa(bord)}"/>'
           f'{icone}<g fill="{e}">{lettres}</g></svg>\n')
    os.makedirs(os.path.dirname(os.path.abspath(a.sortie)), exist_ok=True)
    with open(a.sortie, "w", encoding="utf-8") as f:
        f.write(svg)
    print(a.sortie)


if __name__ == "__main__":
    main()
