"""Dessine les décors des thèmes de Limpide : <nom>-touches (2100x600, centre = coeur du motif) et <nom>-fond (1600x1000).
Usage : python3 dessiner.py [noms]   (numpy, scipy, pillow)"""
import sys, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter as flou, zoom
ICI = os.path.dirname(os.path.abspath(__file__)); T = (2100, 600); F = (1600, 1000)

def sauver(nom, a, alpha=False):
    im = a if isinstance(a, Image.Image) else Image.fromarray(np.clip(a, 0, 255).astype('uint8'), 'RGBA' if alpha else 'RGB')
    if alpha: im.quantize(256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.FLOYDSTEINBERG).save(f'{ICI}/{nom}.png', optimize=True)
    else: im.convert('RGB').save(f'{ICI}/{nom}.jpg', quality=78, optimize=True)
def bruit(r, l, h, s): a = flou(r.standard_normal((h, l)), s, mode='wrap'); return a / a.std()
def grille(l, h): return np.meshgrid(np.arange(l, dtype='f4'), np.arange(h, dtype='f4'))
def mele(a, b, t): t = t[..., None]; return a * (1 - t) + b * t
def C(s): return np.array([int(s[i:i+2], 16) for i in (1, 3, 5)], 'f4')
def degre(t, pts):
    return np.stack([np.interp(t, [p[0] for p in pts], [C(p[1])[i] for p in pts]) for i in range(3)], -1)

# ---- Trou noir : vrais rayons lumineux courbés (métrique de Schwarzschild) ----
def trou(l, h, cx, cy, ech, rot, graine):
    r = np.random.default_rng(graine); x, y = grille(l, h); x = (x - cx) / ech; y = (cy - y) / ech
    x, y = x * math.cos(rot) + y * math.sin(rot), -x * math.sin(rot) + y * math.cos(rot)
    incl = math.radians(8); D = 26.
    cam = np.array([0, D * math.sin(incl), -D * math.cos(incl)]); av = -cam / D; haut = np.array([0, math.cos(incl), math.sin(incl)]); dr = np.array([1., 0, 0])
    p = np.broadcast_to(cam, (h * l, 3)).astype('f4').copy(); v = (av + (x.reshape(-1, 1) * dr + y.reshape(-1, 1) * haut) / D * 1.0).astype('f4'); v /= np.linalg.norm(v, axis=1, keepdims=True)
    h2 = (np.cross(p, v) ** 2).sum(1); lum = np.zeros((h * l, 3), 'f4'); voile = np.ones(h * l, 'f4'); vivant = np.arange(h * l)
    ang = flou(r.standard_normal((400, 1440)), (1.3, 60), mode=('nearest', 'wrap')); ang /= ang.std()
    for _ in range(420):
        P = p[vivant]; V = v[vivant]; R2 = (P * P).sum(1); R = np.sqrt(R2); dt = np.clip(R * .07, .04, 1.2)[:, None]
        V2 = V - 1.5 * h2[vivant][:, None] * P / (R2 * R2 * R)[:, None] * dt; N = P + V2 * dt
        coupe = P[:, 1] * N[:, 1] < 0
        if coupe.any():
            k = np.flatnonzero(coupe); f = P[k, 1] / (P[k, 1] - N[k, 1]); Q = P[k] + (N[k] - P[k]) * f[:, None]; q = np.hypot(Q[:, 0], Q[:, 2]); d = (q > 2.9) & (q < 15)
            k = k[d]; q = q[d]; Q = Q[d]; t = (q - 2.9) / 12.1; an = ang[np.clip(t * 399, 0, 399).astype(int), ((np.arctan2(Q[:, 2], Q[:, 0]) + 3.1416 + 2.2 * np.log(q)) / 6.2832 * 1439).astype(int) % 1440]
            dop = 1 - .42 * Q[:, 0] / q * np.sqrt(3 / q)                # le côté qui vient vers nous brille plus
            I = np.exp(-t * 3.6) * (1 + .36 * an).clip(.1) * dop ** 3 * np.minimum(1, (q - 2.9) * 3) * np.minimum(1, (15 - q) / 4); i = vivant[k]
            lum[i] += voile[i][:, None] * I[:, None] * degre(np.clip(t * 1.5, 0, 1), [(0, '#fff3d6'), (.3, '#ffc070'), (.65, '#f07a2c'), (1, '#8a3212')]) / 255; voile[i] *= 1 - np.minimum(.85, I * 1.1)
        p[vivant] = N; v[vivant] = V2; vivant = vivant[(R > 1.03) & ((R < 40))]
        if not len(vivant): break
    loin = (np.linalg.norm(p, axis=1) > 20).reshape(h, l)
    a = lum.reshape(h, l, 3) * 1.5; halo = sum(np.stack([flou(a[..., c], s) for c in range(3)], -1) * w for s, w in ((6, .28), (28, .24), (90, .3)))
    et = np.zeros((h, l)); n = l * h // 5500; et[r.integers(0, h, n), r.integers(0, l, n)] = r.random(n) ** 5 * 9; et = flou(et, .8) * 2 * loin * voile.reshape(h, l)
    a = a + halo + et[..., None] * np.array([1, .95, .85]) + np.array([.055, .032, .022]) * loin[..., None]
    return 255 * (1 - np.exp(-a * 1.55)) ** .9
