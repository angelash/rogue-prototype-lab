"""Normalize the selected 5 × 5 source image and embed the atlas in index.html."""

import base64
from collections import deque
from io import BytesIO
from pathlib import Path
import re

from PIL import Image, ImageChops, ImageFilter


ROOT = Path(__file__).resolve().parent
SOURCE = ROOT / "ingredient-sheet-7c91bd.png"
HTML = ROOT.parent / "index.html"
GRID = 5
TILE = 192


def cut_sprite(tile):
    """Keep significant neighboring pixels while removing stray isolated flecks."""
    alpha = tile.getchannel("A")
    width, height = alpha.size
    pixels = alpha.tobytes()
    marked = bytearray(len(pixels))
    kept = bytearray(len(pixels))
    for origin, value in enumerate(pixels):
        if marked[origin] or value < 52:
            continue
        pending = deque([origin])
        marked[origin] = 1
        component = []
        while pending:
            point = pending.popleft()
            component.append(point)
            x = point % width
            y = point // width
            adjacent = []
            if x > 0:
                adjacent.append(point - 1)
            if x + 1 < width:
                adjacent.append(point + 1)
            if y > 0:
                adjacent.append(point - width)
            if y + 1 < height:
                adjacent.append(point + width)
            for neighbor in adjacent:
                if not marked[neighbor] and pixels[neighbor] >= 52:
                    pending.append(neighbor)
                    marked[neighbor] = 1
        if len(component) >= width * height * .008:
            for point in component:
                kept[point] = 255
    mask = Image.frombytes("L", (width, height), bytes(kept)).filter(ImageFilter.MaxFilter(3))
    tile.putalpha(ImageChops.multiply(alpha, mask))
    bounds = tile.getbbox()
    if not bounds:
        raise ValueError("A sprite cell has no usable silhouette")
    cropped = tile.crop(bounds)
    cropped.thumbnail((TILE - 16, TILE - 16), Image.Resampling.LANCZOS)
    return cropped


def pack():
    with Image.open(SOURCE) as original:
        image = original.convert("RGBA")
    atlas = Image.new("RGBA", (TILE * GRID, TILE * GRID))
    for row in range(GRID):
        for column in range(GRID):
            left = round(image.width * column / GRID)
            if (row, column) == (4, 4):
                # The tilted photo frame crosses the source cell line.
                left -= 14
            bounds = (
                left,
                round(image.height * row / GRID),
                round(image.width * (column + 1) / GRID),
                round(image.height * (row + 1) / GRID),
            )
            sprite = cut_sprite(image.crop(bounds))
            x = column * TILE + (TILE - sprite.width) // 2
            y = row * TILE + (TILE - sprite.height) // 2
            atlas.alpha_composite(sprite, (x, y))
    with BytesIO() as buffer:
        atlas.save(buffer, "WEBP", quality=88, method=6)
        return buffer.getvalue()


if __name__ == "__main__":
    asset = pack()
    payload = base64.b64encode(asset).decode("ascii")
    html, count = re.subn(
        r'(--sheet: url\("data:image/webp;base64,)[^"]*("\);)',
        lambda match: match[1] + payload + match[2],
        HTML.read_text(encoding="utf-8"),
    )
    if count != 1:
        raise ValueError("Expected one inline sprite atlas")
    HTML.write_text(html, encoding="utf-8", newline="\n")
    print(f"Packed {GRID * GRID} sprites, {len(asset):,} bytes")
