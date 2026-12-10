"""Write measure_mat_uls.3dm for Rhino → Universal Laser.

Layers (common ULS color mapping — rematch in UCP if your shop differs):
  CUT      red   — outer 30x20 in rectangle (vector cut)
  SCORE    blue  — board zone + marker frames (vector score)
  ENGRAVE  black — ArUco black cells as closed curves + meshes (raster)
  NOTES    green — ID points (turn off for cutting)

Marker IDs: 0=TL, 1=TR, 2=BR, 3=BL. Each marker is 2.00 in (DICT_4X4_50).

If ENGRAVE does not raster from meshes: select ENGRAVE curves → _Hatch Solid,
then print. Regenerate: python build_rhino3dm.py
"""

from pathlib import Path

import cv2
import rhino3dm as rd

W, H = 30.0, 20.0
M = 2.0
INSET = 0.25
MODULES = 6  # 4x4 data + border

OUT = Path(__file__).resolve().parent / "uls" / "measure_mat_uls.3dm"

POCKETS = {
    0: (INSET, H - INSET - M),
    1: (W - INSET - M, H - INSET - M),
    2: (W - INSET - M, INSET),
    3: (INSET, INSET),
}


def add_layer(model, name, rgb):
    layer = rd.Layer()
    layer.Name = name
    r, g, b = rgb
    layer.Color = (r, g, b, 255)  # RGBA — RGB-only tuples crash rhino3dm on Windows
    model.Layers.Add(layer)
    return len(model.Layers) - 1


def attrs(layer_index, name=""):
    a = rd.ObjectAttributes()
    a.LayerIndex = layer_index
    if name:
        a.Name = name
    return a


def rect_curve(x, y, w, h):
    pts = [
        rd.Point3d(x, y, 0),
        rd.Point3d(x + w, y, 0),
        rd.Point3d(x + w, y + h, 0),
        rd.Point3d(x, y + h, 0),
        rd.Point3d(x, y, 0),
    ]
    return rd.PolylineCurve(pts)


def quad_mesh(x, y, w, h):
    mesh = rd.Mesh()
    mesh.Vertices.Add(x, y, 0.0)
    mesh.Vertices.Add(x + w, y, 0.0)
    mesh.Vertices.Add(x + w, y + h, 0.0)
    mesh.Vertices.Add(x, y + h, 0.0)
    mesh.Faces.AddFace(0, 1, 2, 3)
    return mesh


def marker_cells(mid):
    img = cv2.aruco.generateImageMarker(
        cv2.aruco.getPredefinedDictionary(cv2.aruco.DICT_4X4_50),
        mid,
        MODULES,
    )
    cell = M / MODULES
    cells = []
    for row in range(MODULES):
        for col in range(MODULES):
            if img[row, col] < 128:
                lx = col * cell
                ly = (MODULES - 1 - row) * cell
                cells.append((lx, ly, cell, cell))
    return cells


def main():
    OUT.parent.mkdir(parents=True, exist_ok=True)
    model = rd.File3dm()
    model.Settings.ModelUnitSystem = rd.UnitSystem.Inches
    model.Settings.ModelAbsoluteTolerance = 0.001

    i_cut = add_layer(model, "CUT", (255, 0, 0))
    i_score = add_layer(model, "SCORE", (0, 0, 255))
    i_engrave = add_layer(model, "ENGRAVE", (0, 0, 0))
    i_notes = add_layer(model, "NOTES", (0, 128, 0))

    model.Objects.AddCurve(rect_curve(0, 0, W, H), attrs(i_cut, "mat_outline"))

    bz = INSET + M
    model.Objects.AddCurve(
        rect_curve(bz, bz, W - 2 * bz, H - 2 * bz),
        attrs(i_score, "board_zone"),
    )

    cell_count = 0
    for mid, (ox, oy) in POCKETS.items():
        model.Objects.AddCurve(
            rect_curve(ox, oy, M, M),
            attrs(i_score, f"marker_{mid}_frame"),
        )
        for i, (lx, ly, cw, ch) in enumerate(marker_cells(mid)):
            x, y = ox + lx, oy + ly
            # Closed curve for _Hatch / vector-engrave paths
            model.Objects.AddCurve(
                rect_curve(x, y, cw, ch),
                attrs(i_engrave, f"marker_{mid}_cell_{i}"),
            )
            # Mesh fill for visibility / some raster print paths
            model.Objects.AddMesh(
                quad_mesh(x, y, cw, ch),
                attrs(i_engrave, f"marker_{mid}_mesh_{i}"),
            )
            cell_count += 1

        model.Objects.AddPoint(
            rd.Point3d(ox + M / 2, oy + M / 2, 0),
            attrs(i_notes, f"ID_{mid}"),
        )

    ok = model.Write(str(OUT), 7)
    if not ok:
        raise SystemExit(f"Failed to write {OUT}")
    print(f"wrote {OUT}")
    print(f"size {OUT.stat().st_size} bytes | black cells {cell_count}")
    print("layers: CUT red | SCORE blue | ENGRAVE black | NOTES green")


if __name__ == "__main__":
    main()