def trou_noir():
    sauver('trou-touches', trou(*T, 1050, 300, 15, .3, 3)); sauver('trou-fond', trou(*F, 1030, 330, 42, .33, 4))

# ---- Feuilles ----
def feuille(r, t):
    k = 3; n = t * k; im = Image.new('RGBA', (n, n)); d = ImageDraw.Draw(im); c = n / 2; cy = n * .56
    demi = [(0, 1.0), (7, .80), (13, .84), (17, .62), (24, .50), (34, .74), (38, .70), (46, .98), (53, .80), (61, .80), (64, .60), (76, .44), (88, .62), (95, .56), (102, .72), (110, .56), (122, .42), (145, .30), (172, .20)]
    tours = [(a, b) for a, b in demi] + [(360 - a, b) for a, b in demi[:0:-1]]
    P = lambda a, b: (c + math.sin(math.radians(a)) * b * n * .46, cy - math.cos(math.radians(a)) * b * n * .46)
    pts = [P(a, b * r.uniform(.95, 1.05)) for a, b in tours]
    base = C(r.choice(['#f6b21b', '#f8c832', '#ee8a1c', '#e46a16', '#c9410f', '#a62c12', '#7d2413', '#f09a22', '#d85a12'])); fonce = base * np.array([.72, .55, .5])
    m = Image.new('L', (n, n)); ImageDraw.Draw(m).polygon(pts, 255); x, y = grille(n, n); q = np.hypot(x - c, y - cy) / (n * .46); g = bruit(r, n // 6, n // 6, 5); g = zoom(g, 6, order=1); g = np.pad(g, ((0, n - g.shape[0]), (0, n - g.shape[1])), mode='edge')
    col = mele(np.broadcast_to(base, (n, n, 3)), fonce, np.clip(.15 + .22 * g + .3 * (q - .45), 0, .85)); im = Image.fromarray(np.dstack([np.clip(col, 0, 255), np.asarray(m)]).astype('uint8'), 'RGBA'); d = ImageDraw.Draw(im)
    nerv = tuple(int(v) for v in np.clip(base * .55 + 110 * np.array([1, .8, .5]), 0, 255)); nb = n / 190
    for a, b in ((0, .93), (46, .9), (-46, .9), (102, .64), (-102, .64)):
        d.line([P(0, 0), P(a, b)], nerv + (210,), int(2.2 * nb) + 1)
        for f in (.35, .55, .74):
            for s in (-1, 1): bx, by = P(a, b * f); aa = math.radians(a + s * 38); L = n * .13 * (1 - f * .6); d.line([(bx, by), (bx + math.sin(aa) * L, by - math.cos(aa) * L)], nerv + (120,), int(nb) + 1)
    d.line([P(0, 0), (c + n * .03, cy + n * .2), (c + n * .07, n * .99)], (150, 40, 25, 255), int(3 * nb) + 1)
    return im.rotate(r.uniform(0, 360), Image.BICUBIC).resize((t, t), Image.LANCZOS)
def tas(l, h, graine, n, t0, t1, ou):
    r = np.random.default_rng(graine); im = Image.new('RGBA', (l, h), (46, 20, 12, 255)); jeu = [feuille(r, int(r.integers(t0, t1))) for _ in range(46)]
    for i in range(n):
        f = jeu[r.integers(len(jeu))]; x, y = ou(r); x -= f.width // 2; y -= f.height // 2; sh = Image.new('RGBA', f.size, (20, 6, 2, 0)); sh.putalpha(f.getchannel('A').filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v * .6)))
        im.alpha_composite(sh, (max(0, x + 4), max(0, y + 7)), (max(0, -x - 4), max(0, -y - 7))) if x < l and y < h else None
        if x < l and y < h: im.alpha_composite(f, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))
    return im
