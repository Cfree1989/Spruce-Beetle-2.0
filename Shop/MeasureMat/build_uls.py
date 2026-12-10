"""Build Universal Laser Systems job files for the Measure mat.

Color mapping (common ULS / CorelDRAW print-driver defaults — rematch in UCP
if your shop uses different colors):

  RGB red   (255, 0, 0)   hairline  → Vector CUT
  RGB blue  (0, 0, 255)   hairline  → Vector SCORE / vector engrave
  RGB black (0, 0, 0)     bitmap    → Raster ENGRAVE

Outputs land in Fabrication/MeasureMat/uls/
"""

from pathlib import Path

import cv2
import ezdxf
import numpy as np
from ezdxf import units
from PIL import Image
from reportlab.lib.colors import Color, black, white
from reportlab.lib.units import inch
from reportlab.pdfgen import canvas

W, H = 30.0, 20.0
M = 2.0
INSET = 0.25
DPI = 300
MARKER_DPI = 500  # crisp ULS raster for 2 in markers

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "uls"
MARKERS_SRC = ROOT / "markers"

# ULS / Corel conventional RGB
CUT = (255, 0, 0)
SCORE = (0, 0, 255)

POCKETS = {
    0: (INSET, H - INSET - M),  # TL (PDF/SVG y-up for PDF; convert for raster)
    1: (W - INSET - M, H - INSET - M),
    2: (W - INSET - M, INSET),
    3: (INSET, INSET),
}


def dictionary():
    return cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_4X4_50)


def marker_image(mid: int, px: int) -> np.ndarray:
    return cv2.aruco.generateImageMarker(dictionary(), mid, px)


def write_marker_bitmaps():
    """1-bit BMPs — Universal rasters these cleanly."""
    folder = OUT / "markers_raster"
    folder.mkdir(parents=True, exist_ok=True)
    px = int(round(M * MARKER_DPI))
    for mid in range(4):
        arr = marker_image(mid, px)
        # Pure 1-bit black/white
        bw = Image.fromarray(arr).convert("1")
        path = folder / f"marker_{mid}_2in_{MARKER_DPI}dpi.bmp"
        bw.save(path)
        # Also PNG for Corel / Illustrator
        Image.fromarray(arr).convert("L").save(folder / f"marker_{mid}_2in_{MARKER_DPI}dpi.png")
        print("wrote", path.name)


def write_full_raster():
    """Full 30x20 in white panel with four black markers — raster-engrave job."""
    pw, ph = int(round(W * DPI)), int(round(H * DPI))
    canvas_img = np.full((ph, pw), 255, dtype=np.uint8)
    mpx = int(round(M * DPI))
    for mid, (x_in, y_in) in POCKETS.items():
        # Raster origin top-left; CAD y is up from bottom-left
        x0 = int(round(x_in * DPI))
        y0 = int(round((H - y_in - M) * DPI))
        mk = marker_image(mid, mpx)
        canvas_img[y0 : y0 + mpx, x0 : x0 + mpx] = mk

    img = Image.fromarray(canvas_img)
    png = OUT / f"measure_mat_full_raster_{DPI}dpi.png"
    tif = OUT / f"measure_mat_full_raster_{DPI}dpi.tif"
    bmp = OUT / f"measure_mat_full_raster_{DPI}dpi.bmp"
    img.save(png)
    img.save(tif, compression="tiff_lzw")
    img.convert("1").save(bmp)
    print("wrote", png.name, tif.name, bmp.name)


