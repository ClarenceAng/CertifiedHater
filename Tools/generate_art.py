"""
Generates the original 2D art used by CERTIFIED HATER:
  - 25 fictional game covers (Assets/Art/Textures/Covers)
  - 4 anime-style wall posters (Assets/Art/Textures/Posters)
  - UI sprites: rounded panel, circle, soft gradient (Assets/UI/Sprites)
  - City skyline seen through the window (Assets/Art/Textures)

Run from the project root:  python Tools/generate_art.py
Requires Pillow.
"""
import json, math, os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
A = os.path.join(ROOT, "Assets")
FONT = os.path.join(A, "UI", "Fonts", "Kenney Future.ttf")
FONT_N = os.path.join(A, "UI", "Fonts", "Kenney Future Narrow.ttf")


def hex2rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def font(size, narrow=False):
    return ImageFont.truetype(FONT_N if narrow else FONT, size)


def vgradient(w, h, top, bottom):
    im = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(im)
    for y in range(h):
        d.line([(0, y), (w, y)], fill=mix(top, bottom, y / (h - 1)))
    return im


def wrap(draw, text, fnt, max_w):
    words, lines, cur = text.split(), [], ""
    for w in words:
        trial = (cur + " " + w).strip()
        if draw.textlength(trial, font=fnt) <= max_w:
            cur = trial
        else:
            if cur:
                lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    return lines


# ---------------------------------------------------------------- motifs
def star_points(cx, cy, r1, r2, n=5, rot=-math.pi / 2):
    pts = []
    for i in range(n * 2):
        r = r1 if i % 2 == 0 else r2
        a = rot + i * math.pi / n
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def draw_motif(d, kind, cx, cy, s, col):
    if kind == "heart":
        d.ellipse([cx - s, cy - s * 0.8, cx, cy + s * 0.2], fill=col)
        d.ellipse([cx, cy - s * 0.8, cx + s, cy + s * 0.2], fill=col)
        d.polygon([(cx - s * 0.97, cy - s * 0.1), (cx + s * 0.97, cy - s * 0.1), (cx, cy + s * 1.05)], fill=col)
    elif kind == "star" or kind == "crystal":
        if kind == "star":
            d.polygon(star_points(cx, cy, s, s * 0.45), fill=col)
        else:
            d.polygon([(cx, cy - s * 1.2), (cx + s * 0.6, cy), (cx, cy + s * 1.2), (cx - s * 0.6, cy)], fill=col)
            d.polygon([(cx, cy - s * 1.2), (cx + s * 0.6, cy), (cx, cy)], fill=mix(col, (255, 255, 255), 0.35))
    elif kind == "bolt":
        d.polygon([(cx + s * 0.2, cy - s * 1.1), (cx - s * 0.6, cy + s * 0.15), (cx - s * 0.05, cy + s * 0.15),
                   (cx - s * 0.3, cy + s * 1.1), (cx + s * 0.6, cy - s * 0.2), (cx + s * 0.05, cy - s * 0.2)], fill=col)
    elif kind == "sword":
        d.polygon([(cx - s * 0.12, cy + s * 0.5), (cx - s * 0.12, cy - s * 1.0), (cx, cy - s * 1.25),
                   (cx + s * 0.12, cy - s * 1.0), (cx + s * 0.12, cy + s * 0.5)], fill=col)
        d.rectangle([cx - s * 0.5, cy + s * 0.5, cx + s * 0.5, cy + s * 0.62], fill=col)
        d.rectangle([cx - s * 0.09, cy + s * 0.62, cx + s * 0.09, cy + s * 1.05], fill=col)
    elif kind == "shuriken":
        d.polygon(star_points(cx, cy, s, s * 0.28, n=4, rot=math.pi / 4), fill=col)
        d.ellipse([cx - s * 0.15, cy - s * 0.15, cx + s * 0.15, cy + s * 0.15], fill=(20, 20, 30))
    elif kind == "sun":
        for i in range(12):
            a = i * math.pi / 6
            d.line([(cx + math.cos(a) * s * 0.7, cy + math.sin(a) * s * 0.7), (cx + math.cos(a) * s * 1.15, cy + math.sin(a) * s * 1.15)], fill=col, width=int(s * 0.12))
        d.ellipse([cx - s * 0.6, cy - s * 0.6, cx + s * 0.6, cy + s * 0.6], fill=col)
    elif kind == "paw":
        d.ellipse([cx - s * 0.55, cy - s * 0.1, cx + s * 0.55, cy + s * 0.8], fill=col)
        for ox, oy in [(-0.7, -0.45), (-0.25, -0.85), (0.25, -0.85), (0.7, -0.45)]:
            d.ellipse([cx + ox * s - s * 0.2, cy + oy * s - s * 0.25, cx + ox * s + s * 0.2, cy + oy * s + s * 0.25], fill=col)
    elif kind == "wand":
        d.line([(cx - s * 0.8, cy + s * 0.9), (cx + s * 0.25, cy - s * 0.15)], fill=col, width=int(s * 0.14))
        d.polygon(star_points(cx + s * 0.35, cy - s * 0.35, s * 0.6, s * 0.26), fill=col)
    elif kind == "book":
        d.polygon([(cx - s, cy - s * 0.6), (cx, cy - s * 0.4), (cx, cy + s * 0.8), (cx - s, cy + s * 0.6)], fill=col)
        d.polygon([(cx + s, cy - s * 0.6), (cx, cy - s * 0.4), (cx, cy + s * 0.8), (cx + s, cy + s * 0.6)], fill=mix(col, (0, 0, 0), 0.2))
    elif kind == "bowl":
        d.chord([cx - s, cy - s * 0.6, cx + s, cy + s * 1.0], 0, 180, fill=col)
        for i in range(3):
            x = cx - s * 0.4 + i * s * 0.4
            d.arc([x - s * 0.15, cy - s * 1.0, x + s * 0.15, cy - s * 0.3], 90, 270, fill=col, width=int(s * 0.08))
    else:  # box
        d.rectangle([cx - s * 0.7, cy - s * 0.9, cx + s * 0.7, cy + s * 0.9], fill=col)
        d.rectangle([cx - s * 0.5, cy - s * 0.7, cx + s * 0.5, cy + s * 0.05], fill=mix(col, (0, 0, 0), 0.4))


