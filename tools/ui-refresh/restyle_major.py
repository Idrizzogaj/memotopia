# Puts the newer Major System pictures (plain artwork on white, glossy shading) onto the same soft white card with
# the pale cyan glow that the original Memotopia pictures have, and flattens their shading a little.
# Usage: python -I restyle_major.py <Resources/MajorSystem folder> [--dry]
import glob, os, sys
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance

folder = sys.argv[1]
dry = '--dry' in sys.argv
files = sorted(glob.glob(os.path.join(folder, '[0-9][0-9].png')))
imgs = {f: np.array(Image.open(f).convert('RGB')).astype(int) for f in files}
def glow(a):
    return int(((a[:, :, 2] - a[:, :, 0] >= 5) & (a.min(axis=2) > 225)).sum())
carded = [f for f in files if glow(imgs[f]) > 8000]
new = [f for f in files if glow(imgs[f]) <= 8000]
print(len(carded), 'carded,', len(new), 'new')
H, W = imgs[files[0]].shape[:2]
stack = np.stack([imgs[f] for f in carded]).astype(np.uint8)
template = np.median(stack, axis=0).astype(np.uint8)
# the card's own border and glow are identical in every original; the middle is where the pictures differ
my, mx = int(H * 0.19), int(W * 0.19)
template[my:H - my, mx:W - mx] = 255
card = Image.fromarray(template, 'RGB')

for f in new:
    im = Image.open(f).convert('RGB')
    a = np.array(im).astype(int)
    mask = (a.min(axis=2) < 244)
    ys, xs = np.where(mask)
    if len(xs) == 0:
        continue
    art = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    m = Image.fromarray((np.array(art).astype(int).min(axis=2) < 244).astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1))
    # gentle flattening: fewer, cleaner colour areas like the flat original pictures
    flat = art.filter(ImageFilter.MedianFilter(3)).quantize(colors=40, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
    flat = Image.blend(art, flat, 0.55)
    flat = ImageEnhance.Color(flat).enhance(1.05)
    box = (int(W * 0.60), int(H * 0.60))
    s = min(box[0] / flat.width, box[1] / flat.height)
    size = (max(1, int(flat.width * s)), max(1, int(flat.height * s)))
    flat = flat.resize(size, Image.LANCZOS); m = m.resize(size, Image.LANCZOS)
    out = card.copy()
    out.paste(flat, ((W - size[0]) // 2, (H - size[1]) // 2 + int(H * 0.005)), m)
    print(os.path.basename(f))
    if not dry:
        out.save(f)
