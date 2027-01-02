"""Dessine les thèmes peints de Limpide : <nom>-touches, <nom>-fond, et le fond d'écran fonds/<nom>.jpg (2560x1440).
Usage : python3 paysages.py [noms]   (numpy, scipy, pillow). Tout est calculé ici, aucune image ne vient d'ailleurs."""
import sys, math, os
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter as flou, zoom, map_coordinates
ICI = os.path.dirname(os.path.abspath(__file__)); T = (2100, 600); F = (1600, 1000); W = (2560, 1440)
def C(s): return np.array([int(s[i:i+2], 16) for i in (1, 3, 5)], 'f4')
def degre(t, pts): return np.stack([np.interp(t, [p[0] for p in pts], [C(p[1])[i] for p in pts]) for i in range(3)], -1).astype('f4')
def grille(l, h): return np.meshgrid(np.arange(l, dtype='f4'), np.arange(h, dtype='f4'))
def doux(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def ecran(a, b): return 255 - (255 - a) * (255 - np.clip(b, 0, 255)) / 255      # ajoute de la lumière sans brûler
def grain(r, a, f=1.1): return a + r.standard_normal(a.shape[:2])[..., None].astype('f4') * f      # évite les bandes dans les dégradés
def nuage(r, l, h, ex, ey=None, n=6, p=.5):
    """Bruit fractal entre 0 et 1, taille des formes en pixels."""
    ey = ey or ex; o = np.zeros((h, l), 'f4'); k = 1.; s = 0
    for _ in range(n):
        if min(ex, ey) < 1.5: break
        a = r.random((int(h / ey) + 5, int(l / ex) + 5)).astype('f4'); x, y = np.arange(l) / ex + 1.5, np.arange(h) / ey + 1.5; Y = map_coordinates(a, np.stack(np.meshgrid(y, np.arange(a.shape[1]), indexing='ij')), order=3, mode='nearest'); o += k * map_coordinates(Y, np.stack(np.meshgrid(np.arange(h), x, indexing='ij')), order=3, mode='nearest').astype('f4')
        s += k; k *= p; ex /= 2; ey /= 2
    return o / s
def ligne(r, l, e, n=6, p=.5): return nuage(r, l, 1, e, 1e6, n, p)[0] if False else sum(k * np.interp(np.arange(l) / (e / 2 ** i), np.arange(int(l / (e / 2 ** i)) + 3), r.random(int(l / (e / 2 ** i)) + 3)) for i, k in ((i, p ** i) for i in range(n))).astype('f4') / sum(p ** i for i in range(n))
def tordre(a, dx, dy): x, y = grille(a.shape[1], a.shape[0]); return map_coordinates(a, [y + dy, x + dx], order=1, mode='reflect')
def etoiles(r, l, h, u, dens, haut=1., croix=0):
    a = np.zeros((h, l, 3), 'f4'); n = int(l * h * dens / u / u); x = r.integers(0, l, n); y = r.integers(0, max(1, int(h * haut)), n); f = (r.pareto(2.1, n) * 38 + 24).clip(0, 400); t = degre(r.random(n), [(0, '#a9c4ff'), (.5, '#ffffff'), (1, '#ffe2bd')]) / 255; np.add.at(a, (y, x), t * f[:, None])
    s = max(.45, .62 * u); b = np.stack([flou(a[..., i], s) for i in range(3)], -1) * (s * s * 7.5); g = np.stack([flou(a[..., i] * (f.mean() > 0), 3.5 * u) for i in range(3)], -1) * 10
    for i in np.argsort(-f)[:croix]:
        c = t[i]; L = int(r.uniform(18, 46) * u)
        for dx, dy in ((1, 0), (0, 1)):
            for k in range(-L, L + 1):
                X, Y = x[i] + dx * k, y[i] + dy * k
                if 0 <= X < l and 0 <= Y < h: b[Y, X] += c * 230 * (1 - abs(k) / L) ** 3
    return b + g
def poser(img, masque, couleur): m = masque[..., None]; return img * (1 - m) + couleur * m

# ---- Aurore : rideaux de lumière, montagnes et lac ----
def aurore_(l, h, u, g, sol=.66, lac=True, force=1.):
    r = np.random.default_rng(g); x, y = grille(l, h); v = y / h; a = degre(v / sol, [(0, '#030714'), (.45, '#08152c'), (.85, '#123248'), (1, '#1d4a58')]); a = ecran(a, etoiles(r, l, h, u, .0011, sol, 14))
    for i, (base, am, c1, c2, c3, f) in enumerate([(.50, .17, '#5cffb0', '#22c7a6', '#7a4dff', 1.), (.40, .20, '#3dffc0', '#2a9dff', '#c04dff', .75), (.30, .16, '#8dffb8', '#23b6c9', '#ff5fb8', .5)]):
        c = (base + am * (ligne(r, l, 900 * u, 4, .45) - .5) * 2) * h * sol / .66; pli = ligne(r, l, 70 * u, 4, .6); haut = (.25 + .30 * ligne(r, l, 420 * u, 3)) * h; d = (c[None] - y) / haut[None]       # 0 au pied du rideau, 1 en haut
        lum = doux(d, -.035, .03) * np.exp(-np.clip(d, 0, None) * 2.6); rais = .35 + 1.15 * flou(pli, 1.2 * u) ** 1.7 * 1.6; lum = lum * rais[None] * (.35 + .9 * ligne(r, l, 700 * u, 2)[None]); lum = flou(lum, (3 * u, 1.3 * u)); a = ecran(a, degre(np.clip(d, 0, 1), [(0, c1), (.3, c2), (.75, c3), (1, c3)]) * (lum * f * force * 1.15)[..., None]); a = ecran(a, C(c2) * (flou(lum, 60 * u) * .35 * f * force)[..., None])
    H = int(h * sol)
    for i, (b, am, e, c, n) in enumerate([(.80, .30, 620, '#16324a', '#4d8ea0'), (.90, .24, 430, '#0c2033', '#2f6678'), (.985, .17, 300, '#050f1a', '#123040')]):
        cr = ligne(r, l, e * u, 8, .52); cr = H * b - (cr - .42) * am * h * 1.5; cr = np.minimum(cr, H); m = np.clip(y - cr[None] + .5, 0, 1); pente = np.gradient(flou(cr, 2 * u))[None]; rel = nuage(r, l, h, 60 * u, 90 * u, 5, .6); neige = doux(1 - (y - cr[None]) / (h * .09) - rel * .9 + pente * .35, .0, .5) * (.95 - .28 * i); a = poser(a, m, poser(np.broadcast_to(C(c), a.shape) * (.75 + .5 * rel[..., None]), np.clip(neige, 0, 1), C(n)))
    if lac:
        bas = h - H; yy = np.arange(bas); src = np.clip(H - 1 - (yy * 1.25).astype(int), 0, H - 1); ref = a[src]; rid = (nuage(r, l, bas, 120 * u, 7 * u, 4, .6) - .5) * (4 + yy[:, None] / bas * 46) * u; ref = np.stack([map_coordinates(ref[..., i], [np.broadcast_to(yy[:, None], (bas, l)) + rid * .5, np.broadcast_to(np.arange(l)[None], (bas, l)) + rid], order=1, mode='nearest') for i in range(3)], -1); k = np.linspace(.82, .38, bas)[:, None, None]; a[H:] = ref * k + C('#04121c') * (1 - k)
    return grain(r, a)

# ---- Abysses : lumière d'en haut et méduses ----
def meduse(a, r, cx, cy, t, c1, c2, pen):
    l, h = a.shape[1], a.shape[0]; R = int(t * 5); x0, y0 = int(cx - R), int(cy - R); K = 2; im = Image.new('L', (2 * R * K, 2 * R * K)); d = ImageDraw.Draw(im); fin = Image.new('L', im.size); q = ImageDraw.Draw(fin); S = K * 1.; o = R * K
    def P(X, Y): ca, sa = math.cos(pen), math.sin(pen); return (o + (X * ca - Y * sa) * t * K, o + (X * sa + Y * ca) * t * K)
    bord = [(math.cos(w) * 1., -math.sin(w) * .95) for w in np.linspace(math.pi, 0, 60)] + [(1 - 2 * i / 48., .10 + .07 * abs(math.sin(i / 48. * math.pi * 6))) for i in range(49)]; d.polygon([P(*p) for p in bord], 255)
    for i in range(11):
        X = -.85 + 1.7 * i / 10; q.line([P(X * math.sin(w) * 1.0, -math.cos(w) * .9 + .05) for w in np.linspace(.15, 1.6, 24)], 120, max(1, int(t * .018 * K)))
    for i in range(16):
        X = -.82 + 1.64 * i / 15; ph, am, L = r.uniform(0, 6), r.uniform(.05, .16), r.uniform(1.8, 3.9); pts = [P(X * (1 - .3 * s) + am * s * math.sin(ph + s * 5), .1 + s * L) for s in np.linspace(0, 1, 60)]
        for j in range(59): q.line([pts[j], pts[j + 1]], int(210 * (1 - j / 59) ** 1.2), max(1, int(t * (.030 if i % 3 else .05) * K * (1 - j / 75))))
    for i in range(5):
        X = -.3 + .15 * i; ph = r.uniform(0, 6)
        for j in range(70): s = j / 69; w = .11 * (1 - s) * (1 + .5 * math.sin(s * 34 + ph)); p, p2 = P(X + .12 * math.sin(ph + s * 6) * s - w, .05 + s * 2.1), P(X + .12 * math.sin(ph + s * 6) * s + w, .05 + s * 2.1); q.line([p, p2], int(150 * (1 - s)), max(1, int(t * .035 * K)))
    c = np.asarray(im.resize((2 * R, 2 * R), 1), 'f4') / 255; f = np.asarray(fin.resize((2 * R, 2 * R), 1), 'f4') / 255; X, Y = grille(2 * R, 2 * R); bordure = np.clip(c - flou(c, t * .16), 0, 1) * 2.1; lum = c * .20 + bordure * .95 * c + f * .75; aura = flou(c + f * .5, t * .7); mix = np.clip((Y - R) / (t * 2.2) + .45, 0, 1); col = C(c1) * (1 - mix[..., None]) + C(c2) * mix[..., None]; L = col * (lum + aura * .42)[..., None]; L = L + 255 * (np.clip(bordure, 0, 1) ** 2 * c * .35)[..., None]
    X0, Y0, X1, Y1 = max(0, x0), max(0, y0), min(l, x0 + 2 * R), min(h, y0 + 2 * R)
    if X1 > X0 and Y1 > Y0: a[Y0:Y1, X0:X1] = ecran(a[Y0:Y1, X0:X1], L[Y0 - y0:Y1 - y0, X0 - x0:X1 - x0])
def abysses_(l, h, u, g, med, clair=1.):
    r = np.random.default_rng(g); x, y = grille(l, h); v = y / h; a = degre(v, [(0, '#0d6b86'), (.25, '#07425f'), (.6, '#04203a'), (1, '#020a18')]) * (.55 + .45 * clair); sx, sy = l * .62, -h * .55; an = np.arctan2(x - sx, y - sy); N = 2400; f = flou(r.standard_normal(N), 9); f = f / f.std(); f2 = flou(r.standard_normal(N), 30); f2 = f2 / f2.std(); t = (an / math.pi + .5) * (N - 1); ray = np.clip(np.interp(t, np.arange(N), f) * .5 + np.interp(t, np.arange(N), f2) * .6, 0, 3); a = ecran(a, C('#5fe0e8') * (ray * np.exp(-v * 2.9) * .36 * clair)[..., None])
    n = nuage(r, l, h, 150 * u, 60 * u, 5); n2 = nuage(r, l, h, 120 * u, 52 * u, 5); ca = (1 - np.abs(n - n2) * 9).clip(0, 1) ** 3; a = ecran(a, C('#b8fff4') * (ca * np.exp(-v * 8) * .75 * clair)[..., None])
    for m in med: meduse(a, r, *m)
    p = np.zeros((h, l), 'f4'); k = int(l * h * .00022 / u / u); p[r.integers(0, h, k), r.integers(0, l, k)] = r.pareto(2., k).clip(0, 9) + .8; a = ecran(a, C('#9ff6ff') * (flou(p, 1.1 * u) * 5.5 * u * u + flou(p, 5 * u) * 26 * u * u)[..., None]); return grain(r, a)

# ---- Sakura : branche en fleurs, lumière du soir ----
def fleur(r, t, ouverte=1.):
    K = 3; n = int(t * 2.5); im = Image.new('RGBA', (n * K, n * K)); o = n * K / 2; a0 = r.uniform(0, 6.3); ton = r.uniform(0, 1); ec = r.uniform(.72, 1.); pen = r.uniform(0, 3.1); X, Y = grille(n * K, n * K); X = (X - o) / (t * K); Y = (Y - o) / (t * K); X, Y = X * math.cos(pen) + Y * math.sin(pen), (-X * math.sin(pen) + Y * math.cos(pen)) / ec; R = np.hypot(X, Y); out = np.zeros((n * K, n * K, 4), 'f4')
    for i in range(5):
        w = a0 + i * 2 * math.pi / 5; c, s = math.cos(w), math.sin(w); p = X * c + Y * s; q = -X * s + Y * c; larg = .40 * np.sin(np.clip(p, 0, 1) ** .75 * math.pi) ** .62 * (1 + .1 * math.sin(i * 3)); enc = 1 - .17 * np.exp(-(q / .09) ** 2); m = doux(larg - np.abs(q), 0, .03) * doux(enc - p, 0, .03) * (p > 0); ner = np.exp(-(np.abs(q) * 16 % 1 - .5) ** 2 * 40) * .10; col = degre(np.clip(p, 0, 1), [(0, '#d2487f'), (.22, '#f290b4'), (.62, '#ffd3e0'), (1, '#fff3f6')]) * (1 - .05 * ton) * (1 - ner[..., None]) * (1 - .22 * doux(np.abs(q) / np.maximum(larg, .02), .55, 1.)[..., None] * (q < 0)[..., None]); om = doux(.07 - np.abs(np.abs(q) - larg), 0, .07) * m * .0
        out[..., :3] = out[..., :3] * (1 - m[..., None] * .96) + col * m[..., None] * .96; out[..., 3] = np.maximum(out[..., 3], m * 250)
    im = Image.fromarray(out.clip(0, 255).astype('uint8'), 'RGBA'); d = ImageDraw.Draw(im)
    for i in range(14):
        w = r.uniform(0, 6.3); L = r.uniform(.22, .42) * t * K; e = (o + math.cos(w) * L, o + math.sin(w) * L); d.line([(o, o), e], (214, 84, 128, 220), max(1, int(t * .022 * K))); z = t * .038 * K; d.ellipse([e[0] - z, e[1] - z, e[0] + z, e[1] + z], (255, 214, 120, 255))
    return im.resize((n, n), 1)
def sakura_(l, h, u, g, branches, nf, tf):
    r = np.random.default_rng(g); x, y = grille(l, h); a = degre(y / h * .8 + x / l * .2, [(0, '#f7c9d6'), (.4, '#fbdfe0'), (.72, '#ffe9d9'), (1, '#f6d2d6')]); so = np.exp(-(((x - l * .2) / (420 * u)) ** 2 + ((y - h * .3) / (420 * u)) ** 2)); a = ecran(a, C('#fff1cf') * so[..., None] * .8)
    for i in range(70):        # bokeh
        cx, cy, R = r.uniform(0, l), r.uniform(0, h), r.uniform(24, 105) * u; x0, x1, y0, y1 = int(max(0, cx - R - 3)), int(min(l, cx + R + 3)), int(max(0, cy - R - 3)), int(min(h, cy + R + 3))
        if x1 <= x0 or y1 <= y0: continue
        d = np.hypot(x[y0:y1, x0:x1] - cx, y[y0:y1, x0:x1] - cy) / R; m = doux(1 - d, 0, .07) * (.35 + .5 * doux(d, .6, 1)) * r.uniform(.14, .42); a[y0:y1, x0:x1] = poser(a[y0:y1, x0:x1], m, C(r.choice(['#ffffff', '#ffb9cf', '#ff9dbd', '#fff0d8'])))
    bois = Image.new('RGBA', (l * 2, h * 2)); q = ImageDraw.Draw(bois); places = []
    def pousse(p, w, L, e, n):
        N = max(5, int(L / (14 * u))); pts = [p]; tour = r.normal(0, .0035)
        for i in range(N): w += r.normal(0, .045) + tour; p = (p[0] + math.cos(w) * L / N, p[1] + math.sin(w) * L / N); pts.append(p); places.extend([(p, n, i / N)] * (1 + 2 * (n > 0) + 3 * (i > N * .7))) if n or i > N * .2 else None
        for i in range(N):
            z = max(1.3 * u, e * (1 - .7 * i / N)); (X, Y), (X2, Y2) = pts[i], pts[i + 1]; q.line([2 * X, 2 * Y, 2 * X2, 2 * Y2], (74, 44, 46, 255), max(2, round(2 * z))); q.ellipse([2 * X2 - z, 2 * Y2 - z, 2 * X2 + z, 2 * Y2 + z], (74, 44, 46, 255)) if z > 2.5 else None; q.line([2 * X, 2 * Y - z * .5, 2 * X2, 2 * Y2 - z * .5], (156, 110, 102, 190), max(1, round(z * .4))) if z > 2.5 else None
        if n < 2:
            m = [max(4, int(L / (210 * u))), 2][n]
            for k in range(m): i = int(N * (.22 + .7 * (k + r.uniform(.1, .9)) / m)); pousse(pts[i], math.atan2(pts[i][1] - pts[i - 1][1], pts[i][0] - pts[i - 1][0]) + (1 if k % 2 else -1) * r.uniform(.4, .8), (260 if n == 0 else 110) * u * r.uniform(.7, 1.3), e * .42 * (1 - .4 * i / N), n + 1)
    for b in branches: pousse((b[0], b[1]), b[2], b[3], b[4], 0)
    bois = bois.resize((l, h), 1); im = Image.fromarray(a.clip(0, 255).astype('uint8')).convert('RGBA'); om = Image.new('RGBA', (l, h)); om.paste((120, 50, 70, 70), (int(5 * u), int(9 * u)), bois.getchannel('A')); im.alpha_composite(Image.fromarray(np.dstack([np.asarray(om)[..., :3], flou(np.asarray(om)[..., 3].astype('f4'), 6 * u)]).astype('uint8'), 'RGBA')); im.alpha_composite(bois); mod = [fleur(r, tf * u * k) for k in np.linspace(.62, 1.15, 9) for _ in range(2)]; coeurs = r.choice(len(places), max(6, nf // 7)); idx = np.concatenate([np.repeat(coeurs, r.integers(3, 12, len(coeurs))), r.choice(len(places), nf // 4)])
    for i in idx:
        (X, Y), n, s = places[i]; X += r.normal(0, tf * .95 * u); Y += r.normal(0, tf * .8 * u); f = mod[r.integers(len(mod))]; w = f.width; X0, Y0 = int(X - w / 2), int(Y - w / 2); ob = Image.new('RGBA', f.size, (110, 30, 64, 0)); ob.putalpha(f.getchannel('A').point(lambda v: v * 52 // 255))
        for G, dx in ((ob, int(4 * u)), (f, 0)):
            c = Image.new('RGBA', (l, h)) if False else None; X1, Y1 = X0 + dx, Y0 + dx; cx, cy = max(0, -X1), max(0, -Y1)
            if X1 < l and Y1 < h and cx < w and cy < w: im.alpha_composite(G, (max(0, X1), max(0, Y1)), (cx, cy))
    P = np.asarray(im.convert('RGB')).astype('f4')
    for i in range(int(46 * l * h / (2560 * 1440) / u / u) + 8):       # pétales qui tombent
        t = r.uniform(7, 15) * u * (2.2 if r.random() < .12 else 1); cx, cy, w, e = r.uniform(0, l), r.uniform(0, h), r.uniform(0, 6.3), r.uniform(.3, .62); R = int(t * 1.6) + 2; x0, x1, y0, y1 = int(max(0, cx - R)), int(min(l, cx + R)), int(max(0, cy - R)), int(min(h, cy + R))
        if x1 <= x0 or y1 <= y0: continue
        X, Y = (x[y0:y1, x0:x1] - cx) / t, (y[y0:y1, x0:x1] - cy) / t; X, Y = X * math.cos(w) + Y * math.sin(w), (-X * math.sin(w) + Y * math.cos(w)) / e; m = doux(1 - np.hypot(X, Y * (1 + .35 * X)), 0, .25 if t < 20 * u else .8); P[y0:y1, x0:x1] = poser(P[y0:y1, x0:x1], m * .92, degre(np.clip(X * .5 + .5, 0, 1), [(0, '#f48fb2'), (1, '#ffe4ec')]))
    return grain(r, P, .8)

# ---- Dunes : couches de sable et grand soleil ----
def dunes_(l, h, u, g, sol=(.70, .34, .145), base=.46, n=6):
    r = np.random.default_rng(g); x, y = grille(l, h); v = y / h; a = degre(v, [(0, '#20123f'), (.2, '#57215f'), (.38, '#b8405f'), (.52, '#f5814f'), (.66, '#ffc27a')]); a = ecran(a, etoiles(r, l, h, u, .0004, .22) * (1 - doux(v, .02, .22))[..., None] * .8); d = np.hypot(x - sol[0] * l, y - sol[1] * h) / (sol[2] * h); a = ecran(a, C('#ff9a5a') * (np.exp(-np.clip(d - 1, 0, None) * 1.25) * .62)[..., None]); a = poser(a, doux(1.008 - d, 0, .016), degre((y - (sol[1] - sol[2]) * h) / (2 * sol[2] * h), [(0, '#fff6d8'), (.55, '#ffd58a'), (1, '#ff9c62')])); ba = nuage(r, l, h, 900 * u, 26 * u, 4); a = poser(a, doux(ba, .58, .74) * .36 * doux(v, .1, .3) * (1 - doux(v, .48, .6)), C('#7a2c62'))
    pal = [('#d9705a', '#a8456a'), ('#c95650', '#7f2f5c'), ('#b04248', '#5c214e'), ('#8f3244', '#411842'), ('#6b2440', '#2c1036'), ('#48183a', '#1a0a28')][-n:]
    for i, (cl, om) in enumerate(pal):
        k = i / max(1, n - 1); cr = (base + (1 - base) * .86 * k ** 1.15) * h + (ligne(r, l, (1250 - 90 * i) * u, 3, .33) - .5) * (.20 + .12 * k) * h; cr = flou(cr, 22 * u); m = np.clip(y - cr[None] + .5, 0, 1); dy = y - cr[None]; pr = np.gradient(cr)[None]; lum = np.clip(.5 - pr * 1.9 * (1 if sol[0] > .5 else -1), 0, 1); ar = ligne(r, l, 260 * u, 3); cass = (cr + (18 + 120 * ar) * u * (1 + k))[None]; flanc = doux(y, cass - 5 * u, cass + 9 * u); t = np.clip(lum * .85 + .2 - flanc * .42 - dy / h * 1.15, 0, 1); rid = np.sin((dy * (1 - .25 * k) + 26 * u * nuage(r, l, h, 190 * u, 70 * u, 3) * 2.4 + x * pr * .7) / ((2.4 + 3.2 * k) * u)) * (.045 + .035 * k) * (1 - flanc * .7) * doux(dy, 0, 30 * u); col = poser(np.broadcast_to(C(om), a.shape), np.clip(t + rid, 0, 1), C(cl)); col = ecran(col, C('#ffbf86') * (np.exp(-np.clip(dy, 0, None) / (2.6 * u)) * lum * .75)[..., None]); brume = (1 - k) * .34 * np.exp(-np.clip(dy, 0, None) / (90 * u)); a = poser(a, m, poser(col, brume, C('#f9a070')))
    return grain(r, a)

# ---- Marbre noir, veines d'or ----
def marbre_(l, h, u, g, veines=1.):
    r = np.random.default_rng(g); dx, dy = (nuage(r, l, h, 520 * u, n=5) - .5) * 620 * u, (nuage(r, l, h, 520 * u, n=5) - .5) * 620 * u; b = tordre(nuage(r, l, h, 360 * u, n=7, p=.55), dx, dy); a = degre(b, [(.2, '#07080b'), (.42, '#12141a'), (.56, '#1f232c'), (.68, '#39404c'), (.85, '#5b6472')]); fin = tordre(nuage(r, l, h, 300 * u, n=6), dx * 1.3, dy * .7); w = np.exp(-(np.abs(fin - .5) / .006) ** 1.2) * doux(nuage(r, l, h, 260 * u, n=3), .42, .66); a = ecran(a, C('#9aa6b8') * (w * .5)[..., None])
    for e, larg, seuil, k in ((640, .0060, .40, 1.), (330, .0042, .50, .85)):
        c = tordre(nuage(r, l, h, e * u, n=6, p=.47), dx * .9 + 40 * u, dy * 1.2); pr = doux(nuage(r, l, h, 300 * u, n=4), seuil, seuil + .2); d = np.abs(c - .5) / (larg * (.35 + 1.3 * nuage(r, l, h, 90 * u, n=4))); or_ = np.clip(1.25 - d, 0, 1) ** .7 * pr * k * veines; br = nuage(r, l, h, 26 * u, n=4); ecl = np.clip((nuage(r, l, h, 130 * u, 130 * u, 3) - .3) * 2.2, 0, 1); col = degre(np.clip(br * .7 + ecl * .5, 0, 1), [(0, '#5e3b10'), (.35, '#a8742a'), (.6, '#e0ae55'), (.8, '#ffe2a0'), (1, '#fff8dc')]); a = poser(a, np.clip(np.exp(-(d / 3.2) ** 2) * pr * .55, 0, 1), a * .42); a = poser(a, np.clip(or_, 0, 1), col); a = ecran(a, C('#d99a3c') * (flou(or_, 12 * u) * .30)[..., None])
    p = (r.random((h, l)) > .99985).astype('f4') * doux(b, .4, .6); a = ecran(a, C('#ffdf9a') * (flou(p, .9 * u) * 5 * u * u)[..., None]); return grain(r, a, .9)

# ---- Nébuleuse ----
def nebuleuse_(l, h, u, g, coeur=(.66, .42), et=1.):
    r = np.random.default_rng(g); x, y = grille(l, h); E = 700 * u; dx, dy = (nuage(r, l, h, E, n=6) - .5) * 900 * u, (nuage(r, l, h, E, n=6) - .5) * 900 * u; n1, n2, n3 = (tordre(nuage(r, l, h, 430 * u, n=8, p=.56), dx * k, dy * k) for k in (1, .8, 1.15)); d = np.hypot((x - coeur[0] * l) / (1.15 * h), (y - coeur[1] * h) / (.78 * h)); foyer = np.exp(-d * d * 1.5); a = np.broadcast_to(C('#05040f'), (h, l, 3)).astype('f4')
    for n, c, s, f in ((n1, '#5a2bd8', .40, 1.0), (n2, '#e0378f', .47, .95), (n3, '#1f8fe0', .46, .85)): a = ecran(a, C(c) * (doux(n, s, s + .34) ** 1.35 * (foyer * 1.15 + .10) * f)[..., None])
    a = ecran(a, C('#ffb27a') * (doux(n2 * .6 + n1 * .5, .52, .78) * np.exp(-d * d * 5.5) * .95)[..., None]); a = ecran(a, C('#fff0dc') * (np.exp(-d * d * 42) * .55 * doux(n1, .3, .7))[..., None]); pous = tordre(nuage(r, l, h, 300 * u, n=7, p=.58), dx * 1.2, dy); fil = (1 - np.abs(pous - .5) * 7).clip(0, 1) ** 2; a = a * (1 - (doux(pous, .54, .72) * .80 + fil * .22) * (foyer * .9))[..., None]; a = ecran(a, etoiles(r, l, h, u, .0016 * et, 1., 22)); return grain(r, a)

# ---- Papier : feuilles découpées, du corail à la nuit ----
def papier_(l, h, u, g, centre=(.68, .40), n=9, pas=.105, debut=0.):
    r = np.random.default_rng(g); x, y = grille(l, h); pal = degre(np.linspace(debut, 1, n + 1), [(0, '#fff0c9'), (.14, '#ffd08a'), (.32, '#ff9a6b'), (.5, '#e8606f'), (.68, '#9c3f83'), (.84, '#4c2c78'), (1, '#1f1a4a')]); X, Y = (x - centre[0] * l) / h, (y - centre[1] * h) / h; w = np.arctan2(Y, X); R = np.hypot(X, Y); a = np.broadcast_to(pal[0], (h, l, 3)).astype('f4').copy(); N = 1440; an = (w / (2 * math.pi) + .5) * N; papier = (flou(r.standard_normal((h, l)), .8 * u) * 2.2 + flou(r.standard_normal((h, l)), (.7 * u, 5 * u)) * 3).astype('f4')
    for i in range(1, n + 1):
        s = np.zeros(N)
        for k in range(2, 9): s += r.normal(0, 1) / k ** 1.25 * np.cos(np.arange(N) / N * 2 * math.pi * k + r.uniform(0, 6.3))
        ray = (.13 + pas * (i - 1) * (1 + .07 * i)) * (1 + .17 * s); b = R - np.interp(an, np.arange(N + 1), np.append(ray, ray[0])); m = np.clip(b * h + .5, 0, 1); om = flou(tordre(m, np.full((h, l), 9 * u, 'f4') * -1, np.full((h, l), 13 * u, 'f4') * -1), 15 * u); om2 = flou(tordre(m, np.full((h, l), 3 * u, 'f4') * -1, np.full((h, l), 4 * u, 'f4') * -1), 4 * u); a = a * (1 - np.clip(om * .44 + om2 * .2, 0, 1) * (1 - m))[..., None]; pl = pal[i] * (1 - .10 * (y / h)[..., None]) + 14 * (1 - y / h)[..., None]; a = poser(a, m, pl); tr = np.exp(-((b * h - 1.1 * u) / (1.1 * u)) ** 2) * m; a = ecran(a, 255 * (tr * .30)[..., None].repeat(3, -1))
    return a + papier[..., None]

def confetti_(l, h, u, g, dens=1., vif=1.):
    """Grandes taches de couleur fondues, et des confettis de papier qui tombent."""
    r = np.random.default_rng(g); x, y = grille(l, h); X, Y = x / l + .10 * (nuage(r, l, h, 900 * u, n=3) - .5), y / h + .16 * (nuage(r, l, h, 800 * u, n=3) - .5)
    pts = [(.02, .05, '#3b2bd6'), (.30, -.05, '#8a35f0'), (.62, .02, '#ff4f9a'), (1.0, .0, '#ff9a3c'), (.0, .6, '#1577ff'), (.36, .55, '#6a2ee0'), (.70, .50, '#f0407f'), (1.02, .55, '#ffbf45'), (.05, 1.05, '#10c7c0'), (.40, 1.05, '#3a47e8'), (.72, 1.08, '#a032dc'), (1.0, 1.05, '#ff5f6e')]
    a = np.zeros((h, l, 3), 'f4'); s = np.zeros((h, l), 'f4')
    for px, py, c in pts: w = 1 / (((X - px) * 1.35) ** 2 + (Y - py) ** 2 + .012) ** 1.7; a += w[..., None] * C(c); s += w
    a = a / s[..., None] * vif; k = 3; im = Image.new('RGBA', (l, h), (0, 0, 0, 0)); om = Image.new('L', (l, h), 0); teintes = ['#ffd93d', '#ff6bb0', '#4de8d0', '#62b6ff', '#ffffff', '#ff8a4c', '#b98bff', '#8cf06a']
    for i in range(int(95 * dens)):
        t = float(r.uniform(7, 17) * u * (1 + 1.2 * (r.random() > .88))); n = int(t * 4) + 4; d = Image.new('RGBA', (n * k, n * k), (0, 0, 0, 0)); q = ImageDraw.Draw(d); c = tuple(int(v) for v in C(teintes[r.integers(len(teintes))])) + (int(r.uniform(165, 240)),); m = n * k / 2; z = t * k; q_ = r.integers(3)
        if q_ == 0: q.ellipse((m - z * .55, m - z * .55, m + z * .55, m + z * .55), fill=c)
        elif q_ == 1: q.rounded_rectangle((m - z, m - z * .36, m + z, m + z * .36), z * .16, fill=c)
        else: q.arc((m - z, m - z, m + z, m + z), 20, 200, fill=c, width=int(z * .34))
        d = d.rotate(float(r.uniform(0, 360)), Image.BICUBIC).resize((n, n), Image.LANCZOS); P = (int(r.uniform(-.02, 1.0) * l), int(r.uniform(-.04, 1.0) * h)); im.alpha_composite(d, (max(0, P[0]), max(0, P[1]))) if P[0] < l and P[1] < h else None; om.paste(255, (max(0, P[0]) + int(3 * u), max(0, P[1]) + int(6 * u)), d.split()[3])
    a = a * (1 - .30 * (flou(np.asarray(om, 'f4') / 255, 5 * u))[..., None]); b = np.asarray(im, 'f4'); return grain(r, a * (1 - b[..., 3:] / 255) + b[..., :3] * b[..., 3:] / 255)

def garder(nom, a, dossier=ICI, q=80): Image.fromarray(np.clip(a, 0, 255).astype('uint8')).save(f'{dossier}/{nom}.jpg', quality=q, optimize=True, progressive=dossier != ICI)
ROSE, VERT, BLEU, VIOLET, OR = '#ff8ad4', '#6dffd8', '#62c8ff', '#b48cff', '#ffc98a'
def faire(nom, t, f, w): garder(nom + '-touches', t(), q=78); garder(nom + '-fond', f(), q=76); garder(nom, w(), os.path.join(ICI, '..', 'fonds'), 84)
TOUS = dict(
    confetti=lambda: faire('confetti', lambda: confetti_(*T, .9, 171, 1.5, .82), lambda: confetti_(*F, 1, 172, .75), lambda: confetti_(*W, 1.35, 173, 1.)),
    aurore=lambda: faire('aurore', lambda: aurore_(*T, .5, 101, .72, False, 1.25), lambda: aurore_(*F, .72, 102, .68), lambda: aurore_(*W, 1, 117)),
    abysses=lambda: faire('abysses', lambda: abysses_(*T, .5, 111, [(1050, 210, 46, ROSE, VIOLET, .2), (720, 330, 34, VERT, BLEU, -.2), (1380, 320, 40, BLEU, VIOLET, .15), (420, 190, 36, OR, ROSE, .1), (1690, 200, 34, VERT, BLEU, -.15), (150, 330, 30, ROSE, VIOLET, .2), (1950, 330, 36, OR, ROSE, .2)], 1.1), lambda: abysses_(*F, .7, 112, [(1180, 250, 92, ROSE, VIOLET, .25), (760, 420, 52, VERT, BLEU, -.2), (1420, 560, 44, OR, ROSE, .1), (420, 240, 36, BLEU, VIOLET, .2)]), lambda: abysses_(*W, 1, 113, [(1760, 420, 158, ROSE, VIOLET, .28), (980, 700, 84, VERT, BLEU, -.22), (2230, 820, 70, OR, ROSE, .15), (520, 380, 56, BLEU, VIOLET, .2), (1330, 300, 40, VERT, BLEU, .1)])),
    sakura=lambda: faire('sakura', lambda: sakura_(*T, .55, 121, [(540, 640, -.58, 900, 12), (-20, 250, .10, 700, 11), (2120, 90, 2.9, 1000, 13)], 620, 36), lambda: sakura_(*F, .8, 122, [(1620, 60, 2.72, 1250, 15), (1620, 520, 2.95, 560, 9)], 330, 38), lambda: sakura_(*W, 1, 131, [(2590, 110, 2.74, 2050, 24), (2590, 760, 2.9, 900, 13), (-30, 1330, -.42, 700, 12)], 520, 46)),
    dunes=lambda: faire('dunes', lambda: dunes_(*T, .5, 133, (.5, .36, .20), .44), lambda: dunes_(*F, .7, 132), lambda: dunes_(*W, 1, 131)),
    marbre=lambda: faire('marbre', lambda: marbre_(*T, .5, 141, 1.), lambda: marbre_(*F, .75, 142), lambda: marbre_(*W, 1, 143)),
    nebuleuse=lambda: faire('nebuleuse', lambda: nebuleuse_(*T, .5, 151, (.5, .45)), lambda: nebuleuse_(*F, .7, 152), lambda: nebuleuse_(*W, 1, 153)),
    papier=lambda: faire('papier', lambda: papier_(*T, .5, 161, (.455, .36), 14, .085, .36), lambda: papier_(*F, .7, 162), lambda: papier_(*W, 1, 163)))
if __name__ == '__main__':
    for n in sys.argv[1:] or TOUS: TOUS[n](); print(n)