def automne():
    sauver('automne-touches', tas(*T, 5, 950, 90, 170, lambda r: (int(r.integers(0, T[0])), int(r.integers(0, T[1])))))
    sauver('automne-fond', tas(*F, 6, 620, 150, 300, lambda r: (int(r.integers(0, F[0])), int(r.integers(0, F[1])))))

# ---- Café renversé ----
def flaque(l, h, champ, graine):
    r = np.random.default_rng(graine); x, y = grille(l, h); f = champ(x, y) + .075 * bruit(r, l, h, 52) + .012 * bruit(r, l, h, 16)
    f = flou(f, 3); e = np.clip(f / .30, 0, 1); ht = np.sqrt(1 - (1 - e) ** 2) + .03 * bruit(r, l, h, 44); ht = flou(ht, 2.2); gy, gx = np.gradient(ht * 22); nz = 1 / np.sqrt(gx ** 2 + gy ** 2 + 1); lx, ly, lz = -.5, -.68, .54
    sp = np.clip((-gx * lx - gy * ly + lz) * nz, 0, 1); refl = np.clip(flou((sp > .93).astype('f4'), 1.6) * 1.1, 0, 1)
    col = degre(np.clip(flou(f, 5) / .5, 0, 1), [(0, '#c98a3a'), (.13, '#a65c17'), (.34, '#6b2f0b'), (.7, '#3a1606'), (1, '#260d04')]); reflet = np.clip(bruit(r, l, h, 60) * .5 - .55, 0, .28) * (f > .3)
    col = mele(mele(col, np.broadcast_to(C('#e9d3bd'), col.shape), flou(reflet, 5)), np.broadcast_to(C('#fff8ef'), col.shape), refl * .85); a = np.clip(f / .035, 0, 1)
    om = flou(a, 7); om = np.roll(om, (6, 4), (0, 1)) * .32; A = a + (1 - a) * om; col = mele(np.broadcast_to(C('#4a2a12'), col.shape), col, a / np.maximum(A, 1e-3)); return np.dstack([col, A * 255])
def cafe():
    G = [(1085, 318, 150, 92), (1205, 268, 96, 50), (950, 372, 78, 46), (1010, 215, 40, 30), (1330, 380, 62, 44), (845, 262, 46, 34), (700, 340, 70, 48), (1480, 285, 84, 52), (560, 240, 34, 28), (1660, 340, 60, 46), (400, 330, 74, 50), (1830, 260, 50, 38), (1120, 470, 70, 44), (900, 120, 60, 40), (1300, 130, 48, 34), (220, 250, 48, 36), (960, 540, 40, 30), (1990, 380, 66, 42)]
    sauver('cafe-touches', flaque(*T, lambda x, y: np.max([.75 - np.hypot((x - a) / b, (y - c) / d) * .75 for a, c, b, d in G], 0) * .9, 8), True)
    H = [(1180, 60, 430, 250), (1330, 330, 150, 190), (900, 190, 190, 90), (1300, 600, 60, 80), (760, 330, 50, 40), (1180, 440, 46, 50), (1400, 760, 34, 40), (600, 90, 60, 44)]
    sauver('cafe-fond', flaque(*F, lambda x, y: np.max([.75 - np.hypot((x - a) / b, (y - c) / d) * .75 for a, c, b, d in H], 0) * .9, 9), True)

