# Centres every game icon (memory_* and focus_*) in its 512x512 square and gives all of them the same size,
# so tiles in the hub, the "Choose game" list and the statistics cards line up.
# Usage: python -I tools/ui-refresh/normalize_icons.py   (run from the repo root; needs Pillow)
import os
from PIL import Image

D = 'frontend/Assets/Resources/UiArt/'
FIT = 350     # longest side of the artwork, in a 512 square
SHADOW = 16   # soft shadow kept around the artwork

for name in sorted(os.listdir(D)):
    if not name.endswith('.png') or not (name.startswith('memory_') or name.startswith('focus_')):
        continue
    im = Image.open(D + name).convert('RGBA')
    box = im.split()[3].point(lambda v: 255 if v > 40 else 0).getbbox()
    w, h = box[2] - box[0], box[3] - box[1]
    scale = FIT / max(w, h)
    crop = im.crop((max(0, box[0] - SHADOW), max(0, box[1] - SHADOW), min(512, box[2] + SHADOW), min(512, box[3] + SHADOW)))
    crop = crop.resize((round(crop.width * scale), round(crop.height * scale)), Image.LANCZOS)
    out = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
    cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
    # place so that the artwork's centre lands on the middle of the square
    ox = round(256 - (cx - max(0, box[0] - SHADOW)) * scale)
    oy = round(256 - (cy - max(0, box[1] - SHADOW)) * scale)
    out.alpha_composite(crop, (max(0, ox), max(0, oy))) if ox >= 0 and oy >= 0 else out.paste(crop, (ox, oy), crop)
    out.save(D + name)
    print(name, (w, h), '->', round(w * scale), round(h * scale))
