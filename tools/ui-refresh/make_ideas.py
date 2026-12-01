# Mock-ups (not app screenshots) for the "make it Memotopia" ideas: hexagon plates with Major System pictures, and a Coach tip card on Home.
import math, os
from PIL import Image, ImageDraw, ImageFilter, ImageFont
REPO = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
MS = os.path.join(REPO, 'frontend/Assets/Resources/MajorSystem/')
FONTS = os.path.join(REPO, 'frontend/Assets/Resources/Fonts/Montserrat/')
OUT = os.path.join(REPO, 'docs/ui-refresh-preview/ideas/')
Z = 3
def F(name, size): return ImageFont.truetype(FONTS + name, size * Z)
def hexagon(cx, cy, h):
    r = h / 2
    return [(cx + r * math.cos(math.radians(a)) , cy + r * math.sin(math.radians(a))) for a in range(-90, 270, 60)]
def card(im, box, radius=26):
    x0, y0, x1, y1 = [v * Z for v in box]
    sh = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(sh)
    d.rounded_rectangle([x0, y0 + 5 * Z, x1, y1 + 5 * Z], radius * Z, fill=(90, 40, 170, 60))
    sh = sh.filter(ImageFilter.GaussianBlur(9 * Z)); im.alpha_composite(sh)
    d = ImageDraw.Draw(im); d.rounded_rectangle([x0, y0, x1, y1], radius * Z, fill=(255, 255, 255, 255), outline=(226, 220, 245, 255), width=Z)
def plate(im, cx, cy, h, tone, picture):
    # white hexagon, the picture cut to the hexagon, a coloured edge
    pts = [(x * Z, y * Z) for x, y in hexagon(cx, cy, h)]
    mask = Image.new('L', im.size, 0); ImageDraw.Draw(mask).polygon(pts, fill=255)
    layer = Image.new('RGBA', im.size, (255, 255, 255, 255))
    p = Image.open(MS + picture).convert('RGBA'); s = int(h * 1.24 * Z); p = p.resize((s, int(s * p.height / p.width)), Image.LANCZOS)
    layer.alpha_composite(p, (int(cx * Z - p.width / 2), int(cy * Z - p.height / 2)))
    im.paste(layer, (0, 0), mask)
    ImageDraw.Draw(im).line(pts + [pts[0]], fill=tone + (255,), width=5 * Z, joint='curve')
def text(im, s, cx, cy, size, fill, font='Montserrat-Bold.ttf'):
    d = ImageDraw.Draw(im); f = F(font, size); b = d.textbbox((0, 0), s, font=f)
    d.text((cx * Z - (b[0] + b[2]) / 2, cy * Z - (b[1] + b[3]) / 2), s, font=f, fill=fill)
def pill(im, y, label, tone):
    d = ImageDraw.Draw(im); d.rounded_rectangle([20 * Z, y * Z, 520 * Z, (y + 22) * Z], 11 * Z, fill=tone + (255,)); text(im, label, 270, y + 11, 13, (255, 255, 255), 'Montserrat-Black.ttf')
def hub():
    W, H = 540, 1170
    im = Image.new('RGBA', (W * Z, H * Z), (255, 255, 255, 255))
    mem = [('PAIRS', (28, 168, 205), '17.png'), ('BOXES', (214, 24, 90), '48.png'), ('FLASH', (240, 168, 30), '51.png'), ('CHAIN', (0, 130, 140), '62.png'), ('SAYS', (106, 28, 225), '95.png')]
    foc = [('MATH', (232, 78, 78), '63.png'), ('BOXES', (240, 138, 40), '75.png'), ('FLASH', (60, 170, 90), '13.png'), ('CHAIN', (60, 110, 225), '45.png')]
    def grid(items, y0):
        for i, (name, tone, pic) in enumerate(items):
            row, col = divmod(i, 2)
            x = 20 + col * 260 if not (len(items) % 2 and row == len(items) // 2) else 140
            y = y0 + row * 190
            card(im, (x, y, x + 240, y + 172))
            plate(im, x + 120, y + 70, 112, tone, pic)
            text(im, name, x + 120, y + 146, 19, tone)
    pill(im, 70, 'MEMORY', (123, 31, 255)); grid(mem, 104)
    pill(im, 686, 'FOCUS', (90, 90, 215)); grid(foc, 720)
    return im.resize((W * 2, H * 2), Image.LANCZOS)
def home():
    base = Image.open(os.path.join(REPO, 'docs/ui-refresh-preview/scenes/GameMenu.png')).convert('RGBA')
    W = 540; H = int(base.height * W / base.width)
    shrunk = base.resize((int(W * .93), int(H * .93)), Image.LANCZOS)
    im = Image.new('RGBA', (W * Z, H * Z), (255, 255, 255, 255))
    im.alpha_composite(shrunk.resize((shrunk.width * Z, shrunk.height * Z), Image.LANCZOS), (int((W - shrunk.width) / 2 * Z), 0))
    y = H - 100
    card(im, (14, y, 526, y + 84), 20)
    d = ImageDraw.Draw(im)
    d.ellipse([28 * Z, (y + 14) * Z, 84 * Z, (y + 70) * Z], fill=(123, 31, 255, 255)); text(im, 'IZ', 56, y + 42, 17, (255, 255, 255), 'Montserrat-Black.ttf')
    d.text((98 * Z, (y + 12) * Z), 'COACH TIP', font=F('Montserrat-Black.ttf', 10), fill=(123, 31, 255, 255))
    f = F('Montserrat-SemiBold.ttf', 14)
    d.text((98 * Z, (y + 30) * Z), 'Turn a number into a picture, then put', font=f, fill=(43, 43, 58, 255)); d.text((98 * Z, (y + 50) * Z), 'the picture somewhere you know well.', font=f, fill=(43, 43, 58, 255))
    return im.resize((W * 2, H * 2), Image.LANCZOS)
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    hub().convert('RGB').save(OUT + 'hub-hexagon.png'); home().convert('RGB').save(OUT + 'home-coach.png'); print('ok')