# ---- Pluie sur la vitre ----
def vitre(l, h, graine, n, gros):
    r = np.random.default_rng(graine); x, y = grille(l, h); v = y / h + .10 * bruit(r, l, h, 90)
    fond = degre(np.clip(v, 0, 1), [(0, '#9fabb0'), (.34, '#7d8a8e'), (.46, '#33403c'), (.6, '#2a2f2d'), (.74, '#4b4a46'), (.84, '#3f6a24'), (1, '#4f8a22')]) * .62
    for _ in range(int(l * h / 90000)):
        a, b, s = r.uniform(0, l), r.uniform(.4, .8) * h, r.uniform(18, 46); fond += (np.clip((s - np.hypot(x - a, y - b)) / 5, 0, 1) * r.uniform(20, 70))[..., None] * C(r.choice(['#ffd9a0', '#ffffff', '#ff9a80', '#a8cfff'])) / 255
    fond = np.stack([flou(fond[..., c], 9) for c in range(3)], -1); H = np.zeros((h, l), 'f4')
    for i in range(n):
        s = gros * (.13 + .87 * r.random() ** 7); a, b = r.uniform(0, l), r.uniform(0, h); w = s * r.uniform(.85, 2.1); t = -.35; x0, x1, y0, y1 = [int(q) for q in (max(0, a - w - 3), min(l, a + w + 3), max(0, b - w - 3), min(h, b + w + 3))]
        if x1 <= x0 or y1 <= y0: continue
        X = x[y0:y1, x0:x1] - a; Y = y[y0:y1, x0:x1] - b; U = X * math.cos(t) + Y * math.sin(t); V = -X * math.sin(t) + Y * math.cos(t); H[y0:y1, x0:x1] = np.maximum(H[y0:y1, x0:x1], np.sqrt(np.clip(1 - (U / w) ** 2 - (V / (s * (.72 + .2 * U / w))) ** 2, 0, 1)) * s * .8)
    H = flou(H, .9); gy, gx = np.gradient(H); m = np.clip(H / 1.6, 0, 1); X = np.clip(x - gx * 70, 0, l - 1).astype(int); Y = np.clip(h - 1 - y * .9 + gy * 90, 0, h - 1).astype(int); col = fond[Y, X] * 1.18 + np.clip(-gx * .5 - gy, -1, 1.3)[..., None] * 40
    sp = np.clip((gx * .5 + gy) * 1.0 - .62, 0, 1); return mele(fond, col, m * .92) + (flou(sp, .6) * m)[..., None] * 150
def pluie(): sauver('pluie-touches', vitre(*T, 12, 1100, 26)); sauver('pluie-fond', vitre(*F, 13, 900, 34))

# ---- Tissus ----
def jean_(l, h, graine, couture):
    r = np.random.default_rng(graine); x, y = grille(l, h); u = (x + y * .62 + .8 * bruit(r, l, h, 9)) % 7 / 7; s = np.sin(np.pi * u) ** 1.3; fil = .5 + .5 * np.sin((y * 1.5 - x * .25) * .95 + 2.2 * np.floor((x + y * .62) / 7)); use = flou(r.standard_normal((h, l)), (11, 2)); use /= use.std()
    a = 30 + s * (48 + 30 * fil) + 5 * use + 6 * r.standard_normal((h, l)) + 7 * bruit(r, l, h, 70); col = a[..., None] * np.array([.97, .99, 1.05])
    for (x0, y0, x1, y1) in couture:
        dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy); dx /= L; dy /= L; d = (x - x0) * -dy + (y - y0) * dx; t = (x - x0) * dx + (y - y0) * dy; col *= (1 - .42 * np.exp(-(d / 5) ** 2) + .16 * np.exp(-((d - 12) / 7) ** 2))[..., None]
        for o in (14, 30):
            q = (t % 21) / 21; pt = np.clip(2.6 - np.abs(d - o), 0, 1) * np.clip((.36 - np.abs(q - .5)) * 14, 0, 1); omb = np.clip(4.6 - np.abs(d - o - 1.5), 0, 1) * .4; col *= (1 - omb)[..., None]; tors = .8 + .2 * np.sin(t * 1.7 + d * 2); col = mele(col, C('#d08a3c') * tors[..., None], pt)
    return col
