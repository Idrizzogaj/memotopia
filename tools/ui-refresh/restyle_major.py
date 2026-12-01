# Puts the newer Major System pictures (plain artwork on white, glossy shading) onto the same soft white card with
# the pale cyan glow that the original Memotopia pictures have, and flattens their shading a little.
# Usage: python -I restyle_major.py <Resources/MajorSystem folder> [--dry]
import glob, io, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance

folder = sys.argv[1]
dry = '--dry' in sys.argv
COLOURS = 6
files = sorted(glob.glob(os.path.join(folder, '[0-9][0-9].png')))
REL = 'fa01557'   # the released pictures are always the source, so the script can be run again with other settings
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
def original(path):
    data = subprocess.run(['git', 'show', REL + ':frontend/Assets/Resources/MajorSystem/' + os.path.basename(path)], capture_output=True, check=True, cwd=ROOT).stdout
    return Image.open(io.BytesIO(data)).convert('RGB')
src = {f: original(f) for f in files}
imgs = {f: np.array(src[f]).astype(int) for f in files}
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
    im = src[f]
    a = np.array(im).astype(int)
    mask = (a.min(axis=2) < 244)
    ys, xs = np.where(mask)
    if len(xs) == 0:
        continue
    art = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    m = Image.fromarray((np.array(art).astype(int).min(axis=2) < 244).astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1))
    # gentle flattening: fewer, cleaner colour areas like the flat original pictures
    # Simplicity first: the originals are flat shapes in about five colours with almost no inner lines.
    # Mostly white or very pale pictures (daisy, mummy, bowl) need their thin outline to stay readable on the white card.
    pad = Image.new('L', (art.width + 4, art.height + 4), 0)
    pad.paste(Image.fromarray(((np.array(art).astype(int).min(axis=2) < 244) * 255).astype(np.uint8)), (2, 2))
    ImageDraw.floodfill(pad, (0, 0), 128)                       # outside the picture
    pa = np.array(pad)
    light = (pa == 0).sum() / max(1, (pa != 128).sum()) > 0.12      # white that is enclosed by the picture itself
    ink = np.array(art.convert('L')).astype(int)[pa[2:-2, 2:-2] != 128]
    light = light or (len(ink) > 0 and ink.mean() > 190)          # very pale pictures too
    flat = art.filter(ImageFilter.MedianFilter(3 if light else 7))
    flat = flat.quantize(colors=10 if light else COLOURS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
    flat = ImageEnhance.Color(flat).enhance(1.08)
    box = (int(W * 0.60), int(H * 0.60))
    s = min(box[0] / flat.width, box[1] / flat.height)
    size = (max(1, int(flat.width * s)), max(1, int(flat.height * s)))
    flat = flat.resize(size, Image.LANCZOS); m = m.resize(size, Image.LANCZOS)
    out = card.copy()
    out.paste(flat, ((W - size[0]) // 2, (H - size[1]) // 2 + int(H * 0.005)), m)
    print(os.path.basename(f), 'light' if light else '')
    if not dry:
        out.save(f)
