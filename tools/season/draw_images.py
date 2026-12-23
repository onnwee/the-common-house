# /// script
# requires-python = ">=3.11"
# dependencies = ["pillow==12.0.0"]
# ///
"""Draws the game's pictures: documents to read, two pictures on walls, the clip sheets, and the icon.

    uv run tools/season/draw_images.py                 # everything that needs no frames
    uv run tools/season/draw_images.py --frames DIR    # also the clips, from frames rendered in Unity

CommonHouse.Editor.SeasonImages.RenderClips writes the frames. Every picture repeats what the
source's text already says; none of them holds a clue of its own.
"""

import argparse
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets/CommonHouse/House/Resources/Images"
ICON = ROOT / "Assets/CommonHouse/Interface/icon.png"
FONTS = ROOT / "Assets/CommonHouse/Interface/Resources/Fonts"
PAPER, INK, FADED, BLUE, RED = (226, 217, 192), (43, 46, 52), (150, 143, 124), (38, 74, 148), (176, 58, 44)
GREEN, PENCIL, PURPLE = (52, 104, 84), (92, 90, 86), (98, 62, 128)
CLIPS = {
    # Frames, and what the camera's own clock claimed.
    "md-v01": ("03-11", 2, 14, 7),
    "md-v02": ("03-19", 17, 42, 20),
}
COLUMNS, ROWS, FRAME, RATE = 8, 6, (256, 192), 6


def font(name, size):
    return ImageFont.truetype(str(FONTS / f"{name}.ttf"), size)