def jean(): sauver('jean-touches', jean_(*T, 21, [(0, 250, 2100, 290)])); sauver('jean-fond', jean_(*F, 22, [(900, 0, 1600, 560)]))
def maille_(l, h, graine):
    r = np.random.default_rng(graine); x, y = grille(l, h); x = x + 4 * bruit(r, l, h, 80); y = y + 4 * bruit(r, l, h, 80); P = 9.; rg = np.floor(y / P); u = ((x + (rg % 2) * P / 2) % P) / P - .5; v = (y % P) / P - .5
    noeud = np.exp(-((u * 1.0 + v * .55) ** 2 * 11 + (v * 1.25) ** 2 * 11)); trous = np.exp(-(((np.abs(u) - .5) * 3.4) ** 2 + (v * 3.2) ** 2)); vague = .5 + .5 * np.tanh(bruit(r, l, h, 120) * .9)
    return (34 + noeud * (62 + 52 * vague) - 26 * trous + 5 * r.standard_normal((h, l)))[..., None] * np.array([1.02, 1., .99])
def maille(): sauver('maille-touches', maille_(*T, 31)); sauver('maille-fond', maille_(*F, 32))

# ---- Blocs ----
B = 16
def bloc(r, nom):
    def n(cs, p=None): return np.array([C(c) for c in cs])[r.choice(len(cs), (B, B), p=p)]
    terre = n(['#866043', '#79553a', '#966c4a', '#5f432f', '#8f6a4c'])
    if nom == 'terre': return terre
    if nom == 'herbe':
        v = n(['#6aa83c', '#5d9a33', '#78b848', '#528a2c']); m = np.arange(B)[:, None] < (3 + r.integers(0, 3, B))[None]; return np.where(m[..., None], v, terre)
    if nom == 'feuilles': return n(['#3d7a26', '#2f651c', '#4b8f2f', '#244f15'])
    if nom == 'bois': return np.broadcast_to(np.array([C(c) for c in ['#5a4327', '#6b5130', '#4a361e', '#7a5d38']])[r.integers(0, 4, B)][None], (B, B, 3)) + r.normal(0, 4, (B, B, 1))
    p = n(['#7d7d7d', '#747474', '#888888', '#696969'])
    for _ in range(3): a, b = r.integers(0, B - 5), r.integers(0, B); p[b, a:a + 5] = C('#5f5f5f')
    if nom in ('or', 'diamant', 'rubis'):
        c = {'or': ['#fcee4b', '#d9a520'], 'diamant': ['#5decf5', '#2bc7ac'], 'rubis': ['#ff4a3a', '#a81a10']}[nom]
        for _ in range(5): a, b = r.integers(1, B - 3, 2); p[b:b + 2, a:a + 3] = C(c[0]); p[b + 1, a:a + 2] = C(c[1])
    return p