def speed_lines(d, w, h, cx, cy, col, n=48, seed=0):
    rnd = random.Random(seed)
    for i in range(n):
        a = rnd.random() * math.pi * 2
        r0 = rnd.uniform(0.35, 0.55) * max(w, h)
        r1 = max(w, h) * 1.2
        width = rnd.randint(1, 4)
        d.line([(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)], fill=col, width=width)


def halftone(d, w, h, col, step=14, seed=0):
    for y in range(0, h, step):
        for x in range(0, w, step):
            r = (y / h) * step * 0.45
            if r > 0.6:
                d.ellipse([x - r, y - r, x + r, y + r], fill=col)


# ---------------------------------------------------------------- covers
def make_cover(i, g, out_dir):
    W, H = 360, 500
    accent = hex2rgb(g["accent"])
    im = vgradient(W, H, mix(accent, (255, 255, 255), 0.15), mix(accent, (10, 8, 25), 0.85)).convert("RGBA")
    over = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    speed_lines(d, W, H, W / 2, H * 0.4, (255, 255, 255, 40), seed=i)
    halftone(d, W, H, (0, 0, 0, 55))
    im = Image.alpha_composite(im, over)

    d = ImageDraw.Draw(im)
    # glow behind motif
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([W / 2 - 120, H * 0.38 - 120, W / 2 + 120, H * 0.38 + 120], fill=mix(accent, (255, 255, 255), 0.5) + (150,))
    glow = glow.filter(ImageFilter.GaussianBlur(30))
    im = Image.alpha_composite(im, glow)
    d = ImageDraw.Draw(im)
    draw_motif(d, g.get("motif", "box"), W / 2 + 6, H * 0.38 + 6, 92, (15, 10, 30))
    draw_motif(d, g.get("motif", "box"), W / 2, H * 0.38, 92, (255, 255, 255))

    # title panel
    d.rectangle([0, H * 0.66, W, H], fill=(12, 10, 24, 225))
    d.rectangle([0, H * 0.66, W, H * 0.66 + 6], fill=accent + (255,))
    title = g["title"].upper()
    size = 34
    while size > 16:
        f = font(size)
        lines = wrap(d, title, f, W - 36)
        if len(lines) <= 3:
            break
        size -= 2
    y = H * 0.66 + 20
    for ln in lines:
        d.text((19, y + 2), ln, font=f, fill=(0, 0, 0))
        d.text((18, y), ln, font=f, fill=(255, 255, 255))
        y += size + 6
    d.text((18, H - 34), g["genre"].upper() + "  //  " + g["studio"], font=font(13, True), fill=mix(accent, (255, 255, 255), 0.4))
    # corner badge
    d.polygon([(W - 90, 0), (W, 0), (W, 90)], fill=accent + (255,))
    d.text((W - 46, 10), "NEW", font=font(14), fill=(20, 10, 30))
    im.convert("RGB").save(os.path.join(out_dir, f"Cover_{i + 1:02d}.png"))


