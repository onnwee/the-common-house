# /// script
# requires-python = ">=3.11"
# dependencies = ["pillow==12.0.0"]
# ///
"""Draws the season's pictures: the service-area map, two line diagrams, the clip sheets, and the icon.

    uv run tools/season/draw_images.py                 # the map and the diagrams
    uv run tools/season/draw_images.py --frames DIR    # also the clips, from frames rendered in Unity

CommonHouse.Editor.SeasonImages.RenderClips writes the frames. Every picture repeats what the
source's text already says; none of them holds a clue of its own.
"""

import argparse
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets/CommonHouse/House/Resources/Images"
ICON = ROOT / "Assets/CommonHouse/Interface/icon.png"
FONTS = ROOT / "Assets/CommonHouse/Interface/Resources/Fonts"
PAPER, INK, FADED, BLUE, RED = (226, 217, 192), (43, 46, 52), (150, 143, 124), (38, 74, 148), (176, 58, 44)
CLIPS = {
    # Frames, and what the camera's own clock claimed. MD-V02 and MD-V03 share one event.
    "md-v01": ("03-11", 2, 14, 7),
    "md-v02": ("03-19", 17, 42, 20),
    "md-v03": ("03-19", 17, 42, 27),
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
        draw.line(points, FADED, width + 4, joint="curve")
    for points, width in roads:
        draw.line(points, (240, 234, 214), width, joint="curve")
    for x, y in ((190, 500), (470, 420), (560, 410), (760, 330), (180, 240), (790, 200), (860, 590), (520, 260)):
        draw.rectangle((x - 7, y - 7, x + 7, y + 7), PAPER, INK, 2)
    draw.rectangle((24, 24, 336, 108), PAPER, INK, 3)
    lettering(image, (180, 52), "SERVICE AREA 4", 34, INK, face="BarlowSemiCondensed-Bold")
    lettering(image, (180, 87), "LINE MAINTENANCE  SHEET 2 OF 6", 18, INK, face="ShareTechMono-Regular")
    lettering(image, (840, 742), "FOR FAULTS CALL THE SERVICE OFFICE", 18, FADED, face="ShareTechMono-Regular")
    # The house's additions, in pen.
    draw = ImageDraw.Draw(image)
    hx, hy = 512, 384
    hand(draw, [(hx - 26, hy + 22), (hx - 26, hy - 8), (hx, hy - 32), (hx + 26, hy - 8), (hx + 26, hy + 22), (hx - 26, hy + 22)], BLUE, 4, rng, 1.2)
    lettering(image, (hx + 78, hy - 6), "HERE", 32, BLUE, 4)
    lettering(image, (hx + 62, hy + 62), "MORE OR LESS", 21, BLUE, 3)
    names = [((236, 178), "ORCHARD?", (320, 330), "14 km", 5), ((772, 660), "SOUTH RELAY?", (650, 548), "3 days", -4), ((876, 166), "MILL LOCK?", (700, 280), "40 min", 3), ((120, 610), "THE TERRACE?", (300, 520), "9 km", -3), ((650, 90), "NORTH STEPS?", (590, 210), "2 km", 2)]
    for (x, y), name, (dx, dy), distance, angle in names:
        draw = ImageDraw.Draw(image)
        ring(draw, x, y + 34, 9, BLUE, 3, rng)
        hand(draw, [(hx, hy), (dx, dy), (x, y + 34)], BLUE, 2, rng, 2.4)
        lettering(image, (x, y), name, 29, BLUE, angle)
        lettering(image, (dx, dy - 18), distance, 22, BLUE, angle * 2)
        hand(ImageDraw.Draw(image), [(dx - 34, dy - 13), (dx + 34, dy - 23)], RED, 3, rng, 1.4)
    image.save(OUTPUT / "map.png", optimize=True)


def end_post(draw, x, y, colour):
    draw.ellipse((x - 26, y - 26, x + 26, y + 26), outline=colour, width=5)
    draw.ellipse((x - 7, y - 7, x + 7, y + 7), fill=colour)


def dashes(draw, start, end, y, colour, width, dash, gap):
    x = start
    while x < end:
        draw.line((x, y, min(end, x + dash), y), colour, width)
        x += dash + gap


def survey():
    """The crew's drawing: one run, a break, and then less and less."""
    image = paper((1024, 512), 2)
    draw = ImageDraw.Draw(image)
    lettering(image, (250, 52), "SERVICE RUN, AS WALKED", 34, INK, face="BarlowSemiCondensed-Bold")
    draw.line((100, 270, 520, 270), INK, 8)
    end_post(draw, 100, 270, INK)
    end_post(draw, 520, 270, INK)
    for x in range(160, 500, 56):
        draw.line((x, 258, x, 282), INK, 3)
    lettering(image, (104, 330), "STAFFED", 24, INK)
    lettering(image, (520, 330), "STAFFED", 24, INK)
    lettering(image, (310, 226), "ONE UNBROKEN RUN", 24, INK)
    lettering(image, (310, 312), "about 600 m", 22, BLUE, 2)
    # The gap, marked by itself.
    for x in (596, 676):
        draw.line((x, 225, x, 315), RED, 6)
    lettering(image, (636, 196), "BREAK", 28, RED, face="BarlowSemiCondensed-Bold")
    lettering(image, (636, 344), "not crossed", 22, BLUE, 3)
    dashes(draw, 700, 800, 270, INK, 5, 16, 14)
    dashes(draw, 806, 880, 270, FADED, 4, 7, 20)
    lettering(image, (820, 226), "NOT WALKED", 22, FADED)
    lettering(image, (806, 474), "DISTANCES ARE LOCAL ESTIMATES", 20, FADED, face="ShareTechMono-Regular")
    image.save(OUTPUT / "survey.png", optimize=True)


def proposal():
    """The plan: the same run, and a line nobody has walked, all drawn with the same ruler."""
    size = (1024, 512)
    green, deep = (126, 214, 166), (12, 30, 27)
    image = Image.new("RGB", size, deep)
    draw = ImageDraw.Draw(image)
    for x in range(0, size[0], 32):
        draw.line((x, 0, x, size[1]), (17, 41, 36), 1)
    for y in range(0, size[1], 32):
        draw.line((0, y, size[0], y), (17, 41, 36), 1)
    mono = "ShareTechMono-Regular"
    lettering(image, (240, 50), "MAINTENANCE PLAN  LINK 1-3", 28, green, face=mono)
    lettering(image, (880, 50), "ENVELOPE NM-14", 20, green, face=mono)
    draw = ImageDraw.Draw(image)
    stops = (110, 330, 550, 900)
    draw.line((stops[0], 270, stops[-1], 270), green, 7)
    for x in stops:
        draw.rectangle((x - 20, 250, x + 20, 290), deep, green, 5)
    for (left, right), title, state in zip(zip(stops, stops[1:]), ("LINK 1", "LINK 2", "LINK 3"), ("INSPECTED", "INSPECTED", "COMPLETE")):
        lettering(image, ((left + right) / 2, 220), title, 24, green, face=mono)
        lettering(image, ((left + right) / 2, 320), state, 24, green, face=mono)
    lettering(image, (725, 366), "REF: SERVICE TABLE 4", 20, green, face=mono)
    lettering(image, (900, 410), "ALL OTHER ROUTES", 20, green, face=mono)
    lettering(image, (264, 470), "STATUS: READY FOR ACKNOWLEDGEMENT", 20, green, face=mono)
    image.save(OUTPUT / "proposal.png", optimize=True)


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
    service_map()
    survey()
    proposal()
    icon().save(ICON, optimize=True)
    if arguments.frames:
        for name in CLIPS:
            clip(name, arguments.frames)


if __name__ == "__main__":
    main()
