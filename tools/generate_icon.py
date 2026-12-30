"""Generate the Project Template Creator icon (developer tool only)."""

from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

CANVAS = 1024
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def background():
    start = np.array([10, 116, 132], dtype=np.float32)
    end = np.array([79, 70, 229], dtype=np.float32)
    x = np.linspace(0.0, 1.0, CANVAS, dtype=np.float32)[None, :]
    y = np.linspace(0.0, 1.0, CANVAS, dtype=np.float32)[:, None]
    t = 0.55 * x + 0.45 * y
    rgb = start[None, None, :] + (end - start)[None, None, :] * t[:, :, None]
    data = np.zeros((CANVAS, CANVAS, 4), dtype=np.uint8)
    data[:, :, :3] = np.clip(rgb, 0, 255).astype(np.uint8)
    data[:, :, 3] = 255
    image = Image.fromarray(data, "RGBA")
    mask = Image.new("L", (CANVAS, CANVAS), 0)
    ImageDraw.Draw(mask).rounded_rectangle([32, 32, 992, 992], radius=226, fill=255)
    image.putalpha(mask)
    return image


def draw():
    image = background()
    draw = ImageDraw.Draw(image)
    # Back cards: stacked templates.
    draw.rounded_rectangle([236, 176, 780, 756], radius=76, fill=(199, 242, 244, 255))
    draw.rounded_rectangle([312, 230, 856, 812], radius=76, fill=(226, 239, 255, 255))
    # Front card.
    draw.rounded_rectangle([184, 302, 744, 862], radius=84, fill=(255, 255, 255, 255))
    # Header band and content blocks.
    draw.rounded_rectangle([184, 302, 744, 456], radius=84, fill=(15, 118, 110, 255))
    draw.rectangle([184, 388, 744, 456], fill=(15, 118, 110, 255))
    # Simple folder and document marks on the card.
    draw.rounded_rectangle([252, 512, 366, 566], radius=18, fill=(245, 158, 11, 255))
    draw.rounded_rectangle([252, 550, 472, 706], radius=36, fill=(245, 158, 11, 255))
    draw.rounded_rectangle([508, 534, 676, 574], radius=18, fill=(51, 65, 85, 255))
    draw.rounded_rectangle([508, 608, 676, 648], radius=18, fill=(148, 163, 184, 255))
    draw.rounded_rectangle([252, 758, 676, 794], radius=18, fill=(148, 163, 184, 255))
    return image


def main():
    assets = Path(__file__).resolve().parent.parent / "assets"
    assets.mkdir(parents=True, exist_ok=True)
    master = draw()
    master.resize((256, 256), Image.Resampling.LANCZOS).save(assets / "app-icon-256.png")
    master.save(assets / "app.ico", format="ICO", sizes=[(s, s) for s in SIZES])
    print("Generated:", assets / "app.ico")


if __name__ == "__main__":
    main()
