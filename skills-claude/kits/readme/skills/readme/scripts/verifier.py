#!/usr/bin/env python3
"""Contrôle un README : python3 verifier.py README.md  (code de sortie 1 s'il y a un problème)"""
import os, re, sys
from urllib.parse import unquote


def main():
    if len(sys.argv) != 2 or not os.path.isfile(sys.argv[1]):
        sys.exit("Usage : python3 verifier.py README.md")
    f = os.path.abspath(sys.argv[1])
    with open(f, encoding="utf-8") as h:
        brut = h.read()
    racine = d = os.path.dirname(f)
    while d != os.path.dirname(d):
        if os.path.exists(os.path.join(d, ".git")):
            racine = d
            break
        d = os.path.dirname(d)
    t = re.sub(r"(?ms)^(```|~~~).*?^\1", "", brut)
    t = re.sub(r"`[^`\n]*`", "", t)
    pb = []
    if re.search(r"<!--.*?(TODO|À COMPLÉTER).*?-->|lorem ipsum|\bTODO\b|votre[-_ ]nom|your[-_]username|example\.com", t, re.I):
        pb.append("Il reste du texte de modèle à remplacer.")
    liens = re.findall(r'(?:href|src|srcset)="([^"]+)"', t) + re.findall(r"\]\(\s*<?([^)\s>]+)", t)
    for l in dict.fromkeys(liens):
        if re.match(r"[a-z][a-z0-9+.-]*:|//", l, re.I) or l.startswith("#"):
            continue
        q = unquote(re.split(r"[#?]", l)[0])
        if not q:
            continue
        base = racine if q.startswith("/") else os.path.dirname(f)
        if not os.path.exists(os.path.join(base, q.lstrip("/"))):
            pb.append(f"Introuvable : {l}")
    for im in re.findall(r"<img\b[^>]*>", t, re.I):
        if not re.search(r"\balt\s*=", im):
            pb.append(f"Image sans texte alt : {im[:80]}")
    for src in re.findall(r"!\[\s*\]\(([^)]+)\)", t):
        pb.append(f"Image sans texte alt : {src}")
    for b in ("details", "div", "picture", "p"):
        o, c = len(re.findall(rf"<{b}[\s>]", t, re.I)), len(re.findall(rf"</{b}>", t, re.I))
        if o != c:
            pb.append(f"Balise <{b}> : {o} ouverte(s), {c} fermée(s).")
    for m in re.finditer(r"(?m)^\s*\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)+\|?\s*$", t):
        n = m.group().strip().strip("|").count("|") + 1
        if n >= 3:
            pb.append(f"Tableau de {n} colonnes : risque d'être coupé sur téléphone.")
    print("\n".join("- " + x for x in pb) if pb else "Tout est bon.")
    sys.exit(bool(pb))


if __name__ == "__main__":
    main()
