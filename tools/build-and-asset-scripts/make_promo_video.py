"""Memotopia 2.2 promo film + Play feature graphic from the real iPhone screenshots.
Outputs (docs/promo-2.2): promo-portrait-886x1920.mp4 (App Store app preview),
promo-landscape-1920x1080.mp4 (YouTube / Google Play), feature-graphic-1024x500.png
"""
import math, subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import imageio_ffmpeg

ROOT = Path(r"C:\Users\IdrZog_MEM\GitProjects\memotopia-ui")
RAW = ROOT / "docs/store-screenshots/raw-2.2"
LOGO = ROOT / "docs/web/site/screens/logo.png"
OUT = ROOT / "docs/promo-2.2"; OUT.mkdir(parents=True, exist_ok=True)
FF = imageio_ffmpeg.get_ffmpeg_exe()
FONT_B = r"C:\Windows\Fonts\segoeuib.ttf"
FPS = 30
TOP, BOT = (123, 31, 255), (70, 20, 180)

# (screenshot, caption lines, seconds, live effect)
SCENES = [
    ("IMG_2940.PNG", ["Train your brain.", "Challenge your friends."], 3.0, None),
    ("IMG_2943.PNG", ["Focus:", "fast 90-second games"], 3.2, "boxes"),
    ("IMG_2946.PNG", ["Train your attention", "green and red"], 3.4, "chain"),
    (None, ["Work with images,", "discover their", "deeper meaning."], 2.6, "pics"),
    ("IMG_2951.PNG", ["Says:", "repeat the sequence"], 3.2, "says"),
    ("IMG_2950.PNG", ["20 levels in every game"], 2.6, None),
    (None, ["Every game", "at a glance"], 2.4, "tiles"),
]
TITLE = ["Memotopia is back", "From the world champion", "memory coach"]
INK = (24, 24, 24)
INTRO, OUTRO = 5.4, 0.0
TITLE_END = 3.0  # title card first, then the photo of the coach glides in
NAME = "Idriz Zogaj"
PHOTO = ROOT / "docs/promo-2.2/assets/idriz-tedx.jpg"  # the intro is the app's falling-drop logo film (DROP), cross-faded in front
DROP = ROOT / 'frontend/Assets/Resources/Memotopia_UI/AccountAndSettings/Splash_Screen (online-video-cutter.com).mp4'
DROP_HOLD, FADE = 0.1, 0.5  # hold the last drop frame, then cross-fade into the film


def ease(x):
    x = max(0.0, min(1.0, x)); return 1 - (1 - x) ** 3


def gradient(W, H):
    g = Image.new("RGB", (1, H))
    for y in range(H):
        t = y / (H - 1)
        g.putpixel((0, y), tuple(int(TOP[i] + (BOT[i] - TOP[i]) * t) for i in range(3)))
    return g.resize((W, H))


_RAW = {}


def raw(name):
    if name not in _RAW: _RAW[name] = Image.open(RAW / name).convert("RGB")
    return _RAW[name]


def phone(name, h):
    return phone_img(raw(name), h)


def phone_img(src, h):
    w = int(h * src.width / src.height)
    src = src.resize((w, h), Image.LANCZOS)
    b = max(6, h // 190)
    out = Image.new("RGBA", (w + 2 * b, h + 2 * b), (255, 255, 255, 255))
    out.paste(src, (b, b))
    r = int(w * 0.06)
    m = Image.new("L", out.size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, out.width - 1, out.height - 1], r + b, fill=255)
    out.putalpha(m)
    return out


def with_alpha(img, a):
    img = img.copy(); al = img.getchannel("A").point(lambda v: int(v * a)); img.putalpha(al); return img


