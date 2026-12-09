"""Regenerate measure_mat_30x20in.dxf for Fusion Insert -> DXF."""

from pathlib import Path

import ezdxf
from ezdxf import units
from ezdxf.enums import TextEntityAlignment

W, H = 30.0, 20.0
M = 2.0
INSET = 0.25

OUT = Path(__file__).with_name("measure_mat_30x20in.dxf")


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
    doc.header["$MEASUREMENT"] = 0  # English

    for name, color in (
        ("OUTLINE", 7),
        ("MARKERS", 1),
        ("BOARD_ZONE", 8),
        ("NOTES", 3),
    ):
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

    pockets = {
        0: (INSET, H - INSET - M),
        1: (W - INSET - M, H - INSET - M),
        2: (W - INSET - M, INSET),
        3: (INSET, INSET),
    }
    for mid, (x, y) in pockets.items():
        rect(msp, "MARKERS", x, y, M, M)
        msp.add_text(
            f"ID {mid}",
            height=0.35,
            dxfattribs={"layer": "NOTES"},
        ).set_placement(
            (x + M / 2, y + M / 2),
            align=TextEntityAlignment.MIDDLE_CENTER,
        )

    msp.add_text(
        "BOARD ZONE 25.50 x 15.50 in",
        height=0.30,
        dxfattribs={"layer": "NOTES"},
    ).set_placement((W / 2, H / 2), align=TextEntityAlignment.MIDDLE_CENTER)

    msp.add_text(
        "Measure Mat 30x20 in | ArUco DICT_4X4_50 | markers 2.00 in | "
        "outer span 29.50 x 19.50 in",
        height=0.18,
        dxfattribs={"layer": "NOTES"},
    ).set_placement((W / 2, H - 0.4), align=TextEntityAlignment.MIDDLE_CENTER)

    msp.add_text(
        f"W = {W:.2f} in",
        height=0.25,
        dxfattribs={"layer": "NOTES"},
    ).set_placement((W / 2, 0.4), align=TextEntityAlignment.MIDDLE_CENTER)

    msp.add_text(
        f"H = {H:.2f} in",
        height=0.25,
        dxfattribs={"layer": "NOTES"},
    ).set_placement((0.45, H / 2), align=TextEntityAlignment.MIDDLE_CENTER)

    doc.saveas(OUT)
    check = ezdxf.readfile(OUT)
    print(f"wrote {OUT} ({OUT.stat().st_size} bytes, {len(list(check.modelspace()))} entities)")


if __name__ == "__main__":
    main()
