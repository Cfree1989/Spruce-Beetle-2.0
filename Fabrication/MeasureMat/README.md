# Measure calibration mat

Fixed white mat with four 2.00 in ArUco markers at the corners — same idea as the upcycling-timber station, sized for Spruce Beetle **Measure** (`DICT_4X4_50`, IDs 0–3, `MarkerInches = 2.0`).

## Deliverables

| File | Use |
|---|---|
| [`uls/measure_mat_uls.3dm`](uls/measure_mat_uls.3dm) | **Rhino → Universal Laser** (preferred for this shop) |
| [`uls/`](uls/) | PDF / SVG / DXF / rasters too — see `uls/README.md` |
| [`Fusion/MeasureMat/`](../Fusion/MeasureMat/) | Run in Fusion → save the resulting document as your `.f3d` |
| [`measure_mat_30x20in.dxf`](measure_mat_30x20in.dxf) | Import into Fusion (Insert → DXF) or send to laser/CNC |
| [`measure_mat_30x20in.svg`](measure_mat_30x20in.svg) | Plotter / laser / preview |
| [`markers/marker_*_exact_2in.png`](markers/) | Print at 300 DPI, 100% scale — black square must be **2.00 in** |

## Dimensions

| | inches | mm |
|---|---:|---:|
| Mat overall | 30.00 × 20.00 × 0.25 | 762 × 508 × 6.4 |
| Marker square | 2.00 × 2.00 | 50.8 × 50.8 |
| Edge inset to marker outer edge | 0.25 | 6.4 |
| Outer marker-corner span | **29.50 × 19.50** | 749.3 × 495.3 |
| Inner board zone | 25.50 × 15.50 | 647.7 × 393.7 |

Marker placement (looking down on the mat):

```
0 (TL) -------------------- 1 (TR)
 |                            |
 |        board zone          |
 |                            |
3 (BL) -------------------- 2 (BR)
```

## Make the Fusion file

Fusion does not ship a ready `.f3d` in this repo. Generate it once:

1. Open Fusion → **Utilities → Scripts and Add-Ins**.
2. Scripts tab → **+** → add the folder `Fabrication/Fusion/MeasureMat`.
3. Select **MeasureMat** → **Run**.
4. Save the new document (e.g. `MeasureMat_30x20in.f3d`).

Or insert a DXF (use the geometry file if Insert fails):

1. New Design → click the **XY** origin plane.
2. **Insert → Insert DXF** (not “Insert SVG”).
3. Pick **`measure_mat_30x20in_geometry.dxf`** first (polylines only — most reliable).
   Fallback: `measure_mat_30x20in.dxf` (includes ID labels).
4. In the dialog set **Units = inches**, one sketch, layers as-is → OK.
5. Extrude the outer 30×20 rectangle **0.25 in**.
6. Extrude-cut the four 2.00 in corner squares **0.02 in** deep.

If Insert still fails, run the Fusion script instead (`Fabrication/Fusion/MeasureMat`) — that builds the solid directly and avoids DXF.

## Fabricate

1. Cut ¼ in plywood (or similar) to 30 × 20 in. Paint or laminate the **top face white**.
2. CNC/laser the four 2.00 in pockets ~0.02 in deep (or just mark the squares and stick flat).
3. Print `markers/marker_N_exact_2in.png` at **300 DPI, actual size**. Do not “fit to page.”
4. Check each black square with a ruler: **2.00 ± 0.02 in**.
5. Stick ID 0–3 into the matching corners. Keep a white quiet zone around each marker; do not cover the black border.
6. Mount the camera overhead, square to the mat. Keep all four markers in frame and unobstructed.

## Using with Measure today

Measure still scales from each marker being a known 2.00 in square. A rigid mat mainly fixes perspective, lighting contrast, and marker placement. A later warp that uses the **29.50 × 19.50 in** outer span (like the video’s 770 × 540 mm workspace) can be wired into Measure once this mat is built and verified.