def paper(size, seed):
    """A sheet that has been folded, handled and kept."""
    rng = random.Random(seed)
    image = Image.new("RGB", size, PAPER)
    draw = ImageDraw.Draw(image, "RGBA")
    for _ in range(size[0] * size[1] // 300):
        x, y, shade = rng.randrange(size[0]), rng.randrange(size[1]), rng.choice((0, 255))
        draw.point((x, y), (shade, shade, shade, 26))
    for x in (size[0] // 3, size[0] * 2 // 3):
        draw.line((x, 0, x, size[1]), (90, 80, 60, 46), 2)
        draw.line((x + 2, 0, x + 2, size[1]), (255, 250, 235, 60), 1)
    draw.line((0, size[1] // 2, size[0], size[1] // 2), (90, 80, 60, 46), 2)
    return image


def hand(draw, points, colour, width, rng, wobble=2.0):
    """A line drawn by hand: short steps, each a little off."""
    path = []
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        steps = max(2, int(math.dist((ax, ay), (bx, by)) / 14))
        for step in range(steps):
            t = step / steps
            path.append((ax + (bx - ax) * t + rng.uniform(-wobble, wobble), ay + (by - ay) * t + rng.uniform(-wobble, wobble)))
    path.append(points[-1])
    draw.line(path, colour, width, joint="curve")


def ring(draw, x, y, radius, colour, width, rng):
    points = [(x + math.cos(a / 16 * math.tau) * radius, y + math.sin(a / 16 * math.tau) * radius) for a in range(18)]
    hand(draw, points, colour, width, rng, 1.0)


def lettering(image, position, text, size, colour, angle=0.0, face="BarlowSemiCondensed-Medium"):
    """Text centred on a point, turned a little."""
    used = font(face, size)
    box = used.getbbox(text)
    label = Image.new("RGBA", (box[2] + 12, box[3] + 12), (0, 0, 0, 0))
    ImageDraw.Draw(label).text((6, 4), text, font=used, fill=colour)
    label = label.rotate(angle, expand=True, resample=Image.Resampling.BICUBIC)
    image.paste(label, (int(position[0] - label.width / 2), int(position[1] - label.height / 2)), label)


def service_map():
    size = (1024, 768)
    rng = random.Random(11)
    image = paper(size, 1)
    draw = ImageDraw.Draw(image)
    for x in range(0, size[0], 64):
        draw.line((x, 0, x, size[1]), (208, 199, 174), 1)
    for y in range(0, size[1], 64):
        draw.line((0, y, size[0], y), (208, 199, 174), 1)
    # The company's roads, printed.
    roads = [
        ([(0, 520), (190, 500), (360, 430), (560, 410), (760, 330), (1024, 300)], 14),
        ([(420, 768), (440, 600), (470, 420), (520, 260), (500, 110), (540, 0)], 14),
        ([(0, 210), (180, 240), (330, 300), (470, 420)], 8),
        ([(560, 410), (690, 520), (860, 590), (1024, 610)], 8),
        ([(760, 330), (790, 200), (900, 90), (1024, 60)], 8),
        ([(190, 500), (230, 640), (210, 768)], 6),
        ([(180, 240), (150, 90), (210, 0)], 6),
        ([(860, 590), (840, 700), (880, 768)], 6),
        ([(520, 260), (660, 210), (790, 200)], 6),
    ]
    for points, width in roads:
        draw.line(points, GREEN, width + 4, joint="curve")
    for points, width in roads:
        draw.line(points, (240, 234, 214), width, joint="curve")
    for x, y in ((190, 500), (470, 420), (560, 410), (760, 330), (180, 240), (790, 200), (860, 590), (520, 260)):
        draw.rectangle((x - 7, y - 7, x + 7, y + 7), PAPER, INK, 2)
    draw.rectangle((24, 24, 434, 108), PAPER, GREEN, 3)
    lettering(image, (229, 52), "THE VALE TELEPHONE COMPANY", 30, GREEN, face="BarlowSemiCondensed-Bold")
    lettering(image, (229, 87), "YOUR VOICE IN THE VALE", 20, GREEN, face="ShareTechMono-Regular")
    lettering(image, (840, 742), "TO REPORT A FAULT, RING THE EXCHANGE", 18, FADED, face="ShareTechMono-Regular")
    # The house's additions, in pen.
    draw = ImageDraw.Draw(image)
    hx, hy = 512, 384
    hand(draw, [(hx - 26, hy + 22), (hx - 26, hy - 8), (hx, hy - 32), (hx + 26, hy - 8), (hx + 26, hy + 22), (hx - 26, hy + 22)], BLUE, 4, rng, 1.2)
    lettering(image, (hx + 78, hy - 6), "HERE", 32, BLUE, 4)
    lettering(image, (hx + 96, hy + 48), "PROVE IT", 23, PENCIL, 3)
    names = [((236, 178), "ORCHARD?", (330, 300), "14 miles", 5), ((772, 660), "SOUTH RELAY?", (650, 548), "3 days", -4), ((876, 166), "MILL LOCK?", (700, 280), "40 min", 3),
             ((120, 610), "THE TERRACE?", (300, 520), "9 miles", -3), ((650, 90), "NORTH STEPS?", (590, 210), "2 miles", 2), ((420, 690), "GOLDEN SANDS?", (448, 556), "a week", 3), ((924, 440), "GARAGE?", (730, 410), "ask Len", -2)]
    for (x, y), name, (dx, dy), distance, angle in names:
        draw = ImageDraw.Draw(image)
        ring(draw, x, y + 34, 9, BLUE, 3, rng)
        hand(draw, [(hx, hy), (dx, dy), (x, y + 34)], BLUE, 2, rng, 2.4)
        lettering(image, (x, y), name, 29, BLUE, angle)
        lettering(image, (dx, dy - 18), distance, 22, BLUE, angle * 2)
        hand(ImageDraw.Draw(image), [(dx - 34, dy - 13), (dx + 34, dy - 23)], RED, 3, rng, 1.4)
    image.save(OUTPUT / "map.png", optimize=True)


def survey():
    """Ivo's list of the poles: seven matchsticks, what was on each, and a hole in the paper."""
    size = (1024, 640)
    rng = random.Random(7)
    image = paper(size, 2)
    lettering(image, (210, 44), "NORTH STEPS LINE. S. WALKING.", 27, BLUE, 1)
    lettering(image, (846, 44), "DAY 11", 27, BLUE, -1)
    poles = [("horseshoe,", "upside down", "12.05"), ("all ivy", "", "12.20"), ("leans. chained", "to gatepost", "12.40"), ("bird box.", "curtain up", "14.35"), ("stile.", "one step gone", "14.50"), ("splits. 2 cups:", "white, blue", "15.10"), ("BURNT", "", "15.25")]
    draw = ImageDraw.Draw(image)
    left, step, foot, top = 78, 122, 330, 170
    for index, (first, second, time) in enumerate(poles):
        x = left + index * step
        lean = 26 if index == 2 else 0
        colour = INK if index == 6 else BLUE
        draw = ImageDraw.Draw(image)
        hand(draw, [(x - lean, foot), (x + lean, top)], colour, 9 if index == 6 else 5, rng, 1.2)
        hand(draw, [(x + lean - 22, top + 14), (x + lean + 22, top + 14)], colour, 4, rng, 1.0)
        if index < 6:
            following = 26 if index == 1 else 0
            hand(draw, [(x + lean, top + 6), (x + step / 2, top + 24), (x + step + following, top + 6)], BLUE, 2, rng, 1.0)
        lettering(image, (x, foot + 26), str(index + 1), 26, colour)
        lettering(image, (x, foot + 58), first, 18, BLUE, rng.uniform(-3, 3))
        lettering(image, (x, foot + 80), second, 18, BLUE, rng.uniform(-3, 3))
        lettering(image, (x, foot + 108), time, 18, PENCIL, rng.uniform(-3, 3))
    draw = ImageDraw.Draw(image)
    hand(draw, [(left + 2.35 * step, foot + 150), (left + 2.35 * step, foot + 170), (left + 2.95 * step, foot + 170), (left + 2.95 * step, foot + 150)], BLUE, 2, rng, 0.8)
    lettering(image, (left + 2.7 * step, foot + 192), "CAME BACK FOR GLOVES. LEFT AGAIN 14.10.", 21, BLUE, -1)
    # The eighth, rubbed out until the paper gave way.
    x = left + 7 * step + 6
    draw = ImageDraw.Draw(image, "RGBA")
    for _ in range(60):
        a, b = rng.uniform(-44, 44), rng.uniform(-90, 90)
        draw.line((x + a - 20, 250 + b + 7, x + a + 20, 250 + b - 7), (206, 196, 170, 120), 7)
    hand(draw, [(x, foot), (x + 1, top)], (150, 158, 176, 150), 3, rng, 1.4)
    hole = [(x + math.cos(a / 18 * math.tau) * rng.uniform(11, 20), 246 + math.sin(a / 18 * math.tau) * rng.uniform(20, 38)) for a in range(18)]
    draw.polygon([(a + 3, b + 3) for a, b in hole], (150, 138, 112, 255))
    draw.polygon(hole, (38, 34, 30, 255))
    image.save(OUTPUT / "survey.png", optimize=True)


def wallboard():
    """Red letters made of dots, on a board that hangs over forty desks."""
    size, pitch = (1024, 512), 8
    image = Image.new("RGB", size, (14, 13, 14))
    draw = ImageDraw.Draw(image)
    draw.rectangle((10, 10, 1013, 501), outline=(54, 52, 52), width=6)
    lit = Image.new("L", (size[0] // pitch, size[1] // pitch), 0)
    small = ImageDraw.Draw(lit)
    face = font("ShareTechMono-Regular", 14)
    for row, line in enumerate(("CALLS WAITING", "LONGEST WAIT", "124 DAYS", "11 HRS 22 MIN")):
        small.text((8, 4 + row * 14), line, font=face, fill=255)
    small.text((112, 4), "1", font=face, fill=255)
    # The clock at the end of it.
    small.text((86, 32), "15:02", font=face, fill=255)
    glow = Image.new("RGB", size, (0, 0, 0))
    shine = ImageDraw.Draw(glow)
    for y in range(3, lit.height - 3):
        for x in range(3, lit.width - 3):
            on = lit.getpixel((x, y)) > 105
            box = (x * pitch + 1, y * pitch + 1, x * pitch + pitch - 2, y * pitch + pitch - 2)
            draw.ellipse(box, (255, 46, 26) if on else (36, 17, 16))
            if on:
                shine.ellipse((box[0] - 6, box[1] - 6, box[2] + 6, box[3] + 6), (150, 14, 8))
    image = Image.blend(image, Image.composite(image, glow.filter(ImageFilter.GaussianBlur(9)), image.convert("L").point(lambda v: 255 if v > 60 else 90)), 0.75)
    ImageDraw.Draw(image).rectangle((664, 260, 1000, 374), outline=(74, 71, 71), width=7)
    image.save(OUTPUT / "wallboard.png", optimize=True)


def ticket():
    """A slip the size of a bus ticket."""
    size = (640, 900)
    rng = random.Random(64)
    image = Image.new("RGB", size, (24, 21, 19))
    slip = paper((500, 800), 5)
    draw = ImageDraw.Draw(slip)
    draw.rectangle((14, 14, 485, 785), outline=GREEN, width=3)
    lettering(slip, (250, 60), "VALE TELEPHONE COMPANY", 33, GREEN, face="BarlowSemiCondensed-Bold")
    lettering(slip, (250, 100), "CALL TICKET", 24, GREEN, face="ShareTechMono-Regular")
    fields = [("DATE", "9 Oct 64"), ("EXCHANGE", "Orchard 23"), ("WANTED", "St. Anne's"), ("MINUTES", "4"), ("OPERATOR", "I.H.")]
    for index, (name, value) in enumerate(fields):
        y = 176 + index * 84
        draw = ImageDraw.Draw(slip)
        draw.line((36, y + 30, 464, y + 30), GREEN, 2)
        lettering(slip, (98, y + 12), name, 21, GREEN, face="ShareTechMono-Regular")
        lettering(slip, (320, y + 4), value, 38, PENCIL, rng.uniform(-3, 3), face="BarlowSemiCondensed-Medium")
    draw = ImageDraw.Draw(slip)
    draw.rectangle((36, 612, 464, 762), outline=GREEN, width=2)
    lettering(slip, (74, 632), "DESK", 21, GREEN, face="ShareTechMono-Regular")
    stamp = Image.new("RGBA", (330, 130), (0, 0, 0, 0))
    mark = ImageDraw.Draw(stamp)
    mark.rounded_rectangle((8, 8, 321, 121), 14, outline=PURPLE + (215,), width=7)
    mark.text((44, 12), "NM-14", font=font("BarlowSemiCondensed-Bold", 90), fill=PURPLE + (215,))
    for _ in range(900):
        mark.point((rng.randrange(330), rng.randrange(130)), (0, 0, 0, 0))
    stamp = stamp.rotate(6, expand=True, resample=Image.Resampling.BICUBIC)
    slip.paste(stamp, (100, 612), stamp)
    slip = slip.convert("RGBA").rotate(-2.5, expand=True, resample=Image.Resampling.BICUBIC)
    image.paste(slip, ((size[0] - slip.width) // 2, (size[1] - slip.height) // 2), slip)
    image.save(OUTPUT / "ticket.png", optimize=True)


def chart():
    """The battery, by day: a slow slope, one drop, and a red line."""
    size = (1024, 560)
    rng = random.Random(54)
    image = paper(size, 6)
    draw = ImageDraw.Draw(image)
    left, right, volts = 96, 960, lambda v: 60 + (55 - v) / 16 * 420
    for day in range(0, 143, 7):
        x = left + (right - left) * day / 142
        draw.line((x, 50, x, 490), (206, 214, 196), 1)
    for v in range(40, 56):
        draw.line((left, volts(v), right, volts(v)), (206, 214, 196), 1)
        if v % 2 == 0:
            lettering(image, (60, volts(v) - 3), str(v), 20, PENCIL, face="ShareTechMono-Regular")
    draw = ImageDraw.Draw(image)
    draw.line((left, volts(42), right, volts(42)), RED, 3)
    lettering(image, (330, volts(42) + 20), "BELOW THIS THEY LET GO", 25, INK, 1)
    fall = lambda day: 54 - 9.4 * (day / 142) ** 0.92
    line = [(left + (right - left) * day / 142, volts(fall(day)) + rng.uniform(-1.2, 1.2)) for day in range(143)]
    party = 134
    x = line[party][0]
    draw = ImageDraw.Draw(image)
    draw.line(line[:party + 1] + [(x + 1, volts(41)), (x + 3, volts(fall(party)))] + line[party + 1:], BLUE, 3, joint="curve")
    lettering(image, (x - 40, volts(41) + 16), "00.50", 22, PENCIL, 3)
    for day, text in ((0, "0"), (50, "50"), (100, "100"), (142, "142")):
        lettering(image, (left + (right - left) * day / 142, 512), text, 20, PENCIL, face="ShareTechMono-Regular")
    lettering(image, (170, 32), "COMMON BATTERY. VOLTS.", 21, GREEN, face="ShareTechMono-Regular")
    image.save(OUTPUT / "chart.png", optimize=True)


def poster():
    """SMILE! THEY CAN HEAR IT. Two later hands have each added something."""
    scale = 3
    size = (384 * scale, 528 * scale)
    cream, teal, orange, brown, skin, blush = (238, 226, 196), (36, 112, 118), (222, 118, 52), (74, 46, 34), (232, 184, 150), (216, 128, 108)
    image = Image.new("RGB", size, teal)
    draw = ImageDraw.Draw(image)
    def at(*values):
        return tuple(value * scale for value in values)
    draw.rectangle(at(12, 12, 372, 516), outline=cream, width=3 * scale)
    draw.ellipse(at(52, 92, 332, 372), fill=orange)
    # Shoulders, a blouse with a bow, and a perm.
    draw.pieslice(at(62, 318, 322, 640), 180, 360, fill=cream)
    draw.rectangle(at(160, 290, 224, 346), fill=skin)
    draw.polygon(at(192, 350, 142, 332, 142, 378), fill=blush)
    draw.polygon(at(192, 350, 242, 332, 242, 378), fill=blush)
    draw.ellipse(at(182, 341, 202, 361), fill=(172, 82, 70))
    for angle in range(0, 360, 24):
        x, y = 192 + math.cos(math.radians(angle)) * 74, 196 + math.sin(math.radians(angle)) * 80
        if y < 262:
            draw.ellipse(at(x - 34, y - 34, x + 34, y + 34), fill=brown)
    draw.ellipse(at(124, 126, 260, 306), fill=skin)
    for x in range(132, 256, 22):
        draw.ellipse(at(x - 20, 112, x + 20, 158), fill=brown)
    for x in (160, 224):
        draw.arc(at(x - 19, 186, x + 19, 216), 200, 340, fill=brown, width=5 * scale)
        draw.ellipse(at(x - 7, 198, x + 7, 214), fill=brown)
        draw.arc(at(x - 23, 164, x + 23, 196), 210, 330, fill=brown, width=5 * scale)
        draw.ellipse(at(x - 25 if x < 192 else x - 3, 228, x + 3 if x < 192 else x + 25, 248), fill=(226, 160, 132))
    draw.arc(at(180, 206, 204, 240), 20, 160, fill=(190, 124, 100), width=3 * scale)
    draw.chord(at(152, 226, 232, 284), 8, 172, fill=(150, 44, 44))
    draw.chord(at(158, 236, 226, 268), 6, 174, fill=(250, 246, 236))
    # The headset, as issued.
    draw.arc(at(104, 100, 280, 300), 182, 358, fill=INK, width=8 * scale)
    draw.ellipse(at(98, 186, 130, 236), fill=INK)
    draw.line(at(114, 232, 128, 276, 164, 292), fill=INK, width=5 * scale, joint="curve")
    draw.ellipse(at(158, 283, 178, 301), fill=INK)
    # The moustache, in biro. Then the moustache's own headset, in a different biro.
    rng = random.Random(81)
    for _ in range(70):
        share = rng.random()
        side = rng.choice((-1, 1))
        x, y = 192 + side * share * 52, 246 - math.sin(share * math.pi) * 9 + share * share * -9
        draw.line(at(x, y - 7 * (1 - share * 0.6), x + side * 9, y + 6 * (1 - share * 0.6)), fill=(28, 38, 96), width=2 * scale)
    draw.arc(at(168, 220, 216, 262), 190, 350, fill=(26, 92, 50), width=3 * scale)
    draw.ellipse(at(163, 236, 173, 249), fill=(26, 92, 50))
    draw.ellipse(at(211, 236, 221, 249), fill=(26, 92, 50))
    draw.line(at(168, 248, 178, 257, 188, 257), fill=(26, 92, 50), width=2 * scale, joint="curve")
    lettering(image, at(192, 58), "SMILE!", 68 * scale, cream, face="BarlowSemiCondensed-Bold")
    draw = ImageDraw.Draw(image)
    draw.rectangle(at(12, 432, 372, 516), fill=orange)
    lettering(image, at(192, 470), "THEY CAN HEAR IT", 43 * scale, cream, face="BarlowSemiCondensed-Bold")
    image = image.resize((384, 528), Image.Resampling.LANCZOS)
    # Forty years by a window.
    Image.blend(image, Image.new("RGB", image.size, (196, 188, 162)), 0.16).save(OUTPUT / "poster-smile.png", optimize=True)


def photograph():
    """THE NIGHT DESK, 1964: fourteen look at the camera, and one looks past it."""
    scale = 2
    size = (640 * scale, 448 * scale)
    rng = random.Random(1964)
    image = Image.new("L", size, 66)
    draw = ImageDraw.Draw(image)
    def at(*values):
        return tuple(value * scale for value in values)
    # The board behind them.
    draw.rectangle(at(0, 60, 640, 250), fill=44)
    for x in range(0, 640, 46):
        draw.rectangle(at(x, 54, x + 5, 260), fill=30)
        for y in range(76, 200, 9):
            for hole in range(x + 11, x + 43, 7):
                draw.ellipse(at(hole, y, hole + 3, y + 3), fill=96)
    draw.rectangle(at(0, 48, 640, 60), fill=26)
    draw.rectangle(at(0, 330, 640, 448), fill=88)
    def person(x, y, build, dress, hair, style, turn=0.0, standing=True):
        draw.polygon(at(x - 25 * build, y + 122, x - 21 * build, y + 28, x - 8, y + 20, x + 8, y + 20, x + 21 * build, y + 28, x + 25 * build, y + 122), fill=dress)
        if standing:
            draw.polygon(at(x - 25 * build, y + 100, x + 25 * build, y + 100, x + 30 * build, y + 178, x - 30 * build, y + 178), fill=dress - 8)
            for foot in (-9, 9):
                draw.rectangle(at(x + foot - 4, y + 178, x + foot + 4, y + 214), fill=150)
                draw.ellipse(at(x + foot - 7, y + 210, x + foot + 7, y + 220), fill=22)
        draw.rectangle(at(x - 6, y + 8, x + 6, y + 26), fill=168)
        draw.polygon(at(x - 11, y + 24, x + 11, y + 24, x, y + 38), fill=214)
        if style == 0:
            draw.ellipse(at(x - 20, y - 27, x + 20, y + 10), fill=hair)
        elif style == 1:
            draw.ellipse(at(x - 17, y - 36, x + 17, y + 2), fill=hair)
        else:
            draw.ellipse(at(x - 19, y - 24, x + 19, y + 22), fill=hair)
        draw.ellipse(at(x - 13 + turn, y - 17, x + 13 + turn, y + 16), fill=rng.randrange(186, 208))
        draw.chord(at(x - 15 + turn * 0.6, y - 24, x + 15 + turn * 0.6, y + 2), 180, 360, fill=hair)
        for eye in (-5, 5):
            draw.ellipse(at(x + eye + turn * 1.6 - 1.6, y - 3, x + eye + turn * 1.6 + 1.6, y + 0.5), fill=48)
        draw.arc(at(x - 5 + turn * 1.6, y + 3, x + 5 + turn * 1.6, y + 10), 15, 165, fill=92, width=2 * scale)
        draw.arc(at(x - 17, y - 24, x + 17, y + 12), 190, 350, fill=20, width=2 * scale)
    for index in range(7):
        person(66 + index * 66, 112 + index % 2 * 4, 0.95, rng.choice((74, 96, 122, 138)), rng.choice((28, 44, 66, 118)), rng.randrange(3))
    for index in range(7):
        x = 40 + index * 70
        draw.rectangle(at(x - 28, 284, x + 28, 392), fill=40)
        person(x, 190, 1.0, rng.choice((80, 104, 128, 150)), rng.choice((28, 44, 66, 118)), rng.randrange(3), standing=False)
        draw.polygon(at(x - 26, 300, x + 26, 300, x + 30, 358, x - 30, 358), fill=70)
        for foot in (-9, 9):
            draw.rectangle(at(x + foot - 4, 356, x + foot + 4, 402), fill=156)
            draw.ellipse(at(x + foot - 7, 398, x + foot + 7, 408), fill=20)
    # The supervisor. Somebody she knows has just come in.
    person(566, 122, 1.12, 52, 92, 1, turn=6.0)
    draw.line(at(580, 98, 590, 118), fill=214, width=2 * scale)
    image = image.filter(ImageFilter.GaussianBlur(1.6)).resize((640, 448), Image.Resampling.LANCZOS)
    grain = Image.effect_noise(image.size, 26)
    image = Image.blend(image, grain, 0.10)
    tone = Image.merge("RGB", [image.point(lambda v, a=low, b=high: int(a + (b - a) * v / 255)) for low, high in ((28, 252), (21, 238), (16, 208))])
    frame = Image.new("RGB", (704, 528), (226, 217, 192))
    frame.paste(tone, (32, 28))
    lettering(frame, (352, 500), "THE NIGHT DESK, 1964", 27, INK, face="BarlowSemiCondensed-Medium")
    frame.save(OUTPUT / "night-desk-1964.png", optimize=True)


def clip(name, frames):
    date, hour, minute, second = CLIPS[name]
    rng = random.Random(name)
    sheet = Image.new("RGB", (FRAME[0] * COLUMNS, FRAME[1] * ROWS))
    small = font("ShareTechMono-Regular", 14)
    for index in range(COLUMNS * ROWS):
        frame = Image.open(frames / f"{name}-{index:02d}.png").convert("RGB").crop((70, 0, 497, 320)).resize(FRAME, Image.Resampling.BILINEAR)
        # An old sensor: little colour, lifted blacks, a green cast.
        grey = frame.convert("L").convert("RGB")
        frame = Image.blend(frame, grey, 0.62)
        frame = Image.merge("RGB", [channel.point(lambda v, g=gain: max(10, min(255, int((v - 22) * 1.45 * g)))) for channel, gain in zip(frame.split(), (0.93, 1.04, 0.95))])
        rain = Image.new("RGBA", FRAME, (0, 0, 0, 0))
        draw = ImageDraw.Draw(rain)
        for _ in range(46):
            x, y, length = rng.randrange(-10, FRAME[0]), rng.randrange(-20, FRAME[1]), rng.randrange(7, 22)
            draw.line((x, y, x - length * 0.14, y + length), (206, 219, 222, rng.randrange(34, 92)), 1)
        frame.paste(rain, (0, 0), rain)
        draw = ImageDraw.Draw(frame)
        total = second + index // RATE
        stamp = f"{date} {hour:02d}:{minute:02d}:{total:02d}"
        for text, x, y in (("MOTION DETECTED", 7, 5), (stamp, FRAME[0] - 7 - draw.textlength(stamp, small), FRAME[1] - 20), ("BACK STEPS", 7, FRAME[1] - 20)):
            draw.text((x + 1, y + 1), text, font=small, fill=(12, 16, 16))
            draw.text((x, y), text, font=small, fill=(226, 236, 222))
        sheet.paste(frame, (index % COLUMNS * FRAME[0], index // COLUMNS * FRAME[1]))
    # Fewer colours suit the camera and keep the sheet small.
    sheet.quantize(160, dither=Image.Dither.NONE).convert("RGB").save(OUTPUT / f"{name}.png", optimize=True)


def icon():
    """The front of the house at night: one lit door, one lit window, and the mast."""
    small = Image.new("RGB", (64, 64), (14, 18, 30))
    draw = ImageDraw.Draw(small)
    draw.rectangle((0, 55, 63, 63), fill=(9, 12, 20))
    draw.rectangle((9, 20, 54, 55), fill=(36, 46, 72))
    for x in range(9, 55, 9):
        draw.line((x, 20, x, 55), fill=(24, 31, 50))
    for x, y in ((12, 24), (30, 24), (39, 24), (12, 35), (21, 35), (48, 35)):
        draw.rectangle((x, y, x + 4, y + 6), fill=(20, 26, 43))
    draw.rectangle((21, 24, 25, 30), fill=(242, 196, 92))
    draw.rectangle((28, 40, 36, 55), fill=(255, 222, 140))
    draw.line((32, 40, 32, 55), fill=(190, 140, 70))
    draw.polygon([(27, 56), (37, 56), (43, 63), (21, 63)], fill=(96, 82, 62))
    draw.line((45, 11, 45, 20), fill=(72, 204, 189))
    for reach in (4, 8):
        draw.arc((45 - reach, 11 - reach, 45 + reach, 11 + reach), 200, 340, fill=(72, 204, 189))
    draw.point((45, 10), fill=(242, 107, 148))
    return small.resize((512, 512), Image.NEAREST)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--frames", type=Path, help="folder of frames from SeasonImages.RenderClips")
    arguments = parser.parse_args()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for draw in (service_map, survey, wallboard, ticket, chart, poster, photograph):
        draw()
    icon().save(ICON, optimize=True)
    if arguments.frames:
        for name in CLIPS:
            clip(name, arguments.frames)


if __name__ == "__main__":
    main()