# ---------------------------------------------------------------- posters
def chibi_face(d, cx, cy, s, hair, eye):
    skin = (255, 226, 205)
    # back hair
    d.ellipse([cx - s * 1.15, cy - s * 1.1, cx + s * 1.15, cy + s * 1.3], fill=hair)
    d.rectangle([cx - s * 1.15, cy, cx + s * 1.15, cy + s * 1.9], fill=hair)
    # face
    d.ellipse([cx - s * 0.9, cy - s * 0.85, cx + s * 0.9, cy + s * 1.0], fill=skin)
    # bangs
    for k in range(-3, 4):
        x = cx + k * s * 0.28
        d.polygon([(x - s * 0.3, cy - s * 0.95), (x + s * 0.3, cy - s * 0.95), (x + s * 0.05, cy - s * 0.15 - abs(k) * s * 0.05)], fill=hair)
    d.chord([cx - s * 1.0, cy - s * 1.2, cx + s * 1.0, cy - s * 0.25], 180, 360, fill=hair)
    # eyes
    for side in (-1, 1):
        ex = cx + side * s * 0.38
        ey = cy + s * 0.2
        d.ellipse([ex - s * 0.22, ey - s * 0.3, ex + s * 0.22, ey + s * 0.3], fill=(30, 20, 40))
        d.ellipse([ex - s * 0.17, ey - s * 0.18, ex + s * 0.17, ey + s * 0.28], fill=eye)
        d.ellipse([ex - s * 0.13, ey - s * 0.22, ex - s * 0.01, ey - s * 0.06], fill=(255, 255, 255))
        d.ellipse([ex + s * 0.03, ey + s * 0.08, ex + s * 0.1, ey + s * 0.16], fill=(255, 255, 255))
        d.line([(ex - s * 0.25, ey - s * 0.34), (ex + s * 0.22, ey - s * 0.36)], fill=(30, 20, 40), width=max(2, int(s * 0.05)))
    # blush + mouth
    for side in (-1, 1):
        d.ellipse([cx + side * s * 0.6 - s * 0.14, cy + s * 0.5, cx + side * s * 0.6 + s * 0.14, cy + s * 0.6], fill=(255, 150, 160))
    d.arc([cx - s * 0.12, cy + s * 0.55, cx + s * 0.12, cy + s * 0.72], 20, 160, fill=(120, 40, 60), width=max(2, int(s * 0.04)))


def make_poster(name, title, subtitle, accent, hair, eye, motif, seed, out_dir):
    W, H = 512, 724
    accent = hex2rgb(accent)
    im = vgradient(W, H, mix(accent, (255, 255, 255), 0.25), mix(accent, (20, 10, 40), 0.7)).convert("RGBA")
    over = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    speed_lines(d, W, H, W / 2, H * 0.42, (255, 255, 255, 60), n=70, seed=seed)
    halftone(d, W, H, (255, 255, 255, 30), step=18)
    im = Image.alpha_composite(im, over)
    d = ImageDraw.Draw(im)
    draw_motif(d, motif, W * 0.8, H * 0.16, 50, (255, 255, 255))
    draw_motif(d, motif, W * 0.17, H * 0.6, 34, mix(accent, (255, 255, 255), 0.6))
    chibi_face(d, W / 2, H * 0.42, 150, hex2rgb(hair), hex2rgb(eye))
    # title band
    d.rectangle([0, H * 0.76, W, H], fill=(14, 10, 28))
    f = font(54)
    lines = wrap(d, title.upper(), f, W - 40)
    y = H * 0.775
    for ln in lines[:2]:
        tw = d.textlength(ln, font=f)
        d.text(((W - tw) / 2 + 3, y + 3), ln, font=f, fill=accent)
        d.text(((W - tw) / 2, y), ln, font=f, fill=(255, 255, 255))
        y += 58
    fs = font(18, True)
    tw = d.textlength(subtitle, font=fs)
    d.text(((W - tw) / 2, H - 34), subtitle, font=fs, fill=mix(accent, (255, 255, 255), 0.5))
    # border
    d.rectangle([0, 0, W - 1, H - 1], outline=(255, 255, 255), width=8)
    im.convert("RGB").save(os.path.join(out_dir, name + ".png"))


