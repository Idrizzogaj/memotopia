# Draws the crown (1st place) and the round medal (2nd/3rd, tinted in code) for the global score list.
# Usage: python -I tools/ui-refresh/make_rank_art.py   (run from the repo root; needs Pillow)
import os, uuid, re
from PIL import Image, ImageDraw

D = 'frontend/Assets/Resources/UiArt/'
S = 4   # draw at 4x, then shrink for smooth edges

def crown():
    im = Image.new('RGBA', (512 * S, 512 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    gold, edge, shine = (255, 196, 40, 255), (214, 140, 18, 255), (255, 226, 120, 255)
    k = lambda pts: [(x * S, y * S) for x, y in pts]
    body = [(60, 400), (30, 150), (150, 270), (256, 90), (362, 270), (482, 150), (452, 400)]
    d.polygon(k(body), fill=gold, outline=edge)
    d.line(k(body + [body[0]]), fill=edge, width=10 * S, joint='curve')
    d.rounded_rectangle([x * S for x in (50, 400, 462, 462)], 26 * S, fill=gold, outline=edge, width=10 * S)
    d.rounded_rectangle([x * S for x in (80, 412, 432, 428)], 8 * S, fill=shine)
    for cx, cy, r, c in [(30, 140, 30, (233, 68, 90, 255)), (256, 80, 34, (60, 150, 235, 255)), (482, 140, 30, (233, 68, 90, 255))]:
        d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], fill=c, outline=edge, width=8 * S)
    return im.resize((512, 512), Image.LANCZOS)

def medal():
    im = Image.new('RGBA', (512 * S, 512 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([20 * S, 20 * S, 492 * S, 492 * S], fill=(255, 255, 255, 255))
    d.ellipse([62 * S, 62 * S, 450 * S, 450 * S], fill=(255, 255, 255, 150), outline=(255, 255, 255, 255), width=14 * S)
    # a slightly darker rim so the white disc reads once it is tinted
    d.ellipse([20 * S, 20 * S, 492 * S, 492 * S], outline=(0, 0, 0, 40), width=10 * S)
    return im.resize((512, 512), Image.LANCZOS)

def meta(name):
    src = D + 'streak_flame.png.meta'
    text = open(src, encoding='utf-8').read()
    text = re.sub(r'guid: [0-9a-f]{32}', 'guid: ' + uuid.uuid4().hex, text, count=1)
    open(D + name + '.meta', 'w', encoding='utf-8', newline='\n').write(text)

for name, make in (('rank_crown.png', crown), ('rank_medal.png', medal)):
    make().save(D + name)
    if not os.path.exists(D + name + '.meta'):
        meta(name)
    print(name)
