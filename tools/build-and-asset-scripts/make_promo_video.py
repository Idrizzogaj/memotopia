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
    ("IMG_2943.PNG", ["Focus:", "fast 90-second games"], 3.6, "boxes"),
    ("IMG_2946.PNG", ["Train your attention", "green and red"], 3.0, None),
    (None, ["Pictures that stick.", "Remember them in order."], 3.2, "pics"),
    ("IMG_2951.PNG", ["Says:", "repeat the sequence"], 3.6, "says"),
    ("IMG_2950.PNG", ["20 levels in every game", "with stars"], 3.0, None),
    ("IMG_2953.PNG", ["Every game", "at a glance"], 3.0, None),
]
TITLE = ["Memotopia is back", "From the world champion", "memory coach"]
INTRO, OUTRO = 2.6, 2.6  # the intro is the app's falling-drop logo film (DROP), cross-faded in front
DROP = ROOT / 'frontend/Assets/Resources/Memotopia_UI/AccountAndSettings/Splash_Screen (online-video-cutter.com).mp4'
DROP_HOLD, FADE = 0.6, 0.5  # hold the last drop frame, then cross-fade into the film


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


def text_layer(W, H, lines, size, cx, cy, align="center", alpha=1.0, dy=0, x0=None):
    f = ImageFont.truetype(FONT_B, size)
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    lh = int(size * 1.22); y = cy - lh * len(lines) / 2 + dy
    for ln in lines:
        wd = d.textlength(ln, font=f)
        x = cx - wd / 2 if align == "center" else x0
        d.text((x, y), ln, font=f, fill=(255, 255, 255, int(255 * alpha)))
        y += lh
    return lay


class Cfg:
    def __init__(s, W, H, portrait):
        s.W, s.H, s.p = W, H, portrait
        s.bg = gradient(W, H).convert("RGBA")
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


def frame(c, t):
    W, H = c.W, c.H
    im = c.bg.copy()
    total_scenes = sum(s for _, _, s, _ in SCENES)
    if t < INTRO:
        a = min(ease(t / .6), 1 - ease((t - (INTRO - .4)) / .4))
        sz = int(c.cap * 1.25)
        im.alpha_composite(text_layer(W, H, [TITLE[0]], sz, W / 2, H * .40 + (1 - ease(t / .6)) * 40, alpha=a))
        a2 = min(ease((t - .5) / .6), 1 - ease((t - (INTRO - .4)) / .4))
        im.alpha_composite(text_layer(W, H, TITLE[1:] if c.p else [TITLE[1] + " " + TITLE[2]], c.small + 4, W / 2, H * .40 + sz * 1.9, alpha=a2))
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
        if live == "pics":
            ph = None
        else:
            if live == "boxes": ph = with_alpha(phone_img(boxes_live(raw(SCENES[i][0]), lt), c.ph), a)
            elif live == "says": ph = with_alpha(phone_img(says_live(raw(SCENES[i][0]), lt), c.ph), a)
            else: ph = with_alpha(c.phones[i], a)
        bob = math.sin(lt * 1.4) * 6 if live is None else 0
        if c.p:
            if ph is None:
                im.alpha_composite(with_alpha(pics_layer(W, H, lt, 250, 4, H * .58), a))
            else:
                x = (W - ph.width) // 2; y = int(H - ph.height - H * .04 + (1 - fin) * 260 + bob)
                im.alpha_composite(ph, (x, y))
            im.alpha_composite(text_layer(W, H, lines, c.cap, W / 2, int(H * .105), alpha=a, dy=(1 - ease(lt / .6)) * -50))
        else:
            if ph is None:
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


def drop_colour():
    import io
    raw = subprocess.run([FF, "-loglevel", "error", "-i", str(DROP), "-frames:v", "1", "-f", "image2pipe", "-vcodec", "png", "-"],
                         capture_output=True).stdout
    return "0x%02x%02x%02x" % Image.open(io.BytesIO(raw)).convert("RGB").getpixel((8, 8))


def render(W, H, portrait, name):
    c = Cfg(W, H, portrait)
    dur = INTRO + sum(s for _, _, s, _ in SCENES) + OUTRO
    n = int(dur * FPS)
    main = OUT / ("_main_" + name)
    cmd = [FF, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
           "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "17", "-r", str(FPS), str(main)]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for i in range(n):
        p.stdin.write(frame(c, i / FPS).tobytes())
    p.stdin.close(); p.wait()
    # intro = the app's drop film: portrait is cropped to fit, landscape is centred on its own yellow
    if portrait:
        fit = f"scale=-2:{H},crop={W}:{H}"
    else:
        fit = f"scale=-2:{H},pad={W}:{H}:(ow-iw)/2:0:color={drop_colour()}"
    intro_len = 1.8 + DROP_HOLD
    total = intro_len + dur - FADE
    flt = (f"[0:v]{fit},setsar=1,scale=in_range=pc:out_range=tv,fps={FPS},format=yuv420p,tpad=stop_mode=clone:stop_duration={DROP_HOLD}[a];"
           f"[1:v]setsar=1,fps={FPS},format=yuv420p[b];[a][b]xfade=transition=fade:duration={FADE}:offset={intro_len - FADE}[v]")
    path = OUT / name
    subprocess.run([FF, "-y", "-loglevel", "error", "-i", str(DROP), "-i", str(main),
                    "-f", "lavfi", "-i", "anullsrc=channel_layout=stereo:sample_rate=44100",
                    "-filter_complex", flt, "-map", "[v]", "-map", "2:a", "-t", f"{total:.2f}",
                    "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "17", "-r", str(FPS),
                    "-c:a", "aac", "-b:a", "128k", "-shortest", "-movflags", "+faststart", str(path)], check=True)
    main.unlink()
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
    im.convert("RGB").save(OUT / "feature-graphic-1024x500.png")
    print("feature graphic")


if __name__ == "__main__":
    feature_graphic()
    render(886, 1920, True, "promo-portrait-886x1920.mp4")
    render(1920, 1080, False, "promo-landscape-1920x1080.mp4")
