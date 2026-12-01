# Moves the newer badges (thick coloured hexagon frame, pale fill) onto the thin white plate of the original Memotopia badges,
# so every badge shares one look. Works in place on Resources/Achievements/Extra/*.png.  Usage: python -I restyle_badges.py <Extra folder> [--dry]
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

folder = sys.argv[1]
dry = '--dry' in sys.argv
ref = Image.open(os.path.join(folder, 'athlete-one-heart-chain.png')).convert('RGBA')
W, H = ref.size
a = np.array(ref)[:, :, 3]
ys, xs = np.where(a > 235)
# the old plate: bounding box of the (nearly) opaque white hexagon
OUT = (W // 2, H // 2)      # new badges are drawn 512 px; 1024 px output keeps them sharp
PLATE = tuple(int(v) // 2 for v in (xs.min(), ys.min(), xs.max(), ys.max()))

def hexagon(cx, cy, half_w, half_h):
    return [(cx, cy - half_h), (cx + half_w, cy - half_h / 2), (cx + half_w, cy + half_h / 2), (cx, cy + half_h), (cx - half_w, cy + half_h / 2), (cx - half_w, cy - half_h / 2)]

def poly_mask(size, pts):
    m = Image.new('L', size, 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return m

def plate(size):
    px0, py0, px1, py1 = PLATE
    cx, cy = (px0 + px1) / 2, (py0 + py1) / 2
    pts = hexagon(cx, cy, (px1 - px0) / 2, (py1 - py0) / 2)
    m = poly_mask(size, pts)
    sh = Image.new('RGBA', size, (140, 120, 220, 0))
    sh.putalpha(m.point(lambda v: v * 40 // 255).filter(ImageFilter.GaussianBlur(size[0] // 90)))
    out = Image.new('RGBA', size, (0, 0, 0, 0))
    out.alpha_composite(sh, (0, size[0] // 150))
    white = Image.new('RGBA', size, (255, 255, 255, 255)); white.putalpha(m)
    out.alpha_composite(white)
    return out, (cx, cy, (px1 - px0) / 2, (py1 - py0) / 2)

for path in sorted(glob.glob(os.path.join(folder, '*.png'))):
    im = Image.open(path).convert('RGBA')
    arr = np.array(im)
    alpha = arr[:, :, 3]
    ys, xs = np.where(alpha > 200)
    if len(xs) == 0:
        continue
    x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
    if (x1 - x0) < 0.70 * im.width:
        continue                      # already on the thin plate (or a loose picture)
    cy = (y0 + y1) // 2
    border = tuple(arr[cy, x0 + 2, :3])
    t = 0
    while x0 + t < x1 and np.abs(arr[cy, x0 + t, :3].astype(int) - np.array(border)).sum() < 40:
        t += 1
    half_w = (x1 - x0) / 2
    cx_, cy_ = (x0 + x1) / 2, (y0 + y1) / 2
    k = (half_w - t - 2) / half_w
    inner = hexagon(cx_, cy_, half_w * k, (y1 - y0) / 2 * k)
    inner_mask = np.array(poly_mask(im.size, inner)) > 0
    # fill colour: the pale colour just inside the ring
    fill = arr[cy, x0 + t + 6, :3].astype(int)
    near_fill = np.abs(arr[:, :, :3].astype(int) - fill).sum(axis=2) < 24
    keep = inner_mask & ~near_fill & (alpha > 0)
    art = arr.copy(); art[:, :, 3] = np.where(keep, alpha, 0)
    art_im = Image.fromarray(art, 'RGBA').crop((int(cx_ - half_w * k), int(y0 + (y1 - y0) / 2 * (1 - k)), int(cx_ + half_w * k), int(y1 - (y1 - y0) / 2 * (1 - k))))
    base, (pcx, pcy, phw, phh) = plate(OUT)
    scale = (phw * 2 * 1.0) / art_im.width      # art fills most of the plate, like the original badges
    art_im = art_im.resize((int(art_im.width * scale), int(art_im.height * scale)), Image.LANCZOS)
    base.alpha_composite(art_im, (int(pcx - art_im.width / 2), int(pcy - art_im.height / 2)))
    print(os.path.basename(path), 'ring', t, 'fill', tuple(fill))
    if not dry:
        base.save(path)