def write_dxf():
    """Vector cut + score only (place marker BMPs in Corel on MARKERS layer corners)."""
    doc = ezdxf.new("R2010")
    doc.units = units.IN
    doc.header["$INSUNITS"] = units.IN
    doc.header["$MEASUREMENT"] = 0
    for name, color in (("CUT", 1), ("SCORE", 5), ("MARKERS_PLACE", 8)):
        doc.layers.add(name, color=color)

    msp = doc.modelspace()

    def rect(layer, x, y, w, h):
        msp.add_lwpolyline(
            [(x, y), (x + w, y), (x + w, y + h), (x, y + h)],
            format="xy",
            close=True,
            dxfattribs={"layer": layer},
        )

    rect("CUT", 0, 0, W, H)
    # Board-zone score
    rect(
        "SCORE",
        INSET + M,
        INSET + M,
        W - 2 * (INSET + M),
        H - 2 * (INSET + M),
    )
    # Marker placement squares (score) — engrave bitmap inside these
    for mid, (x, y) in POCKETS.items():
        rect("MARKERS_PLACE", x, y, M, M)

    path = OUT / "measure_mat_uls_cut_score.dxf"
    doc.saveas(path)
    print("wrote", path.name)


def write_svg():
    """SVG with ULS stroke colors for CorelDRAW / Illustrator import."""
    def rgb(c):
        return f"rgb({c[0]},{c[1]},{c[2]})"

    lines = [
        '<?xml version="1.0" encoding="UTF-8"?>',
        f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
        f'width="{W}in" height="{H}in" viewBox="0 0 {W} {H}">',
        "  <!-- Universal Laser / Corel: red hairline=CUT, blue hairline=SCORE, black bitmap=RASTER -->",
        f'  <rect x="0" y="0" width="{W}" height="{H}" fill="none" '
        f'stroke="{rgb(CUT)}" stroke-width="0.001" data-uls="CUT"/>',
    ]
    bx = INSET + M
    by_svg = INSET + M  # SVG y-down: board zone top-left
    # Convert CAD board zone (y-up BL) to SVG (y-down TL of rect)
    # CAD board BL = (INSET+M, INSET+M); SVG y of top = H - (INSET+M) - height
    bw = W - 2 * (INSET + M)
    bh = H - 2 * (INSET + M)
    by = H - (INSET + M) - bh
    lines.append(
        f'  <rect x="{bx}" y="{by}" width="{bw}" height="{bh}" fill="none" '
        f'stroke="{rgb(SCORE)}" stroke-width="0.001" stroke-dasharray="0.1 0.05" data-uls="SCORE"/>'
    )

    # Embed markers as linked relative PNGs (also write absolute positions)
    for mid, (x_cad, y_cad) in POCKETS.items():
        x = x_cad
        y = H - y_cad - M  # SVG
        rel = f"markers_raster/marker_{mid}_2in_{MARKER_DPI}dpi.png"
        lines.append(
            f'  <image x="{x}" y="{y}" width="{M}" height="{M}" '
            f'xlink:href="{rel}" data-uls="RASTER" data-marker-id="{mid}"/>'
        )
        lines.append(
            f'  <rect x="{x}" y="{y}" width="{M}" height="{M}" fill="none" '
            f'stroke="{rgb(SCORE)}" stroke-width="0.001" data-uls="SCORE"/>'
        )

    lines.append("</svg>")
    path = OUT / "measure_mat_uls.svg"
    path.write_text("\n".join(lines), encoding="utf-8")
    print("wrote", path.name)


