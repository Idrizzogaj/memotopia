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
    rr(d, (12, 140, 216, 400), 56, WHITE)
    rr(d, (296, 140, 500, 400), 56, WHITE)
    # cat silhouette (left card)
    cx, cy = 114, 288
    circle(d, cx, cy, 66, accent)
    d.polygon([(px(cx - 64), px(cy - 30)), (px(cx - 56), px(cy - 104)), (px(cx - 8), px(cy - 58))], fill=accent)
    d.polygon([(px(cx + 64), px(cy - 30)), (px(cx + 56), px(cy - 104)), (px(cx + 8), px(cy - 58))], fill=accent)
    # fish silhouette (right card)
    fx, fy = 391, 280
    d.ellipse([px(fx - 74), px(fy - 44), px(fx + 48), px(fy + 44)], fill=accent)
    d.polygon([(px(fx + 30), px(fy)), (px(fx + 88), px(fy - 52)), (px(fx + 88), px(fy + 52))], fill=accent)
    circle(d, fx - 38, fy - 10, 9, WHITE)
    # one heart between them is the whole connection
    pk = (255, 110, 150, 255)
    circle(d, 240, 262, 21, pk); circle(d, 272, 262, 21, pk)
    d.polygon([(px(220), px(272)), (px(292), px(272)), (px(256), px(314))], fill=pk)
    return im