def logo_badge(size):
    lg = Image.open(LOGO).convert("RGBA").resize((int(size * .8),) * 2, Image.LANCZOS)
    b = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    m = Image.new("L", (size, size), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, size - 1, size - 1], size // 4, fill=255)
    base = Image.new("RGBA", (size, size), (255, 255, 255, 255)); base.putalpha(m)
    base.alpha_composite(lg, ((size - lg.width) // 2, (size - lg.height) // 2))
    return base


def text_layer(W, H, lines, size, cx, cy, align="center", alpha=1.0, dy=0, x0=None, color=(255, 255, 255)):
    f = ImageFont.truetype(FONT_B, size)
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    lh = int(size * 1.22); y = cy - lh * len(lines) / 2 + dy
    for ln in lines:
        wd = d.textlength(ln, font=f)
        x = cx - wd / 2 if align == "center" else x0
        d.text((x, y), ln, font=f, fill=color + (int(255 * alpha),))
        y += lh
    return lay


class Cfg:
    def __init__(s, W, H, portrait):
        s.W, s.H, s.p = W, H, portrait
        s.bg = gradient(W, H).convert("RGBA")
        s.yellow = Image.new("RGBA", (W, H), drop_rgb() + (255,))
        if portrait:
            s.ph = int(H * .72); s.cap = 74; s.badge = 300; s.small = 54
        else:
            s.ph = int(H * .86); s.cap = 84; s.badge = 220; s.small = 48
        s.phones = [phone(n, s.ph) if n and not live else None for n, _, _, live in SCENES]
        s.logo = logo_badge(s.badge)



def tri(x):  # triangle wave 0..1..0, a ball bouncing between two walls
    x = x % 2.0
    return x if x <= 1 else 2 - x


def boxes_live(img, lt):
    """Focus Boxes: the three balls move around the field (the screenshot's still balls are painted over)."""
    img = img.copy(); d = ImageDraw.Draw(img)
    x0, x1, y0, y1 = 196, 982, 1037, 1823
    d.rounded_rectangle([x0, y0, x1, y1], 70, fill=(250, 251, 250))
    lo, hi = 48, (x1 - x0) - 48
    for (px, py, vx, vy) in [(.20, .30, .55, .43), (.65, .70, -.47, .61), (.45, .15, .38, -.52)]:
        fx_ = tri(px + vx * lt * .9); fy_ = tri(py + vy * lt * .9)
        cx = x0 + lo + fx_ * (hi - lo); cy = y0 + lo + fy_ * (hi - lo)
        d.ellipse([cx - 24, cy - 24, cx + 24, cy + 24], fill=(206, 54, 87))
    return img


SAYS_C = [259, 603, 947]; SAYS_R = [877, 1221, 1565, 1909]
SAYS_SEQ = [3, 7, 1, 5, 8, 0, 4, 9, 2, 6]


def says_cell(idx):
    r, cc = (3, 1) if idx == 9 else (idx // 3, idx % 3)
    return SAYS_C[cc], SAYS_R[r]


def says_live(img, lt):
    """Says: the black frame hops from picture to picture, like the sequence the player has to repeat."""
    img = img.copy(); d = ImageDraw.Draw(img)
    cx, cy = 259, 1221                      # the frame that is in the screenshot: paint its ring over
    pic = img.crop((cx - 160, cy - 160, cx + 160, cy + 160))      # the framed picture is shown enlarged: shrink it to the others' size
    d.rectangle([cx - 172, cy - 172, cx + 172, cy + 172], fill=(245, 245, 245))
    small = pic.resize((272, 272), Image.LANCZOS); img.paste(small, (cx - 136, cy - 136))
    step = .62
    k = int(lt / step); ph_ = (lt % step) / step
    if k < len(SAYS_SEQ) and ph_ < .78:
        x, y = says_cell(SAYS_SEQ[k])
        d.rectangle([x - 172, y - 172, x + 172, y + 172], outline=(0, 0, 0), width=14)
    return img


# Chain (Focus): the grid of the screenshot, green and red tiles with the numbers 1-12 once each; the header says "Alternate: Green +, Red +"
CHAIN = {  # (row, col) -> (colour, number); the last row has four tiles and is shifted half a tile
    (0, 0): ("g", 1), (0, 1): ("g", 4), (0, 2): ("r", 5), (0, 3): ("r", 2), (0, 4): ("g", 8),
    (1, 0): ("r", 11), (1, 1): ("r", 3), (1, 2): ("r", 4), (1, 3): ("g", 7), (1, 4): ("g", 2),
    (2, 0): ("g", 3), (2, 1): ("g", 6), (2, 2): ("g", 9), (2, 3): ("r", 6), (2, 4): ("r", 10),
    (3, 0): ("g", 11), (3, 1): ("g", 12), (3, 2): ("r", 7), (3, 3): ("r", 9), (3, 4): ("r", 12),
    (4, 0): ("g", 5), (4, 1): ("r", 1), (4, 2): ("r", 8), (4, 3): ("g", 10),
}


def chain_pos(r, c):
    return 215 + 183.6 * (c + (.5 if r == 4 else 0)), 1084 + 183.6 * r


def chain_live(img, lt):
    """Chain: tiles are tapped in turn, green 1, red 12, green 2, red 11 ... (red runs from the top down); a tapped tile loses its number."""
    img = img.copy(); d = ImageDraw.Draw(img)

    def strongest(key, channel):  # the most saturated pixel of a tile: its outline colour
        cx, cy = chain_pos(*key)
        px = [img.getpixel((int(cx + dx), int(cy + dy))) for dx in range(-78, 79, 3) for dy in range(-78, 79, 3)]
        return max(px, key=lambda q: q[channel] - min(q))
    green = strongest((0, 0), 1); red = strongest((0, 2), 0)
    inside = {"g": img.getpixel((int(chain_pos(0, 0)[0]), int(chain_pos(0, 0)[1]) - 58)), "r": img.getpixel((int(chain_pos(0, 2)[0]), int(chain_pos(0, 2)[1]) - 58))}
    order = []
    for n in range(1, 13):
        order.append(next(k for k, v in CHAIN.items() if v == ("g", n)))
        order.append(next(k for k, v in CHAIN.items() if v == ("r", 13 - n)))
    step = .30
    for i, key in enumerate(order):
        t0 = .45 + i * step
        if lt < t0: break
        col = CHAIN[key][0]; cx, cy = chain_pos(*key)
        d.rounded_rectangle([cx - 60, cy - 60, cx + 60, cy + 60], 28, fill=inside[col])  # the number disappears
        age = lt - t0
        if age < .3:  # a ring that spreads from the tap
            g = 79 + age * 150
            d.rounded_rectangle([cx - g, cy - g, cx + g, cy + g], 38 + int(age * 90), outline=green if col == "g" else red, width=8)
    return img


_CARDS = []


def cards(size):
    if not _CARDS or _CARDS[0].width != size:
        _CARDS.clear(); src = raw("IMG_2951.PNG")
        for idx in range(10):
            cx, cy = says_cell(idx)
            pic = src.crop((cx - 128, cy - 128, cx + 128, cy + 128)).resize((size - 24, size - 24), Image.LANCZOS)
            card = Image.new("RGBA", (size, size), (255, 255, 255, 255)); card.paste(pic, (12, 12))
            m = Image.new("L", (size, size), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, size - 1, size - 1], size // 6, fill=255)
            card.putalpha(m); _CARDS.append(card)
    return _CARDS


def pics_layer(W, H, lt, size, rows, y_mid):
    """Picture cards fly past in rows that move in opposite directions."""
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); cs = cards(size); gap = size // 5; pitch = size + gap
    for r in range(rows):
        sign = 1 if r % 2 == 0 else -1
        off = (lt * 260 * sign + r * 90) % (pitch * len(cs))
        y = int(y_mid + (r - (rows - 1) / 2) * (size + gap))
        for j in range(-1, W // pitch + len(cs) + 2):
            x = int(j * pitch - off) if sign > 0 else int(j * pitch + off - pitch * len(cs))
            card = cs[(j + r * 3) % len(cs)]
            if -size < x < W: lay.alpha_composite(card, (x, y))
    return lay


ICONS = ["memory_pairs", "memory_boxes", "memory_flash", "memory_chain", "memory_says", "focus_math", "focus_boxes", "focus_flash", "focus_chain"]
_ICONS = {}


def icon(name, size):
    k = (name, size)
    if k not in _ICONS:
        _ICONS[k] = Image.open(ROOT / "docs/web/site-live-20261203/screens/icons" / (name + ".png")).convert("RGBA").resize((size, size), Image.LANCZOS)
    return _ICONS[k]


def tiles_layer(W, H, lt, size, box):
    """The nine game tiles pop in and then fly around the whole area, bouncing off its edges and crossing each other."""
    x0, x1, y0, y1 = box
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    speeds = [(.13, .09), (-.10, .12), (.12, -.08), (-.09, -.12), (.07, .13), (-.12, .08), (.10, -.13), (-.07, -.10), (.11, .07)]
    starts = [(.12, .15), (.5, .1), (.88, .15), (.15, .5), (.5, .5), (.85, .5), (.12, .88), (.5, .9), (.88, .85)]
    for n, name in enumerate(ICONS):
        (vx, vy), (px, py) = speeds[n], starts[n]
        x = x0 + size / 2 + tri(px + vx * lt) * (x1 - x0 - size)
        y = y0 + size / 2 + tri(py + vy * lt) * (y1 - y0 - size)
        k = ease((lt - n * .10) / .5)
        sz = max(8, int(size * (.4 + .6 * k)))
        ic = icon(name, size).resize((sz, sz), Image.LANCZOS).rotate(math.sin(lt * 1.4 + n * 1.3) * 14, resample=Image.BICUBIC, expand=True)
        lay.alpha_composite(with_alpha(ic, k), (int(x - ic.width / 2), int(y - ic.height / 2)))
    return lay


_PHOTO = []


def photo(w):
    if not _PHOTO or _PHOTO[0].width != w:
        _PHOTO.clear()
        im = Image.open(PHOTO).convert("RGB"); h = int(w * im.height / im.width); im = im.resize((w, h), Image.LANCZOS)
        out = Image.new("RGBA", (w, h), (0, 0, 0, 255)); out.paste(im, (0, 0))
        m = Image.new("L", (w, h), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, w - 1, h - 1], w // 20, fill=255)
        out.putalpha(m); _PHOTO.append(out)
    return _PHOTO[0]


def frame(c, t):
    W, H = c.W, c.H
    im = c.bg.copy()
    if t < INTRO:  # yellow like the drop film, then a soft change to the purple of the game scenes
        im = c.yellow.copy() if t < INTRO - .35 else Image.blend(c.yellow, c.bg, ease((t - (INTRO - .35)) / .35))
    total_scenes = sum(s for _, _, s, _ in SCENES)
    if t < TITLE_END:
        a = min(ease((t - .4) / .35), 1 - ease((t - (TITLE_END - .3)) / .3))
        sz = int(c.cap * 1.25)
        im.alpha_composite(text_layer(W, H, [TITLE[0]], sz, W / 2, H * .40 + (1 - ease((t - .4) / .35)) * 40, alpha=a, color=INK))
        a2 = min(ease((t - .75) / .35), 1 - ease((t - (TITLE_END - .3)) / .3))
        im.alpha_composite(text_layer(W, H, TITLE[1:] if c.p else [TITLE[1] + " " + TITLE[2]], c.small + 4, W / 2, H * .40 + sz * 1.9, alpha=a2, color=INK))
        return im.convert("RGB")
    if t < INTRO:
        u = t - TITLE_END; dur_ = INTRO - TITLE_END
        a = min(ease(u / .6), 1 - ease((u - (dur_ - .35)) / .35))
        pw = int(W * (.88 if c.p else .52)); ph_ = photo(pw)
        px = int((W - pw) / 2 + (1 - ease(u / .8)) * W * .6); py = int(H * (.36 if c.p else .12))
        im.alpha_composite(with_alpha(ph_, a), (px, py))
        ny = py + ph_.height + (c.cap * 1.0 if c.p else c.cap * .95)
        im.alpha_composite(text_layer(W, H, [NAME], int(c.cap * 1.15), W / 2, ny + (1 - ease((u - .4) / .6)) * 30, alpha=min(ease((u - .4) / .6), a), color=INK))
        im.alpha_composite(text_layer(W, H, ["TEDx talk  ·  10M+ views"], c.small + 2, W / 2, ny + int(c.cap * 1.35) + (1 - ease((u - .7) / .6)) * 30, alpha=min(ease((u - .7) / .6), a), color=INK))
        return im.convert("RGB")
    t2 = t - INTRO
    if t2 < total_scenes:
        acc = 0; i = len(SCENES) - 1; lt = SCENES[-1][2] - 0.01
        for i, (_, lines, dur, _) in enumerate(SCENES):
            if t2 < acc + dur:
                lt = t2 - acc; break
            acc += dur
        dur = SCENES[i][2]
        fin = ease(lt / .7); fout = 1 - ease((lt - (dur - .35)) / .35); a = min(fin, fout)
        live = SCENES[i][3]
        if live in ("pics", "tiles"):
            ph = None
        else:
            if live == "boxes": ph = with_alpha(phone_img(boxes_live(raw(SCENES[i][0]), lt), c.ph), a)
            elif live == "says": ph = with_alpha(phone_img(says_live(raw(SCENES[i][0]), lt), c.ph), a)
            elif live == "chain": ph = with_alpha(phone_img(chain_live(raw(SCENES[i][0]), lt), c.ph), a)
            else: ph = with_alpha(c.phones[i], a)
        bob = math.sin(lt * 1.4) * 6 if live is None else 0
        if c.p:
            if ph is None and live == "tiles":
                im.alpha_composite(with_alpha(tiles_layer(W, H, lt, 220, (0, W, H * .24, H)), a))
            elif ph is None:
                im.alpha_composite(with_alpha(pics_layer(W, H, lt, 250, 4, H * .58), a))
            else:
                x = (W - ph.width) // 2; y = int(H - ph.height - H * .04 + (1 - fin) * 260 + bob)
                im.alpha_composite(ph, (x, y))
            im.alpha_composite(text_layer(W, H, lines, c.cap, W / 2, int(H * .105), alpha=a, dy=(1 - ease(lt / .6)) * -50))
        else:
            if ph is None and live == "tiles":
                im.alpha_composite(with_alpha(tiles_layer(W, H, lt, 210, (W * .46, W, 0, H)), a))
            elif ph is None:
                lay = pics_layer(W, H, lt, 230, 3, H * .52)
                lay = lay.crop((int(W * .65), 0, W, H)); full = Image.new("RGBA", (W, H), (0, 0, 0, 0)); full.paste(lay, (int(W * .65), 0))
                im.alpha_composite(with_alpha(full, a))
            else:
                x = int(W * .64); y = int((H - ph.height) / 2 + (1 - fin) * 220 + bob)
                im.alpha_composite(ph, (x, y))
            im.alpha_composite(text_layer(W, H, lines, c.cap, 0, H // 2, align="left", x0=int(W * .07) + int((1 - ease(lt / .6)) * -80), alpha=a))
        return im.convert("RGB")
    t3 = t2 - total_scenes
    k = ease(t3 / .7)
    lg = with_alpha(c.logo, k)
    y = int(H * (.30 if c.p else .08) + (1 - k) * 60)
    im.alpha_composite(lg, ((W - c.badge) // 2, y))
    im.alpha_composite(text_layer(W, H, ["Memotopia"], int(c.cap * 1.3), W / 2, y + c.badge + 110, alpha=k))
    im.alpha_composite(text_layer(W, H, ["Train your brain.", "Challenge your friends."], c.small + 6, W / 2, y + c.badge + 270, alpha=k))
    im.alpha_composite(text_layer(W, H, ["Free on the App Store", "and Google Play"], c.small, W / 2, y + c.badge + 470, alpha=k * .9))
    return im.convert("RGB")


def drop_rgb():
    import io
    raw = subprocess.run([FF, "-loglevel", "error", "-i", str(DROP), "-frames:v", "1", "-f", "image2pipe", "-vcodec", "png", "-"],
                         capture_output=True).stdout
    return Image.open(io.BytesIO(raw)).convert("RGB").getpixel((8, 8))


def drop_colour():
    import io
    raw = subprocess.run([FF, "-loglevel", "error", "-i", str(DROP), "-frames:v", "1", "-f", "image2pipe", "-vcodec", "png", "-"],
                         capture_output=True).stdout
    return "0x%02x%02x%02x" % Image.open(io.BytesIO(raw)).convert("RGB").getpixel((8, 8))


def fit_filter(W, H, portrait):
    if portrait:
        return f"scale=-2:{H},crop={W}:{H}"
    return f"scale=-2:{H},pad={W}:{H}:(ow-iw)/2:0:color={drop_colour()}"


SLOGAN = ["Memotopia", "Because your brain loves it."]
END_HOLD = 1.0  # seconds the last frame stays after the logo has been drawn


def drop_frames(W, H, portrait):
    """Frames of the drop film at the size of the film. Portrait: cropped to fit. Landscape: the film is shown 1.5 times
    the height of the picture, centred on the logo, on a plain background of exactly the film's own yellow."""
    if portrait:
        vf, w, h = f"scale=-2:{H},crop={W}:{H}", W, H
    else:
        h = int(H * 1.5); w = int(h * 1242 / 2208) // 2 * 2; vf = f"scale={w}:{h}"
    raw = subprocess.run([FF, "-loglevel", "error", "-i", str(DROP), "-vf", f"{vf},fps={FPS}", "-pix_fmt", "rgb24", "-f", "rawvideo", "-"],
                         capture_output=True).stdout
    fsz = w * h * 3; n = len(raw) // fsz
    frames = [Image.frombytes("RGB", (w, h), raw[i * fsz:(i + 1) * fsz]) for i in range(n)]
    if portrait:
        return frames
    bg = frames[0].getpixel((4, 4)); out = []
    for f in frames:
        canvas = Image.new("RGB", (W, H), bg); canvas.paste(f, ((W - w) // 2, (H - h) // 2)); out.append(canvas)
    return out


def intro_clip(W, H, portrait, path):
    frames = drop_frames(W, H, portrait)
    cmd = [FF, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
           "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "17", "-r", str(FPS), str(path)]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    total = len(frames) + int(DROP_HOLD * FPS)
    for i in range(total):
        p.stdin.write(frames[min(i, len(frames) - 1)].tobytes())
    p.stdin.close(); p.wait()
    return total / FPS


def end_clip(W, H, portrait, path, c):
    """The drop film once more, with the slogan appearing while the logo is drawn."""
    frames = drop_frames(W, H, portrait); n = len(frames)
    total = n + int(END_HOLD * FPS)
    cmd = [FF, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
           "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "17", "-r", str(FPS), str(path)]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    sz = int(c.cap * 1.3); y0 = H * (.66 if portrait else .70)
    for i in range(total):
        t = i / FPS
        im = frames[min(i, n - 1)].convert("RGBA")
        a1 = ease((t - .9) / .5); a2 = ease((t - 1.4) / .5)
        im.alpha_composite(text_layer(W, H, [SLOGAN[0]], sz, W / 2, y0 + (1 - a1) * 30, alpha=a1, color=INK))
        im.alpha_composite(text_layer(W, H, [SLOGAN[1]], c.small, W / 2, y0 + sz * .95 + (1 - a2) * 30, alpha=a2, color=INK))
        p.stdin.write(im.convert("RGB").tobytes())
    p.stdin.close(); p.wait()
    return total / FPS


def render(W, H, portrait, name):
    c = Cfg(W, H, portrait)
    dur = INTRO + sum(s for _, _, s, _ in SCENES) + OUTRO
    n = int(dur * FPS)
    main = OUT / ("_main_" + name); end = OUT / ("_end_" + name)
    cmd = [FF, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
           "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "17", "-r", str(FPS), str(main)]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for i in range(n):
        p.stdin.write(frame(c, i / FPS).tobytes())
    p.stdin.close(); p.wait()
    end_len = end_clip(W, H, portrait, end, c)
    intro = OUT / ("_intro_" + name); intro_len = intro_clip(W, H, portrait, intro)
    # film = drop film (intro) -> the film -> drop film with the slogan (end), each joined by a cross-fade
    total = intro_len + dur + end_len - 2 * FADE
    flt = (f"[0:v]setsar=1,fps={FPS},format=yuv420p[a];"
           f"[1:v]setsar=1,fps={FPS},format=yuv420p[b];[2:v]setsar=1,fps={FPS},format=yuv420p[e];"
           f"[a][b]xfade=transition=fade:duration={FADE}:offset={intro_len - FADE}[ab];"
           f"[ab][e]xfade=transition=fade:duration={FADE}:offset={intro_len + dur - 2 * FADE}[v]")
    path = OUT / name
    subprocess.run([FF, "-y", "-loglevel", "error", "-i", str(intro), "-i", str(main), "-i", str(end),
                    "-f", "lavfi", "-i", "anullsrc=channel_layout=stereo:sample_rate=44100",
                    "-filter_complex", flt, "-map", "[v]", "-map", "3:a", "-t", f"{total:.2f}",
                    "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "17", "-r", str(FPS),
                    "-c:a", "aac", "-b:a", "128k", "-shortest", "-movflags", "+faststart", str(path)], check=True)
    main.unlink(); end.unlink(); intro.unlink()
    print(path, round(total, 1), "s")


def feature_graphic():
    W, H = 1024, 500
    im = gradient(W, H).convert("RGBA")
    # two phones to the right
    p1 = phone("IMG_2943.PNG", 400); p2 = phone("IMG_2951.PNG", 400)
    im.alpha_composite(p1.rotate(6, expand=True, resample=Image.BICUBIC), (600, 130))
    im.alpha_composite(p2.rotate(-6, expand=True, resample=Image.BICUBIC), (780, 150))
    lg = logo_badge(150); im.alpha_composite(lg, (60, 70))
    im.alpha_composite(text_layer(W, H, ["Memotopia"], 78, 0, 285, align="left", x0=60))
    im.alpha_composite(text_layer(W, H, ["Train your brain.", "Challenge your friends."], 36, 0, 395, align="left", x0=60))
    try:
        im.convert("RGB").save(OUT / "feature-graphic-1024x500.png")
    except OSError as e:  # the file can be held open by a viewer; the graphic did not change, keep the old one
        print("feature graphic not rewritten:", e)
    print("feature graphic")


if __name__ == "__main__":
    feature_graphic()
    render(886, 1920, True, "promo-portrait-886x1920.mp4")
    render(1920, 1080, False, "promo-landscape-1920x1080.mp4")
