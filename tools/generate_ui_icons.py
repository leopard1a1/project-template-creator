"""Generate crisp navigation and template icons as embedded PNG resources."""

from pathlib import Path
import math
from PIL import Image, ImageDraw, ImageFont

SIZE = 128
SS = 4
N = SIZE * SS
NORMAL = (70, 83, 77, 255)
ACTIVE = (13, 148, 108, 255)


def canvas():
    return Image.new("RGBA", (N, N), (0, 0, 0, 0))


def line(draw, pts, color, width=11):
    w = width * SS
    draw.line([(int(x * SS), int(y * SS)) for x, y in pts], fill=color, width=w, joint="curve")
    r = w // 2
    for x, y in (pts[0], pts[-1]):
        draw.ellipse([x * SS - r, y * SS - r, x * SS + r, y * SS + r], fill=color)


def rounded(draw, box, radius, color, width=10):
    draw.rounded_rectangle([v * SS for v in box], radius=radius * SS, outline=color, width=width * SS)


def save(image, directory, name):
    icon_dir = directory / "assets" / "ui-icons"
    icon_dir.mkdir(parents=True, exist_ok=True)
    image.resize((SIZE, SIZE), Image.Resampling.LANCZOS).save(icon_dir / (name + ".png"))


def plus(draw, color):
    line(draw, [(64, 26), (64, 102)], color, 13)
    line(draw, [(26, 64), (102, 64)], color, 13)


def library(draw, color):
    for x in (20, 70):
        for y in (20, 70):
            rounded(draw, (x, y, x + 38, y + 38), 9, color, 10)


def help_icon(draw, color):
    draw.ellipse([18 * SS, 18 * SS, 110 * SS, 110 * SS], outline=color, width=10 * SS)
    font_path = Path("C:/Windows/Fonts/segoeui.ttf")
    font = ImageFont.truetype(str(font_path), 64 * SS)
    text = "?"
    box = draw.textbbox((0, 0), text, font=font)
    w, h = box[2] - box[0], box[3] - box[1]
    draw.text(((N - w) / 2 - box[0], (N - h) / 2 - box[1] - 2 * SS), text, font=font, fill=color)


def settings(draw, color):
    center = N / 2
    points = []
    for i in range(32):
        angle = -math.pi / 2 + i * 2 * math.pi / 32
        if i % 4 == 0:
            radius = 52 * SS
        elif i % 4 == 1:
            radius = 43 * SS
        elif i % 4 == 2:
            radius = 38 * SS
        else:
            radius = 43 * SS
        points.append((center + math.cos(angle) * radius, center + math.sin(angle) * radius))
    draw.polygon(points, fill=color)
    r = 19 * SS
    draw.ellipse([center - r, center - r, center + r, center + r], fill=(0, 0, 0, 0))


def sparkle(draw, color):
    def star(cx, cy, outer, inner):
        pts = []
        for i in range(8):
            angle = -math.pi / 2 + i * math.pi / 4
            radius = outer if i % 2 == 0 else inner
            pts.append(((cx + math.cos(angle) * radius) * SS, (cy + math.sin(angle) * radius) * SS))
        draw.polygon(pts, fill=color)
    star(52, 66, 38, 9)
    star(92, 34, 22, 6)
    star(96, 88, 17, 5)


def video(draw, color):
    rounded(draw, (16, 28, 88, 100), 14, color, 10)
    draw.polygon([(49 * SS, 46 * SS), (49 * SS, 82 * SS), (75 * SS, 64 * SS)], fill=color)
    line(draw, [(94, 50), (116, 34), (116, 94), (94, 78)], color, 10)


def folder(draw, color):
    line(draw, [(18, 42), (18, 98), (106, 98), (106, 44), (66, 44), (55, 30), (18, 30), (18, 42)], color, 10)


def stacked(draw, color):
    rounded(draw, (28, 18, 92, 104), 14, color, 10)
    line(draw, [(12, 44), (12, 112), (78, 112)], color, 10)
    line(draw, [(48, 44), (74, 44)], color, 9)
    line(draw, [(48, 62), (68, 62)], color, 9)


def main():
    directory = Path(__file__).resolve().parent.parent
    for suffix, color in (("normal", NORMAL), ("active", ACTIVE)):
        image = canvas(); plus(ImageDraw.Draw(image), color); save(image, directory, "nav_create_" + suffix)
        image = canvas(); library(ImageDraw.Draw(image), color); save(image, directory, "nav_library_" + suffix)
        image = canvas(); help_icon(ImageDraw.Draw(image), color); save(image, directory, "nav_help_" + suffix)
        image = canvas(); settings(ImageDraw.Draw(image), color); save(image, directory, "nav_settings_" + suffix)
    image = canvas(); sparkle(ImageDraw.Draw(image), ACTIVE); save(image, directory, "tile_ai")
    image = canvas(); video(ImageDraw.Draw(image), ACTIVE); save(image, directory, "tile_video")
    image = canvas(); folder(ImageDraw.Draw(image), ACTIVE); save(image, directory, "tile_folder")
    image = canvas(); stacked(ImageDraw.Draw(image), ACTIVE); save(image, directory, "tile_template")
    print("Generated UI icons in", directory / "assets" / "ui-icons")


if __name__ == "__main__":
    main()
