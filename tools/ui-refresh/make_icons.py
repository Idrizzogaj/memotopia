# Draws the soft, rounded game icons used by the refreshed Memotopia hub (white shapes + one accent colour).
# Usage: python -I make_icons.py <output folder>      (needs Pillow; run from anywhere)
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

S = 4            # supersampling
N = 512          # final size
W = N * S
HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(HERE, '..', '..', 'frontend', 'Assets', 'Resources', 'Fonts', 'Montserrat', 'Montserrat-Black.ttf')
LOGO = os.path.join(HERE, '..', '..', 'frontend', 'Assets', 'Resources', 'GamesResources', 'Loading', 'Untitled-3-01.png')
WHITE = (255, 255, 255, 255)

def canvas():
    return Image.new('RGBA', (W, W), (0, 0, 0, 0))

def px(v):
    return int(v * W / 512)

def shadow(img, dy=10, blur=14, alpha=70, color=(0, 0, 0)):
    a = img.split()[3].point(lambda v: v * alpha // 255)
    sh = Image.new('RGBA', img.size, color + (0,))
    sh.putalpha(a)
    sh = sh.filter(ImageFilter.GaussianBlur(px(blur)))
    out = Image.new('RGBA', img.size, (0, 0, 0, 0))
    out.alpha_composite(sh, (0, px(dy)))
    out.alpha_composite(img)
    return out

def finish(img, name, outdir):
    img = shadow(img)
    img = img.resize((N, N), Image.LANCZOS)
    img.save(os.path.join(outdir, name + '.png'))

def rr(d, box, r, fill, outline=None, width=0):
    d.rounded_rectangle([px(box[0]), px(box[1]), px(box[2]), px(box[3])], px(r), fill=fill, outline=outline, width=px(width) if width else 0)

def circle(d, cx, cy, r, fill, outline=None, width=0):
    d.ellipse([px(cx - r), px(cy - r), px(cx + r), px(cy + r)], fill=fill, outline=outline, width=px(width) if width else 0)

def line(d, pts, width, fill, round_ends=True):
    p = [(px(x), px(y)) for x, y in pts]
    d.line(p, fill=fill, width=px(width), joint='curve')
    if round_ends:
        r = px(width) / 2
        for x, y in (p[0], p[-1]):
            d.ellipse([x - r, y - r, x + r, y + r], fill=fill)

def font(size):
    return ImageFont.truetype(FONT, px(size))

def text(d, s, cx, cy, size, fill):
    f = font(size)
    b = d.textbbox((0, 0), s, font=f)
    d.text((px(cx) - (b[0] + b[2]) / 2, px(cy) - (b[1] + b[3]) / 2), s, font=f, fill=fill)

# ---------- Memory ----------
def pairs(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (12, 160, 238, 426), 56, WHITE)
    rr(d, (274, 160, 500, 426), 56, WHITE)
    # cat silhouette (left card)
    cx, cy = 125, 308
    circle(d, cx, cy, 66, accent)
    d.polygon([(px(cx - 64), px(cy - 30)), (px(cx - 56), px(cy - 104)), (px(cx - 8), px(cy - 58))], fill=accent)
    d.polygon([(px(cx + 64), px(cy - 30)), (px(cx + 56), px(cy - 104)), (px(cx + 8), px(cy - 58))], fill=accent)
    # fish silhouette (right card)
    fx, fy = 380, 300
    d.ellipse([px(fx - 74), px(fy - 44), px(fx + 48), px(fy + 44)], fill=accent)
    d.polygon([(px(fx + 30), px(fy)), (px(fx + 88), px(fy - 52)), (px(fx + 88), px(fy + 52))], fill=accent)
    circle(d, fx - 38, fy - 10, 9, WHITE)
    # link between them
    line(d, [(125, 162), (150, 112), (226, 90)], 16, WHITE)
    line(d, [(387, 162), (362, 112), (286, 90)], 16, WHITE)
    pk = (255, 110, 150, 255)
    circle(d, 238, 70, 28, pk); circle(d, 274, 70, 28, pk)
    d.polygon([(px(212), px(84)), (px(300), px(84)), (px(256), px(132))], fill=pk)
    return im

def boxes(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    def crate(x, y, w, h):
        rr(d, (x, y, x + w, y + h), 26, WHITE)
        rr(d, (x + 16, y + 16, x + w - 16, y + h - 16), 14, None, accent, 8)
        line(d, [(x + 22, y + h / 2), (x + w - 22, y + h / 2)], 8, accent)
    crate(28, 290, 220, 170)
    crate(264, 290, 220, 170)
    crate(146, 84, 220, 190)
    return im

def flash(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    pts = [(300, 40), (150, 270), (244, 270), (196, 472), (372, 216), (278, 216), (338, 40)]
    p = [(px(x), px(y)) for x, y in pts]
    d.polygon(p, fill=WHITE)
    d.line(p + [p[0]], fill=WHITE, width=px(26), joint='curve')
    for x, y in p:
        d.ellipse([x - px(13), y - px(13), x + px(13), y + px(13)], fill=WHITE)
    for sx, sy, r in ((98, 120, 16), (420, 330, 12), (410, 110, 10)):
        d.polygon([(px(sx), px(sy - r * 1.6)), (px(sx + r * .5), px(sy - r * .5)), (px(sx + r * 1.6), px(sy)), (px(sx + r * .5), px(sy + r * .5)), (px(sx), px(sy + r * 1.6)), (px(sx - r * .5), px(sy + r * .5)), (px(sx - r * 1.6), px(sy)), (px(sx - r * .5), px(sy - r * .5))], fill=WHITE)
    return im

def chain(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    n = 6
    pts = []
    for i in range(n):
        t = i / (n - 1)
        x = 84 + t * 344
        y = 430 - t * 348 + math.sin(t * math.pi * 2) * 46
        pts.append((x, y))
    for i, (x, y) in enumerate(pts):
        if i < n - 1:
            nx, ny = pts[i + 1]
        else:
            nx, ny = x + (x - pts[i - 1][0]), y + (y - pts[i - 1][1])
        ang = math.degrees(math.atan2(ny - y, nx - x))
        link = Image.new('RGBA', (W, W), (0, 0, 0, 0)); ld = ImageDraw.Draw(link)
        if i % 2 == 0:
            ld.rounded_rectangle([px(x - 66), px(y - 42), px(x + 66), px(y + 42)], px(42), outline=WHITE, width=px(24))
        else:
            ld.rounded_rectangle([px(x - 46), px(y - 24), px(x + 46), px(y + 24)], px(24), fill=WHITE)
        link = link.rotate(-ang, center=(px(x), px(y)), resample=Image.BICUBIC)
        im.alpha_composite(link)
    return im

def says(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    logo = Image.open(LOGO).convert('RGBA')
    bb = logo.getbbox(); logo = logo.crop(bb)
    w = px(330); h = int(w * logo.height / logo.width)
    a = logo.split()[3]
    white = Image.new('RGBA', logo.size, WHITE); white.putalpha(a)
    white = white.resize((w, h), Image.LANCZOS)
    im.alpha_composite(white, (px(150), px(256) - h // 2 + px(70)))
    # speech bubble beside the trunk
    rr(d, (24, 80, 250, 210), 50, WHITE)
    d.polygon([(px(150), px(206)), (px(124), px(262)), (px(194), px(206))], fill=WHITE)
    for k in range(3):
        circle(d, 84 + k * 44, 146, 13, accent)
    return im

# ---------- Focus ----------
def math_icon(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    for s, cx, cy, sz in (('+', 150, 160, 190), ('−', 366, 160, 190), ('×', 150, 366, 190), ('÷', 366, 366, 190)):
        circle(d, cx, cy, 96, WHITE)
        text(d, s, cx, cy - 6, sz * .72, accent)
    return im

def focus_boxes(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (50, 80, 462, 432), 64, WHITE)
    rr(d, (84, 114, 428, 398), 44, accent)
    # trail and ball
    for i, (x, y, r, a) in enumerate(((156, 336, 12, 90), (196, 296, 17, 140), (240, 250, 23, 200))):
        circle(d, x, y, r, (255, 255, 255, a))
    circle(d, 312, 190, 52, WHITE)
    return im

def focus_flash(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    # different sizes, deliberately not in number order: 3, 1, 2
    for num, cx, cy, r in (('3', 100, 336, 68), ('1', 262, 188, 96), ('2', 410, 330, 80)):
        circle(d, cx, cy, r, WHITE)
        circle(d, cx, cy, r - 20, accent)
        text(d, num, cx, cy + 2, r * 1.12, WHITE)
    return im

def focus_chain(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    pts = [(98, 380), (214, 214), (336, 330), (418, 120)]
    line(d, pts, 18, (255, 255, 255, 190))
    for k, (x, y) in enumerate(pts):
        circle(d, x, y, 62, WHITE)
        circle(d, x, y, 46, accent if k % 2 == 0 else (255, 255, 255, 255))
        text(d, str(k + 1), x, y + 2, 66, WHITE if k % 2 == 0 else accent)
    return im

def help_icon(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    circle(d, 256, 256, 210, WHITE)
    text(d, '?', 256, 262, 330, accent)
    return im

ICONS = {
    # name: (drawer, accent)
    'memory_pairs': (pairs, (28, 168, 205, 255)),
    'memory_boxes': (boxes, (214, 24, 90, 255)),
    'memory_flash': (flash, (240, 168, 30, 255)),
    'memory_chain': (chain, (0, 130, 140, 255)),
    'memory_says': (says, (106, 28, 225, 255)),
    'focus_math': (math_icon, (232, 78, 78, 255)),
    'focus_boxes': (focus_boxes, (240, 138, 40, 255)),
    'focus_flash': (focus_flash, (60, 170, 90, 255)),
    'focus_chain': (focus_chain, (60, 110, 225, 255)),
    'help': (help_icon, (106, 28, 225, 255)),
}

if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, (fn, acc) in ICONS.items():
        finish(fn(acc), name, out)
        print(name)
