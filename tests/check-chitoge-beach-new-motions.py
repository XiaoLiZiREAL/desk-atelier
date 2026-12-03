#!/usr/bin/env python3
"""Check candidate beach wardrobe sheets before integrating or publishing."""
from argparse import ArgumentParser
from hashlib import sha256
from pathlib import Path
from PIL import Image

def check(path, columns, rows, indexes, distinct):
    if not path.is_file():
        return f"missing {path.name}"
    with Image.open(path) as png:
        target = (192 * columns, 208 * rows)
        if png.size != target or png.mode != "RGBA":
            return f"{path.name}: expected {target} RGBA; got {png.size} {png.mode}"
        seen = set()
        for i in indexes:
            x, y = i % columns * 192, i // columns * 208
            cel = png.crop((x, y, x + 192, y + 208))
            bbox = cel.getchannel("A").getbbox()
            if not bbox or bbox == (0, 0, 192, 208):
                return f"{path.name}: blank/clipped frame {i}"
            seen.add(sha256(cel.tobytes()).digest())
        if len(seen) < distinct:
            return f"{path.name}: only {len(seen)} distinct cels; need {distinct}"
    return None

parser = ArgumentParser()
parser.add_argument("--assets", type=Path, default=Path(__file__).resolve().parents[1] / "src/assets")
assets = parser.parse_args().assets
failed = 0
for ward in ("chitoge-beach-covered", "chitoge-beach-open"):
    specs = {
        "side and rise": [(f"window-lounge-{ward}.png", 7, 3, range(10), 10)],
        "gaze": [(f"{ward}.png", 8, 11, range(72, 88), 16)],
        "window peek": [(f"window-hide-{ward}-crouch.png", 1, 1, range(1), 1)],
    }
    for motion, sheets in specs.items():
        errors = list(filter(None, (check(assets / f, cols, rows, cells, n) for f, cols, rows, cells, n in sheets)))
        failed += bool(errors)
        print(f"{ward}: {motion}: " + ("; ".join(errors) if errors else "structural checks passed"))
print(f"{6-failed}/6 structurally ready. Review likeness, motion and app playback separately.")
raise SystemExit(bool(failed))