def boxes(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    def crate(x, y, w, h):
        rr(d, (x, y, x + w, y + h), 34, WHITE)
        rr(d, (x + w * 0.28, y + h * 0.42, x + w * 0.72, y + h * 0.58), 8, accent)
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
    return im

def chain(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    n = 5
    pts = []
    for i in range(n):
        t = i / (n - 1)
        x = 88 + t * 336
        y = 424 - t * 338 + math.sin(t * math.pi * 2) * 40
        pts.append((x, y))
    for i, (x, y) in enumerate(pts):
        nx, ny = (pts[i + 1] if i < n - 1 else (x + (x - pts[i - 1][0]), y + (y - pts[i - 1][1])))
        ang = math.degrees(math.atan2(ny - y, nx - x))
        link = Image.new('RGBA', (W, W), (0, 0, 0, 0)); ld = ImageDraw.Draw(link)
        if i % 2 == 0:
            ld.rounded_rectangle([px(x - 70), px(y - 46), px(x + 70), px(y + 46)], px(46), outline=WHITE, width=px(28))
        else:
            ld.rounded_rectangle([px(x - 50), px(y - 26), px(x + 50), px(y + 26)], px(26), fill=WHITE)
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
    # the four signs are drawn as shapes (not text) so they sit exactly in the middle of their circles
    im = canvas(); d = ImageDraw.Draw(im)
    def bar(cx, cy, w, h, ang=0):
        layer = Image.new('RGBA', (W, W), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
        ld.rounded_rectangle([px(cx - w / 2), px(cy - h / 2), px(cx + w / 2), px(cy + h / 2)], px(h / 2), fill=accent)
        im.alpha_composite(layer.rotate(ang, center=(px(cx), px(cy)), resample=Image.BICUBIC))
    for kind, cx, cy in (('+', 150, 160), ('-', 366, 160), ('x', 150, 366), ('/', 366, 366)):
        circle(d, cx, cy, 96, WHITE)
        if kind == '+':
            bar(cx, cy, 78, 20); bar(cx, cy, 78, 20, 90)
        elif kind == '-':
            bar(cx, cy, 78, 20)
        elif kind == 'x':
            bar(cx, cy, 82, 20, 45); bar(cx, cy, 82, 20, -45)
        else:
            bar(cx, cy, 78, 20); circle(d, cx, cy - 34, 12, accent); circle(d, cx, cy + 34, 12, accent)
    return im

def focus_boxes(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (50, 80, 462, 432), 64, WHITE)
    rr(d, (84, 114, 428, 398), 44, accent)
    circle(d, 300, 220, 52, WHITE)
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
    # rounded squares, like the number tiles of the Focus Chain game
    im = canvas(); d = ImageDraw.Draw(im)
    pts = [(110, 372), (256, 176), (402, 332)]
    line(d, pts, 20, (255, 255, 255, 200))
    for k, (x, y) in enumerate(pts):
        h = 76
        rr(d, (x - h, y - h, x + h, y + h), 36, WHITE)
        h2 = 54
        rr(d, (x - h2, y - h2, x + h2, y + h2), 22, accent if k % 2 == 0 else (255, 255, 255, 255))
        text(d, str(k + 1), x, y + 2, 80, WHITE if k % 2 == 0 else accent)
    return im

def help_icon(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    circle(d, 256, 256, 210, WHITE)
    text(d, '?', 256, 262, 330, accent)
    return im

# ---------- Settings ----------
def set_pictures(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (50, 90, 462, 422), 64, WHITE)
    circle(d, 340, 196, 38, accent)
    d.polygon([(px(92), px(372)), (px(210), px(210)), (px(300), px(372))], fill=accent)
    d.polygon([(px(250), px(372)), (px(342), px(268)), (px(420), px(372))], fill=accent)
    return im

def set_words(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (50, 90, 462, 422), 64, WHITE)
    text(d, 'Aa', 256, 262, 190, accent)
    return im

def set_numbers(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (50, 90, 462, 422), 64, WHITE)
    text(d, '123', 256, 262, 170, accent)
    return im

def set_mix(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (70, 70, 442, 442), 84, WHITE)
    for x, y in ((170, 170), (342, 170), (256, 256), (170, 342), (342, 342)):
        circle(d, x, y, 29, accent)
    return im

def set_deck(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (118, 52, 394, 460), 56, WHITE)
    circle(d, 226, 232, 36, accent); circle(d, 286, 232, 36, accent)
    d.polygon([(px(194), px(250)), (px(318), px(250)), (px(256), px(326))], fill=accent)
    return im

def set_practice(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    rr(d, (222, 36, 290, 100), 20, WHITE)
    circle(d, 256, 288, 188, WHITE)
    line(d, [(256, 288), (256, 176)], 30, accent)
    line(d, [(256, 288), (334, 332)], 30, accent)
    return im

def set_lock(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    d.arc([px(150), px(46), px(362), px(300)], 180, 360, fill=WHITE, width=px(46))
    d.rectangle([px(150), px(173), px(196), px(240)], fill=WHITE); d.rectangle([px(316), px(173), px(362), px(240)], fill=WHITE)
    rr(d, (110, 220, 402, 456), 56, WHITE)
    circle(d, 256, 318, 30, accent); rr(d, (240, 330, 272, 396), 14, accent)
    return im

def flame(accent):
    im = canvas(); d = ImageDraw.Draw(im)
    def drop(cx, cy, r, tip, fill):
        circle(d, cx, cy, r, fill)
        # a tip that leans a little to the right, joined to the circle by two curved sides
        import math as m
        left = (cx - r * 0.93, cy - r * 0.36); right = (cx + r * 0.93, cy - r * 0.36)
        pts = [left]
        for t in range(1, 10):
            u = t / 10.0
            pts.append((left[0] + (tip[0] - left[0]) * u + 10 * m.sin(m.pi * u) * -1, left[1] + (tip[1] - left[1]) * u))
        pts.append(tip)
        for t in range(9, 0, -1):
            u = t / 10.0
            pts.append((right[0] + (tip[0] - right[0]) * u + 22 * m.sin(m.pi * u), right[1] + (tip[1] - right[1]) * u))
        pts.append(right)
        d.polygon([(px(x), px(y)) for x, y in pts], fill=fill)
    drop(256, 330, 150, (292, 36), (255, 138, 36, 255))
    drop(256, 372, 78, (276, 214), (255, 214, 64, 255))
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
    'set_pictures': (set_pictures, (28, 168, 205, 255)),
    'set_words': (set_words, (214, 24, 90, 255)),
    'set_numbers': (set_numbers, (240, 138, 40, 255)),
    'set_mix': (set_mix, (60, 170, 90, 255)),
    'set_deck': (set_deck, (190, 25, 55, 255)),
    'set_practice': (set_practice, (106, 28, 225, 255)),
    'set_lock': (set_lock, (150, 150, 165, 255)),
    'streak_flame': (flame, (255, 138, 36, 255)),
}

if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, (fn, acc) in ICONS.items():
        finish(fn(acc), name, out)
        print(name)
