# Builds docs/ui-refresh-preview/compare.html: the original (facit) screens next to the refreshed ones, plus a mock-up of a Tips page with hexagon cards.
# Usage: python -I tools/ui-refresh/make_compare.py   (run from the repo root; needs Pillow)
import base64, io, html, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw
import make_ideas as M

R = 'docs/ui-refresh-preview/'; S = R + 'scenes/'

def tips_mock():
    W, H, Z = 540, 1170, M.Z
    im = Image.new('RGBA', (W * Z, H * Z), (255, 255, 255, 255))
    M.text(im, 'Tips', 270, 52, 30, (43, 43, 58))
    items = [('Link Method', 'Chain pictures into a story', '49.png', (0, 130, 140), False),
             ('Make a fun story', 'Silly pictures stick', '97.png', (214, 24, 90), False),
             ('The Major System', 'Turn numbers into pictures', '51.png', (240, 168, 30), False),
             ('Memory Palace', 'Walk a route you know', '48.png', (106, 28, 225), True),
             ('Use your senses', 'Smell, taste, sound, touch', '94.png', (60, 170, 90), True),
             ('Emotion', 'Feel it to keep it', '99.png', (232, 78, 78), True),
             ('Retrieval', 'Test yourself to remember', '59.png', (28, 168, 205), True)]
    y = 100
    for title, sub, pic, tone, premium in items:
        M.card(im, (20, y, 520, y + 124), 26)
        M.plate(im, 82, y + 62, 96, tone, pic)
        M.text_left = None
        d = ImageDraw.Draw(im)
        d.text((150 * Z, (y + 30) * Z), title, font=M.F('Montserrat-Bold.ttf', 21), fill=(43, 43, 58, 255))
        d.text((150 * Z, (y + 62) * Z), sub, font=M.F('Montserrat-Medium.ttf', 14), fill=(120, 120, 135, 255))
        label, fill = ('PREMIUM', (253, 191, 80, 255)) if premium else ('FREE', (60, 170, 90, 255))
        d.rounded_rectangle([150 * Z, (y + 88) * Z, (150 + (92 if premium else 60)) * Z, (y + 108) * Z], 10 * Z, fill=fill)
        M.text(im, label, 150 + (46 if premium else 30), y + 98, 10, (43, 43, 58) if premium else (255, 255, 255), 'Montserrat-Black.ttf')
        if premium:  # a small padlock drawn from shapes
            lx, ly = 478, y + 62
            d.rounded_rectangle([(lx - 14) * Z, (ly - 4) * Z, (lx + 14) * Z, (ly + 22) * Z], 6 * Z, fill=(190, 186, 210, 255))
            d.arc([(lx - 9) * Z, (ly - 20) * Z, (lx + 9) * Z, (ly + 2) * Z], 180, 360, fill=(190, 186, 210, 255), width=4 * Z)
        y += 140
    out = im.resize((W * 2, H * 2), Image.LANCZOS).convert('RGB')
    os.makedirs(R + 'ideas', exist_ok=True)
    out.save(R + 'ideas/tips-hexagon.png')

def enc(p, w=420, h=910):
    im = Image.open(p).convert('RGB'); im.thumbnail((w, h)); b = io.BytesIO(); im.save(b, 'JPEG', quality=84)
    return 'data:image/jpeg;base64,' + base64.b64encode(b.getvalue()).decode()

PAIRS = [
    ('Pairs, original', S + 'PairsScene.png', 'Focus Flash, new', R + 'focus-flash-play.png'),
    ('Boxes, original', S + 'BoxesScene.png', 'Focus Boxes, new', R + 'focus-boxes-ready.png'),
    ('Flash, original', S + 'Flash-presentation.png', 'Focus Chain, new', R + 'focus-chain-ready.png'),
    ('Levels, original', S + 'LevelsScene.png', 'Training hub, new', R + 'hub-phone.png'),
    ('Home, original (small touches only)', S + 'GameMenu.png', 'Hexagon hub, idea', R + 'ideas/hub-hexagon.png'),
]

def build():
    tips_mock()
    rows = ''.join('<div class="pair"><figure><img src="%s" alt="%s"><figcaption><b>FACIT</b>%s</figcaption></figure><figure><img src="%s" alt="%s"><figcaption><b class="n">NEW</b>%s</figcaption></figure></div>' % (enc(a), html.escape(an), html.escape(an), enc(b), html.escape(bn), html.escape(bn)) for an, a, bn, b in PAIRS)
    tips = '<figure class="solo"><img src="%s" alt="Tips mock-up"><figcaption><b class="n">IDEA</b>Tips with hexagon cards and a clear Free / Premium label. A mock-up, not in the app.</figcaption></figure>' % enc(R + 'ideas/tips-hexagon.png', 460, 1000)
    page = '''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Memotopia Compare</title><style>
body{background:#f7f5ff;color:#2b2b3a;font-family:Montserrat,Inter,system-ui,sans-serif;margin:0;padding:28px 16px 56px}main{max-width:1000px;margin:0 auto}
h1{font-size:1.8rem;margin:0 0 .4rem}h2{font-size:1.1rem;margin:2.2rem 0 .6rem}.lead,li{color:#55536b;line-height:1.55}.lead{max-width:64ch}
.pair{display:flex;gap:20px;margin:1.4rem 0}figure{margin:0;flex:1 1 0;min-width:0}.solo{max-width:360px}img{width:100%;height:auto;display:block;border-radius:20px;border:1px solid #e2dcf5;background:#fff}
figcaption{padding:.5rem .2rem;font-size:.88rem}b{display:inline-block;background:#2b2b3a;color:#fff;border-radius:999px;padding:.05rem .6rem;margin-right:.5rem;font-size:.75rem}b.n{background:#7b1fff}
ul{padding-left:1.2rem}</style></head><body><main><h1>Old next to new</h1>
<p class="lead">The old screens are the reference (facit). Nothing has been changed in the old Memory games. Left is the original, right is what I made.</p>
<h2>Where the new ones differ from the old</h2><ul>
<li><b class="n">Depth</b>The old screens have soft glow and deep shadow under the cards, and glossy isometric tiles. The new ones are flatter.</li>
<li><b class="n">Shape</b>The old ones are full of hexagons (levels, badges, icons). The new tiles are plain rounded squares.</li>
<li><b class="n">Pictures</b>The old ones show the real Memotopia pictures. The new tiles use simple white symbols.</li>
<li><b class="n">Same</b>Full-colour backgrounds, the white header card, Montserrat and the yellow pill buttons already match.</li></ul>
<p class="lead">So yes, it chafes a little. The way to fix it is to copy the old: add the glow and shadow, bring back the hexagon and use the pictures. I change nothing until you say so.</p>
'''+rows+'<h2>Tips page, draft</h2>'+tips+'</main></body></html>'
    open(R + 'compare.html', 'w', encoding='utf-8').write(page)
    print('ok')

if __name__ == '__main__':
    build()
