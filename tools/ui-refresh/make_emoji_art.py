# Draws Memotopia's own emojis for the live room (10 images, 512x512, soft flat style like the crown and medal art).
# Usage: python -I tools/ui-refresh/make_emoji_art.py   (run from the repo root; needs Pillow)
import os, uuid, re, math, shutil
from PIL import Image, ImageDraw

D = 'frontend/Assets/Resources/UiArt/'
S = 4
N = 512

def canvas():
    im = Image.new('RGBA', (N * S, N * S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)

def k(pts): return [(x * S, y * S) for x, y in pts]
def box(x0, y0, x1, y1): return [x0 * S, y0 * S, x1 * S, y1 * S]
def ell(d, b, fill, edge=None, w=10):
    d.ellipse(box(*b), fill=fill, outline=edge, width=w * S if edge else 0)
def line(d, pts, fill, w, round_ends=True):
    d.line(k(pts), fill=fill, width=int(w * S), joint='curve')
    if round_ends:
        for x, y in (pts[0], pts[-1]):
            r = w / 2; d.ellipse(box(x - r, y - r, x + r, y + r), fill=fill)
def arc(d, b, a0, a1, fill, w):
    d.arc(box(*b), a0, a1, fill=fill, width=int(w * S))
def fin(im): return im.resize((N, N), Image.LANCZOS)

YEL, YEL_E = (255, 205, 60, 255), (214, 150, 20, 255)
INK = (70, 50, 60, 255)
RED, RED_E = (233, 68, 90, 255), (180, 40, 60, 255)
PINK, PINK_E = (255, 168, 192, 255), (214, 104, 140, 255)

def face_base():
    im, d = canvas(); ell(d, (28, 28, 484, 484), YEL, YEL_E, 12); return im, d

def laugh():
    im, d = face_base()
    arc(d, (110, 150, 220, 250), 200, 340, INK, 18); arc(d, (292, 150, 402, 250), 200, 340, INK, 18)
    d.pieslice(box(120, 220, 392, 440), 0, 180, fill=(120, 40, 60, 255))
    d.pieslice(box(190, 330, 322, 440), 0, 180, fill=(240, 110, 120, 255))
    d.rectangle(box(150, 262, 362, 296), fill=(255, 255, 255, 255))
    return fin(im)

def wow():
    im, d = face_base()
    for cx in (176, 336):
        ell(d, (cx - 46, 150, cx + 46, 262), (255, 255, 255, 255), INK, 8)
        ell(d, (cx - 20, 190, cx + 20, 240), INK)
    line(d, [(120, 120), (190, 96)], INK, 14); line(d, [(392, 120), (322, 96)], INK, 14)
    ell(d, (216, 310, 296, 420), (120, 40, 60, 255), INK, 8)
    return fin(im)

def heart():
    im, d = canvas()
    ell(d, (50, 70, 270, 290), RED); ell(d, (242, 70, 462, 290), RED)
    d.polygon(k([(60, 215), (452, 215), (256, 462)]), fill=RED)
    d.ellipse(box(50, 70, 270, 290), outline=RED_E, width=0)
    ell(d, (92, 112, 150, 170), (255, 170, 185, 255))
    return fin(im)

def bulb():
    im, d = canvas()
    for a in range(-60, 61, 30):
        x0 = 256 + 152 * math.sin(math.radians(a)); y0 = 190 - 152 * math.cos(math.radians(a))
        x1 = 256 + 190 * math.sin(math.radians(a)); y1 = 190 - 190 * math.cos(math.radians(a))
        line(d, [(x0, y0), (x1, y1)], (255, 190, 40, 255), 14)
    ell(d, (126, 60, 386, 320), YEL, YEL_E, 12)
    d.polygon(k([(190, 290), (322, 290), (300, 360), (212, 360)]), fill=YEL, outline=YEL_E)
    d.rounded_rectangle(box(196, 352, 316, 392), 12 * S, fill=(190, 195, 215, 255), outline=(130, 135, 165, 255), width=8 * S)
    d.rounded_rectangle(box(210, 392, 302, 430), 12 * S, fill=(160, 165, 190, 255), outline=(130, 135, 165, 255), width=8 * S)
    line(d, [(210, 210), (256, 262), (302, 210)], YEL_E, 10)
    ell(d, (160, 90, 200, 150), (255, 240, 170, 255))
    return fin(im)

def thumb():
    im, d = canvas()
    CUFF, CUFF_E = (96, 120, 214, 255), (60, 80, 160, 255)
    SKIN, SKIN_E = (255, 205, 60, 255), YEL_E
    d.rounded_rectangle(box(40, 230, 130, 460), 18 * S, fill=CUFF, outline=CUFF_E, width=8 * S)
    d.rounded_rectangle(box(130, 250, 440, 460), 40 * S, fill=SKIN, outline=SKIN_E, width=10 * S)
    d.rounded_rectangle(box(150, 80, 240, 270), 42 * S, fill=SKIN, outline=SKIN_E, width=10 * S)
    d.polygon(k([(150, 230), (260, 250), (250, 290), (150, 280)]), fill=SKIN)
    for y in (300, 352, 404):
        line(d, [(250, y), (420, y)], SKIN_E, 8)
    return fin(im)

def brain(face=False, sparks=False):
    im, d = canvas()
    for b in [(60, 170, 270, 380), (242, 170, 452, 380), (80, 90, 290, 280), (222, 90, 432, 280), (110, 250, 400, 440)]:
        ell(d, b, PINK, PINK_E, 10)
    for b in [(60, 170, 270, 380), (242, 170, 452, 380), (80, 90, 290, 280), (222, 90, 432, 280), (110, 250, 400, 440)]:
        ell(d, tuple(v + (6 if i < 2 else -6) for i, v in enumerate(b)), PINK)
    line(d, [(256, 96), (256, 250)], PINK_E, 8)
    arc(d, (120, 140, 230, 230), 190, 330, PINK_E, 8); arc(d, (282, 140, 392, 230), 210, 350, PINK_E, 8)
    arc(d, (120, 270, 230, 350), 20, 160, PINK_E, 8); arc(d, (282, 270, 392, 350), 20, 160, PINK_E, 8)
    if face:
        ell(d, (190, 280, 214, 312), INK); ell(d, (298, 280, 322, 312), INK)
        arc(d, (206, 300, 306, 372), 20, 160, INK, 10)
    if sparks:
        for cx, cy, r in [(60, 70, 46), (460, 120, 36), (440, 400, 30)]:
            d.polygon(k([(cx, cy - r), (cx + r * .28, cy - r * .28), (cx + r, cy), (cx + r * .28, cy + r * .28), (cx, cy + r),
                         (cx - r * .28, cy + r * .28), (cx - r, cy), (cx - r * .28, cy - r * .28)]), fill=(255, 205, 40, 255), outline=YEL_E)
    return fin(im)

def elephant():
    im, d = canvas()
    G, GE = (172, 180, 214, 255), (110, 120, 168, 255)
    ell(d, (20, 120, 220, 360), G, GE, 10); ell(d, (292, 120, 492, 360), G, GE, 10)
    ell(d, (50, 170, 190, 320), (236, 200, 224, 255)); ell(d, (322, 170, 462, 320), (236, 200, 224, 255))
    ell(d, (116, 50, 396, 360), G, GE, 12)
    line(d, [(256, 250), (256, 380), (232, 450), (180, 462)], G, 74)
    line(d, [(256, 250), (256, 380), (232, 450), (180, 462)], GE, 0.1)
    ell(d, (176, 178, 210, 222), INK); ell(d, (302, 178, 336, 222), INK)
    ell(d, (184, 184, 194, 196), (255, 255, 255, 255)); ell(d, (310, 184, 320, 196), (255, 255, 255, 255))
    return fin(im)

def reuse(src, name):
    im = Image.open(D + src).convert('RGBA'); bb = im.getbbox(); im = im.crop(bb)
    side = max(im.size); out = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    scale = 440 / side; im = im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS)
    out.paste(im, ((N - im.width) // 2, (N - im.height) // 2), im); return out

def meta(name):
    text = open(D + 'streak_flame.png.meta', encoding='utf-8').read()
    text = re.sub(r'guid: [0-9a-f]{32}', 'guid: ' + uuid.uuid4().hex, text, count=1)
    open(D + name + '.meta', 'w', encoding='utf-8', newline='\n').write(text)

ART = [('emoji_brain_smile', lambda: brain(face=True)), ('emoji_brain_spark', lambda: brain(sparks=True)), ('emoji_elephant', elephant),
       ('emoji_bulb', bulb), ('emoji_flame', lambda: reuse('streak_flame.png', 'f')), ('emoji_crown', lambda: reuse('rank_crown.png', 'c')),
       ('emoji_thumb', thumb), ('emoji_heart', heart), ('emoji_laugh', laugh), ('emoji_wow', wow)]
sheet = Image.new('RGBA', (5 * 200, 2 * 200), (245, 242, 252, 255))
for i, (name, make) in enumerate(ART):
    im = make(); im.save(D + name + '.png')
    if not os.path.exists(D + name + '.png.meta'): meta(name + '.png')
    t = im.resize((180, 180), Image.LANCZOS); sheet.paste(t, ((i % 5) * 200 + 10, (i // 5) * 200 + 10), t)
    print(name)
sheet.save(os.environ.get('EMOJI_SHEET', 'emoji_sheet.png'))
