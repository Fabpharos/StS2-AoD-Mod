"""Draws an original placeholder sprite for an 'Angels of Delusion' character.

Style target: Slay the Spire-like combat sprite -- chunky dark outlines,
flat-shaded fills with a single highlight/shadow pass, transparent background.
Rendered at 4x and downsampled for smooth edges.

Usage: python tools/make_angel_sprite.py [out_path]
"""
import math
import sys
from PIL import Image, ImageDraw, ImageFilter

W, H = 512, 640
S = 4  # supersample factor
OUT = sys.argv[1] if len(sys.argv) > 1 else "art/characters/angel_placeholder.png"

INK = (28, 20, 38, 255)
img = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)


def P(pts):
    return [(x * S, y * S) for x, y in pts]


def poly(pts, fill, outline=INK, width=5):
    d.polygon(P(pts), fill=fill)
    if outline:
        pp = P(pts)
        d.line(pp + [pp[0]], fill=outline, width=width * S, joint="curve")


def ellipse(box, fill, outline=INK, width=5):
    x0, y0, x1, y1 = box
    d.ellipse([x0 * S, y0 * S, x1 * S, y1 * S], fill=fill,
              outline=outline, width=width * S if outline else 0)


def line(pts, fill=INK, width=5):
    d.line(P(pts), fill=fill, width=width * S, joint="curve")


def arc_pts(cx, cy, rx, ry, a0, a1, n=24):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


# ---- palette (original) ----
WING = (236, 230, 248, 255)
WING_SH = (178, 160, 214, 255)
ROBE = (92, 58, 148, 255)
ROBE_SH = (58, 34, 102, 255)
ROBE_HI = (140, 100, 196, 255)
TRIM = (238, 196, 92, 255)
SKIN = (246, 214, 196, 255)
SKIN_SH = (214, 168, 160, 255)
HAIR = (58, 196, 186, 255)
HAIR_SH = (30, 128, 132, 255)
HAIR_HI = (150, 236, 222, 255)
EYE = (232, 70, 120, 255)
HALO = (255, 226, 120, 255)
GLOW = (255, 120, 190, 255)

# ---- ground shadow ----
sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
ImageDraw.Draw(sh).ellipse([150 * S, 590 * S, 362 * S, 624 * S], fill=(0, 0, 0, 90))
img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(6 * S)))

# ---- wings (behind body) ----
def wing(sign):
    cx = 256
    def m(x):
        return cx + sign * x
    outer = [(m(30), 250), (m(120), 150), (m(210), 120), (m(236), 160),
             (m(214), 214), (m(232), 250), (m(200), 300), (m(214), 340),
             (m(168), 380), (m(170), 420), (m(110), 420), (m(50), 360)]
    poly(outer, WING)
    # feather separations
    for a, b in [((m(120), 230), (m(214), 214)),
                 ((m(110), 290), (m(200), 300)),
                 ((m(90), 350), (m(168), 380))]:
        line([a, b], fill=WING_SH, width=4)
    poly([(m(40), 300), (m(100), 300), (m(110), 420), (m(50), 360)], WING_SH, outline=None)

wing(-1)
wing(1)

# ---- halo (broken / glitched, for "delusion") ----
halo_c = (256, 92)
for a0, a1 in [(200, 300), (315, 400), (415, 505)]:
    pts = arc_pts(*halo_c, 78, 22, a0, a1)
    line(pts, fill=INK, width=14)
    line(pts, fill=HALO, width=7)

# ---- hair back ----
poly([(186, 150), (326, 150), (352, 260), (338, 330), (300, 300),
      (256, 320), (212, 300), (174, 330), (160, 260)], HAIR_SH)

# ---- robe / body ----
robe = [(222, 238), (290, 238), (318, 300), (350, 470), (380, 560),
        (326, 548), (290, 572), (256, 552), (222, 572), (186, 548),
        (132, 560), (162, 470), (194, 300)]
poly(robe, ROBE)
poly([(256, 260), (290, 238), (318, 300), (350, 470), (380, 560),
      (326, 548), (290, 572), (256, 552)], ROBE_SH, outline=None)