def paysage(l, h, graine, px, sol, arbres):
    r = np.random.default_rng(graine); t = B * px; nx, ny = l // t + 2, h // t + 2; im = np.zeros((ny * B, nx * B, 3), 'f4'); yy = np.linspace(0, 1, ny * B)[:, None]; im[:] = degre(yy * np.ones((1, nx * B)), [(0, '#5aa7f0'), (.6, '#a9d6fb'), (1, '#c9e8ff')])
    for _ in range(nx // 3): a, b = r.integers(0, nx * B - 30), r.integers(2, max(3, ny * 4)); im[b:b + 4, a:a + int(r.integers(14, 34))] = (250, 252, 255)
    def pose(i, j, nom):
        if 0 <= i < nx and 0 <= j < ny: im[j * B:j * B + B, i * B:i * B + B] = bloc(r, nom) * (1 - .05 * (i * 7 + j * 3 & 1))
    for i in range(nx):
        s = sol(i, nx, ny); pose(i, s, 'herbe')
        for j in range(s + 1, ny): pose(i, j, 'terre' if j < s + 3 - (i * 5 % 3 == 0) else r.choice(['pierre', 'or', 'diamant', 'rubis'], p=[.84, .05, .06, .05]))
    for i in arbres(nx):
        s = sol(i, nx, ny)
        for q in (1, 2, 3): pose(i, s - q, 'bois')
        for dx in (-2, -1, 0, 1, 2):
            for q in (3, 4): pose(i + dx, s - q, 'feuilles') if not (dx == 0 and q == 3) else None
        for dx in (-1, 0, 1): pose(i + dx, s - 5, 'feuilles')
    return np.repeat(np.repeat(im, px, 0), px, 1)[:h, :l]
def blocs():
    sauver('blocs-touches', paysage(*T, 41, 5, lambda i, nx, ny: 3 - (i * 7 % 5 == 1), lambda nx: ()))
    sauver('blocs-fond', paysage(*F, 43, 4, lambda i, nx, ny: int(ny * .62 - 2.4 * math.sin(i * .33) - 1.4 * math.sin(i * .8)), lambda nx: (5, 13, 19)))

# ---- Planche-contact (le site MyBlackWhite) ----
def film(l, h, graine, hb, coeur, rond):
    r = np.random.default_rng(graine); im = Image.new('RGBA', (l, h), (8, 8, 10, 255)); d = ImageDraw.Draw(im); y = coeur[1] - hb / 2; y -= math.ceil(y / (hb + 16)) * (hb + 16)
    while y < h:
        d.rectangle([0, y, l, y + hb], (24, 24, 27, 255)); p = hb * .1
        for x in np.arange(-p, l, p * 1.75):
            for q in (y + p * .45, y + hb - p * 1.5): d.rounded_rectangle([x, q, x + p * .95, q + p * 1.05], p * .22, (226, 226, 222, 255))
        w = hb * .98; x = coeur[0] - w / 2; x -= math.ceil(x / (w + 12)) * (w + 12)
        while x < l:
            X, Y = np.meshgrid(np.linspace(-1, 1, int(w)), np.linspace(-1, 1, int(hb - p * 4))); a = r.uniform(-1, 1, 6); g = 120 + 62 * a[0] * X + 62 * a[1] * Y
            g = np.where(Y > .25 * a[2] + .22 * np.sin(X * 3 + a[3] * 3), g * .36, g); g = np.where(np.hypot(X - a[4] * .6, (Y + .35) * 1.05) < .2, 236, g) + r.normal(0, 9, X.shape); im.paste(Image.fromarray(np.clip(g, 0, 255).astype('uint8')), (int(x), int(y + p * 2))); x += w + 12
        y += hb + 16
    k = 2; tr = Image.new('RGBA', (l * k, h * k)); q = ImageDraw.Draw(tr); cx, cy = coeur
    for t in np.linspace(-.3, 6.9, 900):
        e = 1 + .05 * math.sin(t * 2.1) + .018 * t; X, Y = (cx + math.cos(t) * rond[0] * e) * k, (cy + math.sin(t) * rond[1] * e) * k; z = (4.6 + 1.6 * math.sin(t * 3)) * k * .8; q.ellipse([X - z, Y - z, X + z, Y + z], (224, 38, 43, 235))
    im.alpha_composite(tr.resize((l, h), Image.LANCZOS)); return im
def planche(): sauver('planche-touches', film(*T, 51, 190, (1050, 300), (150, 118))); sauver('planche-fond', film(*F, 52, 250, (1130, 250), (170, 150)))

# ---- Redless (le jeu de MyBlackWhite) : ville de nuit, pluie, cadre néon et cases vertes ou rouges ----
def neon(l, h, graine, cases, horizon):
    r = np.random.default_rng(graine); y = np.linspace(0, 1, h)[:, None] * np.ones((1, l)); im = Image.fromarray(degre(y, [(0, '#0a1a2c'), (.55, '#0d3240'), (1, '#07202a')]).astype('uint8')).convert('RGBA'); d = ImageDraw.Draw(im)
    for plan, c in enumerate([(13, 44, 58), (9, 31, 43), (5, 19, 28)]):
        x = -20
        while x < l:
            w = int(r.integers(60, 150)); t = int(h * (horizon + .12 * plan - r.uniform(0, .34))); d.rectangle([x, t, x + w, h], c + (255,)); f = C(r.choice(['#58e6e0', '#9ff4ee', '#58e6e0', '#ffb36a', '#ff4d9a']))
            for b in range(t + 10, h, 13):
                for a in range(x + 8, x + w - 10, 11):
                    if r.random() < .10 + .05 * plan: d.rectangle([a, b, a + 5, b + 4], tuple(int(v) for v in f * r.uniform(.35, 1)) + (255,))
            x += w + int(r.integers(0, 26))
    lu = Image.new('RGBA', (l, h)); q = ImageDraw.Draw(lu)
    for _ in range(l * h // 5200): a, b, n = r.integers(0, l), r.integers(0, h), r.integers(10, 30); q.line([a, b, a - n * .15, b + n], (150, 220, 240, int(r.integers(30, 90))), 1)
    for (a, b, t, c) in cases:
        k = C(c); p = t * .16; forme = [(a + p, b), (a + t, b), (a + t, b + t - p), (a + t - p, b + t), (a, b + t), (a, b + p)]; aura = Image.new('RGBA', (l, h)); ImageDraw.Draw(aura).polygon(forme, tuple(int(v) for v in k) + (200,)); im.alpha_composite(aura.filter(ImageFilter.GaussianBlur(t * .24)))
        g = degre(np.linspace(0, 1, t)[:, None] * np.ones((1, t)), [(0, c), (1, '#%02x%02x%02x' % tuple(int(v * .55) for v in k))]); m = Image.new('L', (t, t)); ImageDraw.Draw(m).polygon([(u - a, v - b) for u, v in forme], 255); im.paste(Image.fromarray(g.astype('uint8')), (a, b), m); o = ImageDraw.Draw(im); e = t * .32; z = max(3, t // 18); n = tuple(int(v * .3) for v in k) + (255,)
        if c == '#ff2d55': o.line([a + e, b + e, a + t - e, b + t - e], n, z + 2); o.line([a + t - e, b + e, a + e, b + t - e], n, z + 2)
        else: o.ellipse([a + e, b + e, a + t - e, b + t - e], outline=n, width=z)
    im.alpha_composite(lu); a = np.asarray(im.convert('RGB')).astype('f4'); a[::3] *= .84; return a
def redless():
    V, R, B, O = '#2bff8a', '#ff2d55', '#36c9ff', '#ffc84a'
    sauver('redless-touches', neon(*T, 61, [(1012, 262, 76, V), (1120, 330, 66, R), (900, 226, 66, V), (1240, 236, 72, V), (770, 320, 66, R), (1370, 320, 66, B), (630, 232, 70, V), (1510, 226, 66, R), (480, 330, 66, O), (1660, 330, 70, V), (1060, 470, 66, V), (900, 480, 60, R), (1060, 90, 62, R), (1200, 110, 62, V), (300, 210, 66, V), (1850, 240, 66, V), (160, 420, 66, R), (700, 90, 60, V), (1420, 480, 62, V), (1960, 450, 60, R)], .62))
    sauver('redless-fond', neon(*F, 62, [(1190, 70, 110, V), (1330, 150, 96, V), (1080, 230, 90, R), (1230, 330, 84, V), (1370, 430, 70, R), (930, 110, 64, B), (1120, 520, 60, V), (1290, 640, 50, V)], .66))

TOUS = dict(redless=redless, trou=trou_noir, automne=automne, cafe=cafe, pluie=pluie, jean=jean, maille=maille, blocs=blocs, planche=planche)
for n in sys.argv[1:] or TOUS: TOUS[n](); print(n)
