"""Dessine les icônes des applis (png et ico) avec les couleurs et les traits de src/Pastille.cs et src/UI.cs. Lance : python3 dessiner.py"""
import io, os, re, subprocess, tempfile, json
from PIL import Image
ICI = os.path.dirname(os.path.abspath(__file__)); SRC = os.path.join(ICI, '..', 'src')
ui = open(os.path.join(SRC, 'UI.cs'), encoding='utf-8').read(); pa = open(os.path.join(SRC, 'Pastille.cs'), encoding='utf-8').read()
TRACE = dict(re.findall(r'\["(\w+)"\] = "(M[^"]+)"', ui)); TEINTE = {a: (b, c) for a, b, c in re.findall(r'\["(\w+)"\] = \("(#\w+)", "(#\w+)"\)', pa)}

def cadre(dedans, defs, haut, bas, milieu=None):
    m = f'<stop offset=".5" stop-color="{milieu}"/>' if milieu else ''
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256"><defs><linearGradient id="f" x1="0" y1="0" x2=".7" y2="1"><stop stop-color="{haut}"/>{m}<stop offset="1" stop-color="{bas}"/></linearGradient>
<linearGradient id="r" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fff" stop-opacity=".34"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient><clipPath id="c"><rect x="8" y="8" width="240" height="240" rx="58"/></clipPath>{defs}</defs>
<g clip-path="url(#c)"><rect width="256" height="256" fill="url(#f)"/><ellipse cx="128" cy="0" rx="210" ry="118" fill="url(#r)"/>{dedans}</g><rect x="9.5" y="9.5" width="237" height="237" rx="56.5" fill="none" stroke="#fff" stroke-opacity=".28" stroke-width="3"/></svg>'''
def simple(ic, taille):
    t = TRACE[ic]; g = 2.5 if taille <= 24 else 2.1 if taille <= 48 else 1.8
    return cadre(f'<g transform="translate(50 50) scale(6.5)" fill="none" stroke-linecap="round" stroke-linejoin="round"><path d="{t}" stroke="#000" stroke-opacity=".16" stroke-width="{g}" transform="translate(0 .7)"/><path d="{t}" stroke="#fff" stroke-width="{g}"/></g>', '', *TEINTE[ic])
def navigateur(taille):
    """Une petite planète et son anneau : le web, et de quoi se promener autour."""
    fin = taille <= 32; e = 20 if fin else 15
    defs = '''<radialGradient id="p" cx=".34" cy=".28" r=".85"><stop stop-color="#FFF6D8"/><stop offset=".42" stop-color="#FFC95C"/><stop offset="1" stop-color="#FF6B6B"/></radialGradient>
<linearGradient id="a" x1="0" x2="1"><stop stop-color="#fff"/><stop offset="1" stop-color="#BDF3FF"/></linearGradient><clipPath id="h"><rect x="-140" y="-140" width="280" height="140"/></clipPath><clipPath id="b"><rect x="-140" y="0" width="280" height="140"/></clipPath>'''
    anneau = f'<ellipse rx="96" ry="31" fill="none" stroke="url(#a)" stroke-width="{e}"/>'
    etoiles = '' if fin else '<path d="M196 50 q3 15 18 18 q-15 3 -18 18 q-3 -15 -18 -18 q15 -3 18 -18Z" fill="#fff"/><circle cx="58" cy="70" r="5" fill="#fff" opacity=".85"/><circle cx="196" cy="196" r="4" fill="#fff" opacity=".7"/>'
    return cadre(f'{etoiles}<g transform="translate(128 131) rotate(-24)"><g clip-path="url(#h)">{anneau}</g><circle r="59" fill="#1B1466" opacity=".22" cy="7"/><circle r="59" fill="url(#p)"/><path d="M-51 -22 q52 17 102 -3 M-57 9 q58 20 114 -2" fill="none" stroke="#fff" stroke-opacity=".38" stroke-width="7" stroke-linecap="round" transform="rotate(10)"/><g clip-path="url(#b)">{anneau}</g></g>', defs, '#2FC6FF', '#B13DFF', '#4A57FF')

def limpide(taille):
    """La goutte, claire comme du verre."""
    g = 'M128 44 C150 82 184 112 184 150 A56 56 0 0 1 72 150 C72 112 106 82 128 44Z'
    defs = '<linearGradient id="g" x1=".2" y1="0" x2=".8" y2="1"><stop stop-color="#fff"/><stop offset="1" stop-color="#C9F1FF"/></linearGradient>'
    return cadre(f'<path d="{g}" fill="#3A0A5E" opacity=".22" transform="translate(0 8)"/><path d="{g}" fill="url(#g)"/>' + ('' if taille <= 32 else '<path d="M94 152 a34 34 0 0 0 30 33" fill="none" stroke="#FF6FA8" stroke-width="10" stroke-linecap="round" opacity=".75"/>'), defs, '#FFB347', '#7A3BFF', '#FF4F87')

APPLIS = {'Agenda': 'agenda', 'Apercu': 'signer', 'Captures': 'capture', 'Concentration': 'concentration', 'Entretien': 'sante', 'Envoi': 'envoi', 'Fichiers': 'dossier', 'Magasin': 'magasin', 'Meteo': 'eclaircie', 'Navigateur': navigateur, '../limpide': limpide, 'Parametres': 'reglages', 'Piles': 'piles', 'Raccourcis': 'raccourcis', 'Recopie': 'recopie', 'Sauvegarde': 'sauvegarde', 'Taches': 'taches'}
TAILLES = [256, 128, 64, 48, 32, 24, 20, 16]
travail = [(n, t, ic(t) if callable(ic) else simple(ic, t)) for n, ic in APPLIS.items() for t in TAILLES]
with tempfile.TemporaryDirectory() as d:
    json.dump([(f'{os.path.basename(n)}-{t}.png', t, s) for n, t, s in travail], open(d + '/l.json', 'w'))
    open(d + '/r.js', 'w').write("const {chromium}=require('playwright'),l=require('./l.json');(async()=>{const b=await chromium.launch(),p=await b.newPage();for(const [n,t,s] of l){await p.setViewportSize({width:t,height:t});await p.setContent('<style>*{margin:0}svg{display:block;width:'+t+'px;height:'+t+'px}</style>'+s);await p.screenshot({path:__dirname+'/'+n,omitBackground:true})}await b.close()})()")
    subprocess.run(['node', d + '/r.js'], check=True)
    for n in APPLIS:
        im = {t: Image.open(f'{d}/{os.path.basename(n)}-{t}.png').convert('RGBA') for t in TAILLES}; im[256].save(f'{ICI}/{n}.png', optimize=True)
        im[256].save(f'{ICI}/{n}.ico', sizes=[(t, t) for t in TAILLES if t != 128], append_images=[im[t] for t in TAILLES if t not in (256, 128)])