poly([(222, 238), (240, 250), (214, 470), (186, 548), (132, 560), (162, 470), (194, 300)],
     ROBE_HI, outline=None)
pp = P(robe)
d.line(pp + [pp[0]], fill=INK, width=5 * S, joint="curve")
# gold trim: collar, belt, hem
line([(222, 240), (256, 274), (290, 240)], fill=TRIM, width=7)
line([(204, 330), (256, 344), (308, 330)], fill=INK, width=12)
line([(204, 330), (256, 344), (308, 330)], fill=TRIM, width=7)
line([(140, 552), (186, 542), (222, 564), (256, 546), (290, 564), (326, 542), (372, 552)],
     fill=TRIM, width=6)
# center eye motif on belt
ellipse((242, 328, 270, 352), (255, 255, 255, 255), width=4)
ellipse((250, 334, 262, 346), EYE, outline=None)

# ---- arms ----
poly([(200, 258), (172, 330), (162, 400), (186, 404), (204, 340), (222, 262)], ROBE)
poly([(312, 258), (350, 300), (392, 286), (398, 306), (352, 330), (296, 280)], ROBE)
ellipse((156, 392, 192, 424), SKIN)            # left hand
ellipse((388, 278, 418, 308), SKIN)            # right hand (raised)

# ---- floating "delusion" orb in right hand ----
glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
ImageDraw.Draw(glow).ellipse([368 * S, 210 * S, 448 * S, 290 * S], fill=GLOW[:3] + (150,))
img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(14 * S)))
ellipse((384, 226, 432, 274), (255, 170, 215, 255), width=5)
ellipse((394, 234, 412, 252), (255, 240, 248, 255), outline=None)
for i, (x, y) in enumerate([(448, 214), (366, 206), (452, 268)]):
    r = 6 - i
    poly([(x, y - r * 2), (x + r, y), (x, y + r * 2), (x - r, y)], (255, 240, 248, 255), width=3)

# ---- neck + head ----
poly([(244, 214), (268, 214), (270, 244), (242, 244)], SKIN_SH)
ellipse((206, 120, 306, 226), SKIN)
# blush
ellipse((216, 188, 234, 198), (240, 150, 160, 160), outline=None)
ellipse((278, 188, 296, 198), (240, 150, 160, 160), outline=None)

# eyes: one open, one covered by bangs -> asymmetric "dreamer" look
ellipse((262, 164, 288, 192), (255, 255, 255, 255), width=4)
ellipse((268, 168, 286, 190), EYE, outline=None)
ellipse((273, 173, 281, 183), INK, outline=None)
ellipse((276, 170, 282, 176), (255, 255, 255, 255), outline=None)
line([(258, 160), (292, 156)], width=5)
# small smile
line(arc_pts(256, 202, 9, 5, 20, 160, 10), width=4)

# ---- hair front (bangs sweep over left eye) ----
bangs = [(200, 172), (198, 130), (222, 106), (262, 98), (300, 108), (314, 140),
         (312, 168), (296, 150), (284, 132), (262, 150), (250, 140),
         (240, 196), (222, 210), (210, 196)]
poly(bangs, HAIR)
poly([(206, 140), (230, 112), (262, 104), (246, 120), (226, 150), (214, 186)], HAIR_HI, outline=None)
line([(250, 140), (232, 176)], fill=HAIR_SH, width=4)
pp = P(bangs)
d.line(pp + [pp[0]], fill=INK, width=5 * S, joint="curve")
# side locks
poly([(204, 170), (186, 250), (196, 290), (214, 236), (216, 196)], HAIR)
poly([(308, 166), (330, 240), (322, 286), (302, 232), (298, 190)], HAIR)

# ---- downsample + save ----
out = img.resize((W, H), Image.LANCZOS)
import os
os.makedirs(os.path.dirname(OUT) or ".", exist_ok=True)
out.save(OUT)
print("wrote", OUT, out.size)