def write_pdf():
    """Print-ready PDF: red cut, blue score, embedded black marker rasters."""
    path = OUT / "measure_mat_uls.pdf"
    c = canvas.Canvas(str(path), pagesize=(W * inch, H * inch))
    c.setTitle("Spruce Beetle Measure Mat — Universal Laser")
    c.setAuthor("Spruce Beetle")

    # Cut outline — hairline red
    c.setStrokeColor(Color(1, 0, 0))
    c.setLineWidth(0.001 * inch)
    c.rect(0, 0, W * inch, H * inch, stroke=1, fill=0)

    # Board zone score — hairline blue
    c.setStrokeColor(Color(0, 0, 1))
    c.setDash(3, 2)
    bx = (INSET + M) * inch
    by = (INSET + M) * inch
    bw = (W - 2 * (INSET + M)) * inch
    bh = (H - 2 * (INSET + M)) * inch
    c.rect(bx, by, bw, bh, stroke=1, fill=0)
    c.setDash()

    # Markers: draw as images (black) + blue placement square
    marker_dir = OUT / "markers_raster"
    for mid, (x, y) in POCKETS.items():
        img_path = marker_dir / f"marker_{mid}_2in_{MARKER_DPI}dpi.png"
        c.drawImage(
            str(img_path),
            x * inch,
            y * inch,
            width=M * inch,
            height=M * inch,
            mask="auto",
            preserveAspectRatio=True,
            anchor="sw",
        )
        c.setStrokeColor(Color(0, 0, 1))
        c.setLineWidth(0.001 * inch)
        c.rect(x * inch, y * inch, M * inch, M * inch, stroke=1, fill=0)

    c.showPage()
    c.save()
    print("wrote", path.name)


def write_readme():
    text = f"""# Universal Laser — Measure mat

Job size: **{W:.0f} × {H:.0f} in** panel · four **{M:.2f} in** ArUco markers (DICT_4X4_50, IDs 0–3).

## Files to use

| File | Role |
|---|---|
| `measure_mat_uls.pdf` | Preferred: open in CorelDRAW / Illustrator → **Print** to Universal driver |
| `measure_mat_uls.svg` | Alternate import into Corel |
| `measure_mat_uls_cut_score.dxf` | Vectors only; place `markers_raster/*.bmp` in the four squares |
| `measure_mat_full_raster_{DPI}dpi.bmp` | Whole-face raster engrave (if panel outline is already cut) |
| `markers_raster/marker_N_2in_{MARKER_DPI}dpi.bmp` | Individual 1-bit marker rasters |

## Color mapping (set in UCP / print driver)

These match common Universal Lab defaults. **Check your shop’s swatch** and rematch if needed.

| Color | RGB | Geometry | Suggested mode |
|---|---|---|---|
| Red hairline | 255, 0, 0 | Outer 30×20 rectangle | **Vector Cut** |
| Blue hairline | 0, 0, 255 | Board-zone + marker squares | **Vector Score** (light) |
| Black bitmap | 0, 0, 0 | Marker patterns | **Raster Engrave** |

Hairlines must be **0.001 in** (or Corel “Hairline”). Thicker red strokes may engrave instead of cut.

## CorelDRAW → Universal workflow

1. Material: white acrylic or flat-white-painted sheet that fits a **{W:.0f}×{H:.0f} in** bed (tile if smaller).
2. File → Open `measure_mat_uls.pdf` (or import SVG).
3. Confirm page size is exactly {W:.0f} × {H:.0f} in, scale 100%.
4. File → Print → select your **Universal** printer / UCP.
5. In UCP: red → cut through, blue → light score, black raster → engrave (enough power for strong black, not so much it widens the cells).
6. After the job, measure each black marker square: **{M:.2f} ± 0.02 in**.

## Marker IDs (looking down on the panel)

```
0 (TL) -------------------- 1 (TR)
 |                            |
 |        board zone          |
 |                            |
3 (BL) -------------------- 2 (BR)
```

## Notes

- Engrave the marker **faces**; do not cut the marker squares out as holes.
- White face + black engrave (or black engrave on light acrylic) is required for ArUco.
- If the bed is smaller than 30×20, cut/engrave in tiles or shrink the panel but keep markers at **{M:.2f} in** and the same corner IDs.
- Regenerate this folder: `python build_uls.py` from `Fabrication/MeasureMat`.
"""
    path = OUT / "README.md"
    path.write_text(text, encoding="utf-8")
    print("wrote", path.name)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    write_marker_bitmaps()
    write_full_raster()
    write_dxf()
    write_svg()
    write_pdf()
    write_readme()
    print("ULS package ready in", OUT)


if __name__ == "__main__":
    main()
