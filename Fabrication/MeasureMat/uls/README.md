# Universal Laser — Measure mat

Job size: **30 × 20 in** panel · four **2.00 in** ArUco markers (DICT_4X4_50, IDs 0–3).

## Files to use

| File | Role |
|---|---|
| **`measure_mat_uls.3dm`** | **Preferred for this shop:** open in Rhino → Print to Universal |
| `measure_mat_uls.pdf` | CorelDRAW / Illustrator → Print to Universal |
| `measure_mat_uls.svg` | Alternate import into Corel |
| `measure_mat_uls_cut_score.dxf` | Vectors only; place `markers_raster/*.bmp` in the four squares |
| `measure_mat_full_raster_300dpi.bmp` | Whole-face raster engrave (if panel outline is already cut) |
| `markers_raster/marker_N_2in_500dpi.bmp` | Individual 1-bit marker rasters |

## Rhino → Universal

1. Open `measure_mat_uls.3dm` (units = **inches**).
2. Turn **NOTES** layer off.
3. Layers: **CUT** (red) = vector cut, **SCORE** (blue) = vector score, **ENGRAVE** (black solid hatches) = raster engrave.
4. File → Print → Universal printer / UCP. Map layer colors the same way your shop always does for ULS.
5. After cutting, measure each marker’s outer black square: **2.00 ± 0.02 in**.

ENGRAVE has closed curves for each black ArUco cell (plus meshes for display). If your Universal print path needs hatches: select ENGRAVE curves → `_Hatch` → Solid → then Print. Or place `markers_raster/*.bmp` as PictureFrames in the four SCORE frames.

## Color mapping (set in UCP / print driver)

These match common Universal Lab defaults. **Check your shop’s swatch** and rematch if needed.

| Color | RGB | Geometry | Suggested mode |
|---|---|---|---|
| Red hairline | 255, 0, 0 | Outer 30×20 rectangle | **Vector Cut** |
| Blue hairline | 0, 0, 255 | Board-zone + marker squares | **Vector Score** (light) |
| Black bitmap | 0, 0, 0 | Marker patterns | **Raster Engrave** |

Hairlines must be **0.001 in** (or Corel “Hairline”). Thicker red strokes may engrave instead of cut.

## CorelDRAW → Universal workflow

1. Material: white acrylic or flat-white-painted sheet that fits a **30×20 in** bed (tile if smaller).
2. File → Open `measure_mat_uls.pdf` (or import SVG).
3. Confirm page size is exactly 30 × 20 in, scale 100%.
4. File → Print → select your **Universal** printer / UCP.
5. In UCP: red → cut through, blue → light score, black raster → engrave (enough power for strong black, not so much it widens the cells).
6. After the job, measure each black marker square: **2.00 ± 0.02 in**.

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
- If the bed is smaller than 30×20, cut/engrave in tiles or shrink the panel but keep markers at **2.00 in** and the same corner IDs.
- Regenerate this folder: `python build_uls.py` from `Fabrication/MeasureMat`.