# ---------------------------------------------------------------- ui sprites
def make_ui(out_dir):
    s = 4  # supersample
    # rounded panel 64x64, radius 16
    big = Image.new("RGBA", (64 * s, 64 * s), (0, 0, 0, 0))
    ImageDraw.Draw(big).rounded_rectangle([0, 0, 64 * s - 1, 64 * s - 1], radius=16 * s, fill=(255, 255, 255, 255))
    big.resize((64, 64), Image.LANCZOS).save(os.path.join(out_dir, "RoundedPanel.png"))
    # small radius
    big = Image.new("RGBA", (32 * s, 32 * s), (0, 0, 0, 0))
    ImageDraw.Draw(big).rounded_rectangle([0, 0, 32 * s - 1, 32 * s - 1], radius=6 * s, fill=(255, 255, 255, 255))
    big.resize((32, 32), Image.LANCZOS).save(os.path.join(out_dir, "RoundedSmall.png"))
    # circle
    big = Image.new("RGBA", (128 * s, 128 * s), (0, 0, 0, 0))
    ImageDraw.Draw(big).ellipse([0, 0, 128 * s - 1, 128 * s - 1], fill=(255, 255, 255, 255))
    big.resize((128, 128), Image.LANCZOS).save(os.path.join(out_dir, "Circle.png"))
    # vertical fade (top opaque -> bottom transparent)
    g = Image.new("RGBA", (8, 256))
    for y in range(256):
        for x in range(8):
            g.putpixel((x, y), (255, 255, 255, int(255 * (1 - y / 255))))
    g.save(os.path.join(out_dir, "FadeVertical.png"))
    # vignette-ish soft glow
    glow = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([40, 40, 216, 216], fill=(255, 255, 255, 255))
    glow.filter(ImageFilter.GaussianBlur(40)).save(os.path.join(out_dir, "SoftGlow.png"))


# ---------------------------------------------------------------- skyline
def make_skyline(path):
    W, H = 1024, 512
    rnd = random.Random(7)
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    x = 0
    while x < W:
        bw = rnd.randint(50, 130)
        bh = rnd.randint(120, 420)
        shade = rnd.randint(28, 60)
        col = (shade, shade, shade + 12, 255)
        d.rectangle([x, H - bh, x + bw, H], fill=col)
        if rnd.random() < 0.3:
            d.rectangle([x + bw * 0.4, H - bh - 30, x + bw * 0.45, H - bh], fill=col)
        for wy in range(H - bh + 14, H - 10, 22):
            for wx in range(x + 8, x + bw - 10, 16):
                if rnd.random() < 0.45:
                    lit = rnd.randint(180, 255)
                    d.rectangle([wx, wy, wx + 7, wy + 10], fill=(lit, int(lit * 0.9), int(lit * 0.55), 255))
        x += bw + rnd.randint(0, 12)
    im.save(path)


def main():
    with open(os.path.join(A, "Editor", "Content", "games.json"), encoding="utf-8") as fh:
        games = json.load(fh)["games"]
    covers = os.path.join(A, "Art", "Textures", "Covers")
    posters = os.path.join(A, "Art", "Textures", "Posters")
    ui = os.path.join(A, "UI", "Sprites")
    for p in (covers, posters, ui):
        os.makedirs(p, exist_ok=True)
    for i, g in enumerate(games):
        make_cover(i, g, covers)
    make_poster("Poster_EternalWaifu", "Eternal Waifu", "NOW WITH 40% MORE BIRTHDAYS", "#FF5C8A", "#7A3DFF", "#3DD6FF", "heart", 1, posters)
    make_poster("Poster_ShonenClash", "Shonen Clash", "BELIEVE IN THE ME THAT BELIEVES", "#FF8A3D", "#FFD23D", "#FF4D4D", "bolt", 2, posters)
    make_poster("Poster_IdolPanic", "Idol Panic!", "LIVE FOREVER TOUR - SOLD OUT", "#FF5CE1", "#3DD6FF", "#FF5CE1", "star", 3, posters)
    make_poster("Poster_MechaPilot", "Mecha Pilot", "GET IN THE ROBOT (PLEASE)", "#5C9DFF", "#2B2B4D", "#9B5CFF", "bolt", 4, posters)
    make_ui(ui)
    make_skyline(os.path.join(A, "Art", "Textures", "Skyline.png"))
    print("generated", len(games), "covers, 4 posters, UI sprites, skyline")


if __name__ == "__main__":
    main()
