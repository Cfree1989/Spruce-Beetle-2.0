"""Geometry-only DXF (no TEXT) — most reliable for Fusion Insert -> DXF."""

from pathlib import Path

import ezdxf
from ezdxf import units

W, H = 30.0, 20.0
M = 2.0
INSET = 0.25

OUT = Path(__file__).with_name("measure_mat_30x20in_geometry.dxf")


def rect(msp, layer, x, y, w, h):
    msp.add_lwpolyline(
        [(x, y), (x + w, y), (x + w, y + h), (x, y + h)],
        format="xy",
        close=True,
        dxfattribs={"layer": layer},
    )


def main():
    doc = ezdxf.new("R2010")
    doc.units = units.IN
    doc.header["$INSUNITS"] = units.IN
    doc.header["$MEASUREMENT"] = 0

    for name, color in (("OUTLINE", 7), ("MARKERS", 1), ("BOARD_ZONE", 8)):
        doc.layers.add(name, color=color)

    msp = doc.modelspace()
    rect(msp, "OUTLINE", 0, 0, W, H)
    rect(
        msp,
        "BOARD_ZONE",
        INSET + M,
        INSET + M,
        W - 2 * (INSET + M),
        H - 2 * (INSET + M),
    )
    for x, y in (
        (INSET, H - INSET - M),
        (W - INSET - M, H - INSET - M),
        (W - INSET - M, INSET),
        (INSET, INSET),
    ):
        rect(msp, "MARKERS", x, y, M, M)

    doc.saveas(OUT)
    print(f"wrote {OUT} ({OUT.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
