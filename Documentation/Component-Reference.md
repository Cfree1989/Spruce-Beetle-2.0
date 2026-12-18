# Spruce Beetle — Component Reference

Spruce Beetle is a Grasshopper toolkit for designing with timber (or other) **offcuts**: rectangular leftover pieces described by an index and three dimensions. Typical workflow:

1. **Create** offcut records from numbers, CSV, Excel, or JSON.
2. **Align** them along a curve (straight or free-form).
3. Optionally **unify** the stack, then cut **joints**.
4. **Pack** leftovers into a container, cut **contact tenons** or **outside keys**, **orient** pieces for fabrication, or **lay parts out** in a row before a Fusion import.

Packed-column joint design notes (why contacts, not Alignment Tenon): [Packing-Joints.md](Packing-Joints.md).

Grasshopper category: **Spruce Beetle**. The groups run left to right in the order of the work: **Stock**, **Place**, **Join**, **Fabricate**. Icons in a group run top to bottom in the order you use them. Column tools are above the curve tools in **Place** and **Join**.

Dimensions are whatever units your Rhino document uses. Test stock in `Documentation/TestData/` is in **inches**. The original Offcut Tales file `Documentation/Upstream/Reproduce/offcuts.csv` is in metres. Format is always `index;x;y;z`.

---

## The Offcut type

Most components pass a custom **Offcut** object (nickname `Oc` / `OcD` / `AOc`). It is more than a box: after alignment it also stores geometry and planes used for joints and fabrication.

| Field | Meaning |
| --- | --- |
| **Index** | Number written on the physical piece. Same as CSV / Excel column 1. Packing and alignment keep it; **Used Offcuts** lists which scraps were placed. |
| **X, Y, Z** | Stock dimensions. **Z is the length along the alignment curve**; X and Y are the cross-section. |
| **Volume (`vol`)** | Stock volume (`X × Y × Z` when first constructed). |
| **Fabricated volume (`fvol`)** | Volume after cuts (alignment bevels, unification, joints). |
| **Brep** | Solid geometry of the piece in model space. Empty until alignment (or assemble). |
| **First / Second plane** | End planes of the piece (start and end along the curve). Joints are cut on these. |
| **Average plane** | Mid-length frame of the piece. |
| **Moved average plane** | Average plane shifted so its origin sits at the centre of the current cross-section (updated by Unification). |
| **Base plane** | Frame used to build the rectangular stock extrusion. |
| **Position index** | How the rectangle sits on the curve (see Offcut Position below). |

### Offcut Position (`OcP`)

Alignment components auto-create a value list. The string maps to how the X–Y rectangle is placed on the curve frame:

| Value | Index | Placement |
| --- | --- | --- |
| `mid-mid` | 0 | Centred on both axes (default) |
| `mid-top` | 1 | Centred in X, flush to +Y |
| `mid-bottom` | 2 | Centred in X, flush to −Y |
| `right-mid` | 3 | Flush to +X, centred in Y |
| `left-mid` | 4 | Flush to −X, centred in Y |
| `right-top` | 5 | +X, +Y corner |
| `right-bottom` | 6 | +X, −Y corner |
| `left-bottom` | 7 | −X, −Y corner |
| `left-top` | 8 | −X, +Y corner |

---

## Create

Build, split, and reassemble Offcut data.

### Construct Offcut (`ConOffcut`)

**What it does:** Builds Offcut objects from three parallel lists of dimensions. Indices are assigned as `0, 1, 2, …` in list order. Volume is `x × y × z`. No geometry yet.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| x-Dimension | x | Number | List | Cross-section width of each piece. |
| y-Dimension | y | Number | List | Cross-section height of each piece. |
| z-Dimension | z | Number | List | Length of each piece (along the curve later). |

Lists must be the same length or the component errors.

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut | Oc | Offcut | List | New stock records. |

---

### CSV to Offcut (`CSV 2 Oc`)

**What it does:** Reads a CSV and turns each row into an Offcut.

**Expected row format** (after splitting on the delimiter): `index`, `x`, `y`, `z`. The first column is the number you write on the scrap. Example from `Documentation/Upstream/Reproduce/offcuts.csv`:

```text
1;0.246;0.083;0.286
```

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| File Path | file | Text | Item | — | Full path to the CSV. |
| Delimiter | D | Text | Item | `;` | Character used to split each line. Only the first character is used. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | One Offcut per data row. |

---

### Excel to Offcut (`XLS 2 Oc`)

**What it does:** Opens the first worksheet of an Excel file via Excel Interop and reads dimensions. **Row 1 is treated as a header and skipped.** Columns: 1 = index, 2 = x, 3 = y, 4 = z.

Requires Excel on the machine (Windows).

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| File Path | file | Text | Item | Path to `.xls` / `.xlsx`. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | Offcuts from the used range. |

---

### Assemble Offcut (`Asmbl`)

**What it does:** Inverse of Deconstruct Offcut. Rebuilds complete Offcut objects when you already have geometry, planes, and volumes (for example after editing in Grasshopper).

All lists must have the same count.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Index | i | Number | List | Stock index. |
| x-Dimension | x | Number | List | X size. |
| y-Dimension | y | Number | List | Y size. |
| z-Dimension | z | Number | List | Z size. |
| Volume | vol | Number | List | Stock volume. |
| Fabricated Volume | fvol | Number | List | Volume after fabrication. |
| Breps | B | Brep | List | Solid geometry. |
| First Plane | fp | Plane | List | Start end plane. |
| Second Plane | sp | Plane | List | Finish end plane. |
| Average Plane | ap | Plane | List | Mid plane. |
| Moved Average Plane | map | Plane | List | Shifted mid plane. |
| Base Plane | bp | Plane | List | Stock construction plane. |
| Position Index | pi | Integer | List | Offcut Position index (0–8). |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut | Oc | Offcut | List | Reassembled Offcuts. |

---

### Deconstruct Offcut (`DeOffcut`)

**What it does:** Unpacks an Offcut into numbers, geometry, and planes so you can inspect or edit them. Plane outputs are hidden in the viewport by default. Fields that were never set (typical for stock-only Offcuts) are simply omitted from that list.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut | Oc | Offcut | List | One or more Offcuts. |

**Outputs** — same names as Assemble Offcut (Index through Position Index).

---

### Get Brep (`GetB`)

**What it does:** Extracts only the solid geometry from Offcuts. Warns if a piece has no Brep yet (not aligned).

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Offcuts that already have geometry. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Breps | B | Brep | List | `OffcutGeometry` of each piece. |

---

### Used Offcuts (`UsedOc`)

**What it does:** Lists the **scrap numbers** (CSV column 1 / numbers written on the wood) of packed or aligned Offcuts. Optionally compare against the full stock list for leftovers. This is the shop pick list, not a list of Offcut objects.

Write `1`, `2`, `3`, … on each scrap as you measure it, and use the same number as the first CSV column. After **Bin Packing** (`Oc`) or **Curve Alignment** (`AOc`), wire packed/aligned `Oc` here. Deconstruct Offcut also exposes that number as pin `i`.

Old canvases may still show **Used Indices** (`UsedI`); same component (GUID unchanged). Reopen the file after rebuilding the plugin and the title becomes **Used Offcuts**.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Packed `Oc` or aligned `AOc` (required). |
| Offcut Data | OcD | Offcut | List | Full CSV stock (optional). Needed for unused numbers. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Used | U | Number | List | Scrap numbers that were used, sorted numerically (pick from the pile / CSV). |
| Unused | Un | Number | List | Scrap numbers still in `OcD` that were not used, sorted numerically. Empty if `OcD` is unwired. |

Warns if `Oc` is empty, or if a used scrap number is missing from `OcD`.

---

### Label Offcut Numbers (`LabelN`)

**What it does:** Cuts the stock number (CSV column 1 / number written on the scrap) into an **exposed face** of each packed or aligned Offcut. This is an engrave (Boolean difference), not a Rhino `_Dot` and not a raised Boss.

Does **not** sort. **Used Offcuts** is still the sorted pick list.

Face choice (so numbers are not hidden inside the stack):

1. Largest **exposed vertical** face (not touching another Offcut; gap ≤ `0.01`, same as Packed Contacts). If that face is only partly covered, the number sits on the uncovered patch.
2. Else an **exposed top**.
3. Else any vertical face (a piece buried in the middle of the column).
4. Else any remaining face.

The number is upright (World Z on vertical faces; World Y on tops) and sized to fit (~80% of the chosen patch). Depth is clamped so it cannot punch through. Every digit is cut (two-digit Index values are disjoint letter solids). If a face fails, the next candidate is tried; if all fail, that piece keeps its uncut solid and the last face plane goes to `Sk`.

Does **not** sit in the contact-joint chain by itself: packing `Oc` → LabelN is enough to preview numbers. Wire LabelN `Oc` into **Get Brep** (or into Packed Contacts) if those solids should carry the cuts.

Re-wire old canvases: the former `D` (dots) pin is gone; use `Oc` / `C`.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | — | Packed `Oc` or aligned `AOc`. |
| Size | S | Number | Item | `1` | Letter height in model units. Clamped to fit the face. |
| Depth | Dep | Number | Item | `0.125` | Cut depth. Clamped to about 40% of thickness along the face normal. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Same order; geometry has the number cut in. |
| Cutters | C | Brep | List | Letter solids used to cut (preview). |
| Skipped | Sk | Plane | List | Faces that could not be cut. Hidden in the viewport by default. |

---

### Stock Bank (`Bank`)

**What it does:** Holds every scrap in the Grasshopper file. **Free** is the stock for the next column. **Measure** adds a board on **Add**. **Enter** stores one board from **Thickness**, **Width**, and **Length** under **Next**, for a piece that does not fit in the photo. The record is saved in the Grasshopper file. If **File** is set, the same record is written as `index;x;y;z;used` (`used` is `1` or `0`). An empty bank reads that file on the first solve.

**Seed** inserts scraps that are not in the bank yet. Use it once for the pile already on the floor. Numbers already stored are left alone, including ones already claimed.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Add | A | Offcut | Item | The Offcut last accepted by **Measure**. Optional. |
| Seed | S | Offcut | List | Existing stock, usually from **CSV to Offcut**. Optional. |
| File | F | Text | Item | Optional CSV path. |
| Thickness | T | Number | Item | Thickness of a board you are typing in. Optional until you press **Enter**. |
| Width | W | Number | Item | One face edge of that board. |
| Length | L | Number | Item | The other face edge. The longer one is stored as the length. |
| Number | No | Number | Item | Optional. Empty uses **Next**. Wire a number to replace that scrap. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Free | F | Offcut | List | Scraps no column has claimed. `X` is thickness, `Y` is the shorter face edge, `Z` is the longer one. |
| Next | N | Number | Item | The number to write on the next board. |

The bank has no **Claim** input. Wiring packed `Oc` back into the same bank is a loop, and Grasshopper stops the solve. Use **Claim Column** instead.

---

### Hold Stock (`Hold`)

**What it does:** Freezes one column’s scrap list. **Free** from **Stock Bank** feeds it, and **Stock** feeds **Bond Column**. The first time **Free** has scraps, the hold copies them. Later seeds and claims leave that copy alone. **Take** replaces it with whatever is free now.

The line under the component stays **N boards available** while any of those boards are still unused, and **N boards used** once every one of them has been claimed. **Take** puts it back to **available**. With no bank on **Free**, the line says **N boards saved**.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Free | F | Offcut | List | Live free scraps from **Stock Bank**. Optional until the bank has stock. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Stock | S | Offcut | List | The frozen list. Feed this to **Bond Column**. |

---

### Claim Column (`Claim`)

**What it does:** Reads the packed `Oc` from **Bond Column**. **Claim** marks those scrap numbers used in the **Stock Bank** on the canvas. **Release** puts them back. There is no output, so the wire does not run back into the bank.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Packed `Oc` from **Bond Column**, the same list that also feeds **Label Offcut Numbers**. |

---

### Measure (`Measure`)

**What it does:** Opens a camera window. Place the board on the white measure mat (or butt it into the framing square on a dark floor), with the camera straight above. The window reads **Next** from the **Stock Bank** on the canvas unless **Next** is wired. Accept sends one Offcut to **Add**. The number on the board and the Offcut index are that same integer. If the outline is on the wrong board, click the board you want; the window keeps that choice for later camera frames. Drag a green corner if the outline sits on a split or a dark edge, then Accept. **Detect** lets go of the corners and the click and finds the board again. The camera runs at its largest size that still gives 15 fps or more, capped at 1920 × 1080, shown in the status line. Plug the camera straight into the PC rather than through a hub. If the camera disconnects or stops sending pictures, the window says so instead of freezing Rhino. On start, Measure runs its own exposure search instead of the camera's auto modes. White balance and focus settle on auto for about 1.5 s and are then locked (wood is found by its colour). Brightness, contrast and saturation go to their defaults. Then Measure meters the white mat in the middle 60 % of the frame and steps exposure and gain until the mat's 95th-percentile brightness is 200 to 240 with under 1 % of pixels clipped. It starts at **−7** (about 1/128 s, the shortest shutter without flicker bands under 60 Hz lights), goes shorter only if the mat still clips, and uses gain for fine steps upward. The status line reports the result, and says when the light is too strong even at the camera's shortest shutter (dim, move or diffuse the lamps) or too weak at full gain. After that, once a board is in view, Measure runs a steadiness search: it tries exposure one step either side of Auto's answer (and half and one-and-a-half times the gain when gain is in use), takes 8 readings of the board with each, and keeps the setting whose readings spread least (robust standard deviation of each side, with penalties for missed readings, unfitted edges and a clipped mat). Keep the board still for the 10 to 20 s it takes. The settings are then held fixed. If the readings of an unmoved board later spread wider than ±0.05 in and twice what the last search reached, the search runs again (at most every 30 s). Tuning progress has its own second line under the reading. The readout shows the spread as `±`. **Auto** runs Auto and the steadiness search again. **Lock** holds the picture exactly as it is (exposure, gain, brightness, white balance, focus): Auto and the steadiness search stop, the sliders are disabled, and the held look is saved per camera in `%APPDATA%\SpruceBeetle\measure-lock.txt` and applied again whenever Measure opens, instead of running Auto. **Unlock** (the same button) or **Auto** releases it. Moving a slider stops it; **Exposure** and **Brightness** are then manual for this session. The **−** and **+** buttons beside each slider move it one step. An exposure shorter than −7 shows `(bands)`. **Brightness** shifts the picture after the sensor, so it cannot bring back a clipped mat or board. A lamp hot spot beside the board reads as wood and stretches the outline. The size shown, and the size **Accept** writes, is the median of the last 10 camera readings of the same board; the readout says `(median of N)`. A reading more than 0.75 in away starts a new board. Dragged corners are used as they stand. It sets 60 Hz anti-flicker when the camera supports it. **Camera** opens the driver’s own settings page for anything else.

**Size accuracy tools.** **Thickness** (left of the size) is the board in front of the camera. The size is scaled from the mat to the board's top face, so with the camera about 28 in up every 0.1 in of wrong thickness moves the reading about 0.37 %; set it for each board. Typing here overrides the component's **Thickness** input for measuring and **Accept**; a new input value takes over again. **Check** saves a tape check: type the true width and length (`5 3/8`, `5-3/8` or `5.375`). Each check is a row in `%APPDATA%\SpruceBeetle\measure-checks.csv` with the reading, the tape size, the error, thickness, camera settings, camera height, markers, fitted and sharpened sides, whether the lens was corrected, the board's centre on the mat and its angle. The second status line then shows the average error and RMS over all checks. **Lens** calibrates the lens once: print `Shop/LensCheckerboard/lens_checkerboard_letter.pdf` at 100 %, tape it flat to stiff board, click **Lens**, and hold it in front of the camera all over the picture (corners too) and tilted different ways. Views are kept only when new; at 20 views (or **Finish** with 8 or more) the calibration solves and is saved per camera and frame size under `%APPDATA%\SpruceBeetle`. From then on every camera frame is straightened before measuring, and the camera height uses the calibrated focal length. Opened photos are not straightened. After the outline is found, each side is also walked on the full-resolution photo and moved to where orange (red minus blue) crosses halfway between board and background, at the 95th percentile along the side: the board's widest extent, bark included, without grey shadow. The status says `N of 4 sides sharpened at full resolution`.

**Markers (preferred).** Use the shop measure mat (`Shop/MeasureMat`) or print `Documentation/Markers/aruco_markers_letter.pdf` at 100%. Cut out the four 2.00 in markers (IDs 0 to 3) and put them on the floor around the board. On the printed mat, markers 0 to 3 sit at known places on the 30 × 20 in sheet, so the window fits one photo-to-inches mapping to every corner's printed spot. That ties the scale to the whole span between markers, and the status line reads `N markers on the mat layout, off by X in.` Two mat markers are enough; all four are better. Loose markers (not on the mat) fall back to fitting one mapping in which every marker has to come out as a 2.00 in square. The status line shows how many markers were used and how far off square they are under that mapping. A few thousandths of an inch is normal. If they disagree badly (curled paper, markers not on one level), the status line says so and each marker is used on its own. This corrects for camera tilt.

The printed mat keeps the markers on the sheet. The board top sits **Thickness** above that sheet, closer to the camera, so the raw mapping reads the board large. Measure estimates camera height from the four markers on the 30 × 20 in layout and scales the size down to the board top. The status line then adds `Top face, camera N in up.` Check that height against a tape from the lens to the mat. Keep **Thickness** equal to the pile in front of the camera.

Without a click, the window measures the piece of wood nearest the middle of the markers. Wood that a marker sheet touches counts as a spacer and is skipped, so keep the sheets off the board you are measuring. On a **white mat**, wood is the orange board on the bright sheet (darker than the paper). On a **dark floor**, wood is found by how much brighter and more orange it is than the floor. Dim or warm light works either way, but the board still has to stand out from the background. The rough outline is the smallest rectangle around every board pixel, so on a rough or bark edge it is the board's widest extent. Edge fitting may only pull that outline in to the board's real edge (off a soft shadow) and must keep a rectangle; a fit that grows a side or skews a corner by more than 2° (an angled end or bark edge locked onto the wrong step) is dropped and the rough outline is used. The status line ends with how many of the board's four edges were fitted on the full photo, and says "White mat." when that path was used. A rounded or shaded edge still counts as board, but a lit side face does too, so keep the board near the middle of the frame, where its side faces are hidden.

**Square** is the fallback when no markers are found. It is the length, in inches, of the long leg from the corner to the last mark visible in the frame. Check it once against a board you have already taped. **Thickness** is the pile in front of the camera.

The window can open a still photo instead of a camera. **Open photo** uses the same measurement.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Square | Sq | Number | Item | `16` | Inches of the long leg visible in the frame. |
| Thickness | T | Number | Item | `1.5` | Pile thickness. The photo cannot see this. |
| Next | N | Number | Item | `1` | Optional override. Unwired, the window uses **Stock Bank** **Next**. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut | Oc | Offcut | Item | The board last accepted. Wire to **Stock Bank** **Add**. |

---

### Remaining Offcuts (`Remain`)

**What it does:** Removes scraps that were already placed in earlier columns. Match is by scrap number (CSV column 1). The pieces that remain are the stock for the next column.

Merge every stock CSV into **Pile**. Merge each packed column `Oc` into **Used**. One pin can take only one wire, so use Grasshopper **Merge** when a column has more than one source.

**Pile** and **Used** flatten themselves. Column lists often sit on different branches, and an unflattened pair drops most of the scraps.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Pile | P | Offcut | List | Every scrap still on hand. |
| Used | U | Offcut | List | Packed `Oc` from the columns already built. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Remaining | R | Offcut | List | Pile minus the used scrap numbers. |

A used number that is not in the pile is reported and ignored. The hidden **List Update** component does the same subtraction and throws if a number is missing.

---

### List Update (`Update`)

**What it does:** Removes used Offcuts from a stock list by matching **Index**. Feed the original stock list and the pieces you already placed; you get leftovers.

This component is **hidden** in the Grasshopper toolbar (`GH_Exposure.hidden`) but still exists in the plugin.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | Full stock list. |
| Offcuts | Oc | Offcut | List | Pieces already used (aligned). |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Stock minus used indices. |

---

### Offcut (parameter)

**What it does:** A Grasshopper parameter that holds a collection of Offcuts (like a Point or Curve param). It does not compute anything; it stores or receives Offcut data on the canvas.

---

## Alignment

Place Offcuts along a guide curve, then optionally trim and joint them.

Alignment walks from the **start of the curve toward the end**. While remaining chord-ish distance is greater than the longest remaining Z, it places the next piece. When the leftover span is shorter than the longest Z, it places **one last** piece (often the longest remaining) and stops. Leftovers come out as Unused Offcuts.

Linear curves use a simpler placement; non-linear curves tilt end planes using local curvature.

### Curve Alignment (`Align`)

**What it does:** Places Offcuts **in list order** (always takes the first remaining piece, except the last fill which uses the longest Z). Good when you want a fixed sequence.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Curve | C | Curve | Item | — | Path to follow. Reparameterized to 0–1 internally. |
| Offcut Data | OcD | Offcut | List | — | Stock to consume. |
| Offcut Position | OcP | Text | Item | `mid-mid` | Cross-section placement (value list auto-added). |
| Start Angle | SA | Number | Item | `0` | Rotation of the start frame around the curve tangent, in **degrees**. |
| End Angle | EA | Number | Item | `0` | Rotation at the end. In-between pieces interpolate SA→EA along the curve. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Aligned Offcuts | AOc | Offcut | List | Placed pieces with Breps and planes. Ends are typically bevelled to sit on the curve. |
| Unused Offcuts | UOc | Offcut | List | Stock that did not fit. Can feed another alignment. |
| Centroid Curve | CC | Curve | Item | Polyline through the centres of the placed pieces (hidden in the viewport by default). |

---

### Optimized Alignment (`OptiAlign`)

**What it does:** Same inputs and outputs as Curve Alignment, but **picks which Offcut to place next**. At each step it maps local curve curvature to the range of remaining Z lengths and chooses the piece whose Z is closest to that target (short pieces on tight bends, long pieces on flatter spans).

Use this when matching stock length to curvature matters more than list order.

---

### Test Alignment (`TestAlign`)

**What it does:** Dry-run of the **optimized** placement. It does not build Offcut solids; it only reports where joints/ends would land. Useful for checking if a curve can be covered before running the heavier alignment.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Curve | C | Curve | Item | Guide curve. |
| Offcut Data | OcD | Offcut | List | Stock (consumed internally for the test; does not output unused pieces). |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Alignment Points | APt | Point | List | Origins of successive end frames, starting at the curve start. |
| Alignment Planes | AP | Plane | List | Those frames (hidden in the viewport by default). |

---

### Unification (`Unify`)

**What it does:** After alignment, pieces still have their original X×Y sizes, so the stack looks stepped. Unification finds the **smallest X and Y** in the list, sweeps a slightly smaller rectangle along the curve, and **boolean-intersects** every Offcut with that “min tube.” Result: a consistent cross-section envelope, with fabricated volumes updated.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Curve | C | Curve | Item | — | Same (or similar) curve used for alignment; used as the sweep rail. |
| Aligned Offcuts | AOc | Offcut | List | — | Pieces with geometry and planes. |
| Scale | S | Number | Item | `0.975` | Uniform scale of the min rectangle about its centre. Slightly less than 1 avoids coincident faces that break booleans. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Unified Offcuts | UOc | Offcut | List | Trimmed solids; `FabVol` and moved average planes updated. |

---

### Find Intersections (`Intersect`)

**What it does:** Pairwise curve–curve intersections for a set of alignment curves (centroid curves or design curves). Classifies each hit as **V**, **X**, or **T**.

Classification (per curve, using parameter `t`):

- **0 = V:** Intersection within `0.05` length units of a curve end (both curves).
- **1 = X:** Intersection away from both ends.
- **2 = T:** One curve hits the other near an end, the other in the middle (or mixed).

Trees are organized **per input curve**: branch `i` lists everything that curve connects to.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Curves | C | Curve | List | — | Alignment / design curves. |
| Tolerance | T | Number | Item | `0.05` | Distance tolerance for `CurveCurve` intersection. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Indices | I | Integer | Tree | Other curve index in the input list. |
| Intersection Type | IT | Integer | Tree | `0` V, `1` X, `2` T. |
| Parameter | t | Number | Tree | Parameter on **this** curve at the hit. |
| Curves | C | Curve | List | The same curves that were used (viewport-hidden). |
| Intersection Points | IntP | Point | Tree | Point on this curve at `t`. |

A remark reports how many intersections were found.

---

### Tenon Joints (`Tenon`)

**What it does:** Cuts tenon/mortise geometry on the **ends** of consecutive Offcuts in one alignment. First piece is cut on its second plane, last piece on its first plane, middle pieces on both. Joint size is limited using the overlapping neighbour’s smaller X/Y.

Mill constraint matches **Contact Tenon**: `D` is the bit diameter, not a fillet. `R` is optional.

A value list is auto-added for joint type: `tenon`, `cross tenon`, `custom tenon`.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Aligned Offcuts | AOc | Offcut | List | — | Ordered pieces along one curve. |
| Tool Diameter | D | Number | Item | `0.01` | CNC bit diameter. Floors `JX`, `JY`, and `R`. Same mill constraint as Contact Tenon. Old canvases wired **Tool Radius** to this pin: that value is now a diameter (fillet is `D / 2`). |
| Joint X | JX | Number | Item | `0.02` | Joint size in X. Raised to `D` if smaller. |
| Joint Y | JY | Number | Item | `0.05` | Joint size in Y. Raised to `D` if smaller. |
| Joint Z | JZ | Number | Item | `0.04` | Extrusion depth of the tenon (through the interface). |
| Joint Type | JT | Text | Item | — | `tenon` (rectangle), `cross tenon` (crossed rectangles), `custom tenon`. |
| Tenon Count | TC | Integer | Item | `1` | Number of tenons spaced along the interface. |
| Custom Shape | CS | Curve | Item | optional | Closed **planar** curve; scaled into JX×JY for `custom tenon`. |
| Tool Radius | R | Number | Item | optional | Corner fillet. Unwired uses `D / 2`. Raised to `D / 2` if smaller (silent). |
| Clearance | Cl | Number | Item | `0.005` | Gap on each side. Auto slider is `0.001` to `0.01`. `J` stays the key; the pocket is larger. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Solids after boolean difference; `FabVol` updated. |
| Joints | J | Brep | List | Cutter solids (viewport-hidden). |
| Joint Volume | JV | Number | List | Approximate volume of joints at each interface. |

---

### Spline Joints (`Spline`)

**What it does:** Same role as Tenon Joints, but cuts **dovetail-style spline slots** through the thickness (Y) instead of axial tenons. Use when you will insert a separate spline key.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Aligned Offcuts | AOc | Offcut | List | — | Ordered aligned pieces. |
| Tool Radius | R | Number | Item | `0.005` | Fillet on the dovetail profile. |
| Joint X | JX | Number | Item | `0.02` | Spline width. |
| Joint Y | JY | Number | Item | `0.05` | Spline depth in the profile plane. |
| Spline Count | SC | Integer | Item | `1` | Number of splines along the interface. |
| Clearance | Cl | Number | Item | `0.005` | Gap on each side of the dovetail profile. Auto slider is `0.001` to `0.01`. The displayed key stays at `JX` / `JY`; the slot is larger. |

**Outputs** — same as Tenon Joints (`Oc`, `J`, `JV`). Display joints are shorter than the actual cutters so they read as keys sitting in the slot.

---

### Intersection Joints (`IntJoints`)

**What it does:** Where **two alignments cross**, cuts a joint into the Offcuts nearest the intersection point (the three closest pieces on each branch).

**Joint Type**

- `0` — spline-style: scales the first alignment’s closest solid and subtracts it from the second alignment (first alignment geometry is left unchanged).
- `1` — **cross-lap** (default in the description): overlapping half-laps on both alignments, using a shared average plane at the intersection.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| First Alignment | FA | Offcut | List | — | First chain of aligned Offcuts. |
| Second Alignment | SA | Offcut | List | — | Second chain. |
| Intersection Point | IP | Point | Item | — | Point from Find Intersections (`IntP`). |
| Rotate Joint | RJ | Number | Item | `0` | Rotation of the joint frame around the piece Z, in **degrees**. |
| Width | W | Number | Item | `1.0` | Scale factor for lap / cutter width. |
| Joint Type | JT | Integer | Item | `1` | `0` spline cut, `1` cross-lap. |
| Clearance | Cl | Number | Item | `0.005` | Extra gap around the lap cutter. Auto slider is `0.001` to `0.01`. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | Tree | Full alignments after cuts. Branch `{0}` = first, `{1}` = second. |
| Intersection Offcuts | IOc | Offcut | Tree | Only the pieces that were actually cut at the crossing. |

---

## Packing

Pack rectangular leftovers into a box with **Bin Packing EB-AFIT**. **Stagger Column** and **Spine Column** pack the same box with the longest side vertical, so neighboring ends do not all land on one plane. **Bond Column** also keeps every thickness on one plan axis and offsets the side seams layer to layer, so the dowels can tie the whole cross-section together. **Dowel Column** then ranks horizontal dowels through that pack. List face contacts and cut **Contact Tenon** (captured keys), **Contact Spline** (edge-open keys after stacking), and/or **Outside Key** (face keys on the column skin). Alignment **Tenon Joints** / **Spline Joints** are for curve chains only — do not wire packed contacts into them.

### Bin Packing EB-AFIT (`PackBin`)

**What it does:** Packs Offcut **stock boxes** (X, Y, Z) into a 3D container using the EB-AFIT algorithm. Builds closed Breps at packed locations in a box aligned to World XY from the origin, using the input box’s size. Also outputs packed **Offcut** objects (`Oc`) with Index, rotated size, geometry, and Z-end planes.

**Orientation** (`Or`) chooses which side is vertical for the whole column:

| Mode | What is on Z |
| --- | --- |
| `Unlimited` | Any side. Each piece can take any of the 6 rotations, so one column can mix flat boards and upright sticks. This is the previous behavior and the default. |
| `Longest Z` | Every packed piece has its longest side on Z. |
| `Shortest Z` | Every packed piece has its shortest side (thickness) on Z. |

The other two sides may still turn 90° in plan. In `Longest Z` and `Shortest Z`, every piece sits on the floor or on a complete platform, so a board does not bridge a hole. A piece that cannot sit that way is omitted. Stacks can still end at different heights. On a 24 × 24 × 96 column, `Shortest Z` leaves out a stud longer than 24″, because that length would have to lie in the plan. `Longest Z` stands those studs up. A component remark reports how many offcuts packed and which mode ran.

Old canvases may still show nickname `PackBinC#`; same component (GUID unchanged). Reopen after rebuilding and the title becomes **PackBin**. An unwired `Or` pin uses `Unlimited`.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | — | Pieces to pack (`X`, `Y`, `Z`). |
| Box | B | Box | Item | — | Container size (X/Y/Z intervals). Position of the input box is ignored; packing is generated at the origin. |
| Orientation | Or | Text | Item | `Unlimited` | `Unlimited`, `Longest Z`, or `Shortest Z`. A value list is added when the pin is unwired. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Packed Offcuts | POc | Brep | List | Solids that fit. Items that did not fit are omitted. |
| Container | C | Brep | Item | Origin-aligned box of the same size (viewport-hidden). |
| Offcuts | Oc | Offcut | List | Packed pieces (Index, rotated size, geometry, Z-end planes). Feed Packed Contacts. |

---

### Stagger Column (`StaggerCol`)

**What it does:** Packs the same offcuts and box as Bin Packing, with every longest side on Z. At the lowest height where a scrap can sit on the floor or on a complete platform, it takes the longest scrap whose top misses every side neighbor’s top by at least `St` (default 4 inches). A side neighbor is a placed piece that touches this one on a vertical face and overlaps it in height. When every candidate would land on that seam, it takes the one with the largest gap, then the longest. Each scrap keeps the length it arrived with. If every scrap has the same length, the ends stay aligned and a remark says so. Another remark counts side joints whose tops still fall within `St`. A piece that would bridge a hole is left out. The other two sides may still turn 90° in plan.

Outputs match Bin Packing (`POc`, `C`, `Oc`). Feed `Oc` to Packed Contacts or Dowel Column. Bin Packing itself is unchanged.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | — | Pieces to pack (`X`, `Y`, `Z`). |
| Box | B | Box | Item | — | Container size. Position is ignored; packing is generated at the origin. |
| Stagger | St | Number | Item | `4` | Minimum distance between this top and a side neighbor’s top. Below 0 is treated as 0. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Packed Offcuts | POc | Brep | List | Solids that fit. Items that did not fit are omitted. |
| Container | C | Brep | Item | Origin-aligned box of the same size (viewport-hidden). |
| Offcuts | Oc | Offcut | List | Packed pieces (Index, rotated size, geometry, Z-end planes). |

---

### Spine Column (`SpineCol`)

**What it does:** Packs with the longest side on Z. First it stands `N` scraps on the floor (default 2, clamped to 1–4) and spreads them to opposite corners. A spine is a scrap at least 3/4 of the column height (72 inches in a 96 inch column). When the pile has fewer than `N` scraps that long, the next-longest scraps are stood up instead, and a warning lists those shorter lengths. Scraps that do not fit on the floor are skipped for the spine pass. The rest of the column is then filled longest-first, each piece on the floor or on a complete platform, so nothing bridges a hole. The short bands can still form; each spine’s side face crosses those planes. The other two sides may still turn 90° in plan.

A remark lists how many spines were placed and their lengths. Outputs match Bin Packing. Feed `Oc` to Packed Contacts or Dowel Column.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | — | Pieces to pack (`X`, `Y`, `Z`). |
| Box | B | Box | Item | — | Container size. Position is ignored; packing is generated at the origin. |
| Spines | N | Integer | Item | `2` | How many long scraps to stand on the floor first. Clamped to 1–4. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Packed Offcuts | POc | Brep | List | Solids that fit. Items that did not fit are omitted. |
| Container | C | Brep | Item | Origin-aligned box of the same size (viewport-hidden). |
| Offcuts | Oc | Offcut | List | Packed pieces (Index, rotated size, geometry, Z-end planes). |

---

### Bond Column (`BondCol`)

**What it does:** Packs with the longest side on Z and every thickness on the same plan axis. All wide faces point the same way, so the boards form layers that touch face to face, and a Dowel Column rod runs through them. Bin Packing, Stagger Column, and Spine Column can turn a board 90° in plan. Those packers line boards of one width up in a grid. Each seam between two boards in a layer then continues straight through every layer, and boards only meet edge to edge across it. Dowel Column does not drill into a narrow edge, so the pack splits into separate bodies.

Bond Column offsets the seams like brickwork in plan. A board's side edges stay at least `Bo` (default 1.5 inches) from every seam in a layer it touches face to face. A 3.5 inch board in the next layer is centered on the seam below, so it overlaps both boards by 1.75 inches. The offset leaves a gap at the wall in alternate layers. A narrower scrap fills it when one fits; otherwise it stays empty. A board is never turned to fill a gap. Ends are staggered as in Stagger Column: at the lowest height where a scrap can sit on the floor or on a complete platform, the scrap whose top misses every side neighbor's top by at least `St` is preferred. A piece that would bridge a hole is left out.

Each step takes the lowest level first, then the lowest layer. At that level, an offset spot comes first, then the spot nearest the start of the layer, then a top that clears `St`, then the widest scrap, then the longest. When no offset spot is left, a board can still go in a spot that lines up with a seam. The remark counts those boards.

The packer tries the thickness along X and along Y and keeps the one that packs more volume. A tie goes to fewer groups, then to X. The remark says which axis was used; dowels run along that axis. It also reports how many groups the pack forms. Two boards are in one group when they touch through a wide face and the contact is at least `Bo` across and `Bo` in height. A warning appears when there is more than one group.

Outputs match Bin Packing. Feed `Oc` to Dowel Column or Packed Contacts.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | — | Pieces to pack (`X`, `Y`, `Z`). |
| Box | B | Box | Item | — | Container size. Position is ignored; packing is generated at the origin. |
| Stagger | St | Number | Item | `4` | Minimum distance between this top and a side neighbor's top. Below 0 is treated as 0. |
| Bond | Bo | Number | Item | `1.5` | Minimum distance from a board's side edge to a seam in a layer it touches face to face. Also the smallest face contact counted as joined. Below 0 is treated as 0; `0` packs a grid. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Packed Offcuts | POc | Brep | List | Solids that fit. Items that did not fit are omitted. |
| Container | C | Brep | Item | Origin-aligned box of the same size (viewport-hidden). |
| Offcuts | Oc | Offcut | List | Packed pieces (Index, rotated size, geometry, Z-end planes). |

---

### Dowel Column (`DowelCol`)

**What it does:** After a column is packed, ranks cylindrical dowels through the packed offcuts. Wire `Oc` from Bin Packing, Stagger Column, Spine Column, or Bond Column straight into this component. It does not read Packed Contacts, and it does not place the wood.

Every dowel is horizontal: its axis is along X or along Y, square to world Z. A vertical hole is never proposed. The hole is a plunge through the widest face. On the router that face lies on the bed and the spindle drills down through it. In the column those wide faces are vertical, so the dowel runs sideways through the thickness. A piece whose widest face is horizontal (thickness on Z) is skipped. A square section may use a horizontal tie. A hole into a narrower edge or end is not a full run through the column.

`N` is spent on both directions. The best line is kept first, then the best line on the other axis, and so on. After those `N` lines, any board still off a dowel gets one. That extra rod is the line through the most boards that are still loose, and it is skipped when it would hit a dowel already kept. A dowel does not have to cross the whole column. A line steps to the nearest height that enters one more board, and only when every board it already crosses still contains the hole. It does not jump to a lower height just because that height threads more boards. `S` repeats each kept rod along Z from that rod's center, at `S`, `2S`, and so on. A repeat is kept only when the hole still fits and it is at least one hole-diameter from a rod already kept. `0` adds none. These repeats do not consume `N`. `E` is the wood left between the dowel and a board edge, in dowel diameters. At `1` the center sits `Dia / 2 + E × Dia` inside every board it crosses. After those lines, a piece that still has no dowel can get a shorter one. It runs through that piece's wide face and stops at the far face of the first already-doweled piece whose thickness lies on the same axis. It does not cross a board's width, and it does not continue past that piece.

A full run is the set of pieces one hole can pass through. The pieces do not have to touch. The cylinder includes any empty span between them. It stays only when every piece on that line can hold the drilled hole. The hole diameter is `Dia + Cl`. The cylinder is the dowel at `Dia`. An end in open air sticks out by half a diameter past the outer board. An end whose stick-out would enter another board, including through that board's narrow edge, stays flush with the face. The axis curve matches the cylinder and is preview only; it is not baked.

A pair that sits inside a longer line is not listed again. A pair whose footprint extends past the other pieces is a separate, lower-ranked line. A second line is skipped when its hole would come closer than one hole-diameter to a hole already kept. A remark reports how many lines were ranked, how many are shown, how many were skipped for that clash, and how many stop on the far face of a piece that already has a dowel.

GUID `E8C4B1A6-3D72-4F58-9A14-7B6E0C5D2F93`. Icon is Find Intersections.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Packed Offcuts | Oc | Offcut | List | — | Packed pieces from Bin Packing. |
| Count | N | Integer | Item | `4` | How many of the best lines to keep first. More lines are added after that so every board that can share a dowel is on one. |
| Diameter | Dia | Number | Item | `0.5` | Dowel diameter. |
| Clearance | Cl | Number | Item | `0.005` | Extra on the hole diameter, added once. `Holes` is `Dia + Cl`. Solid-difference `Holes`, not `Dowels`. |
| Edge | E | Number | Item | `1` | Minimum wood between the dowel and a board edge, in dowel diameters. `1` leaves a full diameter of wood outside the dowel. |
| Contacts | C | PackedContact | List | — | Optional. From Packed Contacts, or from another Dowel Column's `SkC`. When wired, only those pairs are joined. |
| Spacing | S | Number | Item | `0` | Center-to-center distance along Z. Extra rods keep the sideways center of a rod already kept. `0` adds none. A station that does not fit is skipped. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Dowels | D | Brep | List | Cylinders at `Dia`. An open end sticks out by half a diameter. An end that would enter another board, including through a narrow edge, stays flush with the face. |
| Lines | Ln | Curve | List | Dowel axes, in the same order. Preview only; Bake on this component skips these curves. |
| Score | S | Integer | List | How many pieces each dowel pierces. |
| Pieces | Pi | Integer | Tree | Branch `i` lists the packed indices dowel `i` passes through, in order along the dowel. |
| Holes | H | Brep | List | Cylinders at `Dia + Cl`, same ends as the dowels. Solid-difference these from the packed breps. |
| Skipped | Sk | Plane | List | Planes of contacts this diameter did not join. Preview only; Bake skips planes. |
| Skipped Contacts | SkC | PackedContact | List | Same skips as contact objects. Wire to a second Dowel Column `C` with a smaller `Dia`, and the same Offcuts into `Oc`. |

`Dowels` stays at `Dia`. Clearance is only on `Holes`, so a solid difference of `Dowels` cuts a hole the same size as the pin. Vertical (`Z`) contacts are not dowel pairs and are left off `SkC`.

### Legacy Dowel Placer (`DowelPlace`)

Hidden. The earlier placer that stood pieces on full-height vertical dowels. GUID `C4A91E72-6B38-4F05-9D14-2E7B8A0C5F61` is unchanged, so a canvas that already contains it still opens, under this name. It is not on the packing tab. Use **Dowel Column** for dowels through a packed stack.

---

### Packed Contacts (`PackContacts`)

**What it does:** Lists every **face-to-face** contact between packed Offcuts (Z beds and XY stitches). Does not cut wood. One contact per pair (Z wins if a pair also shares an XY face).

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Packed Offcuts | Oc | Offcut | List | — | Same list Contact Tenon will cut. |
| Tolerance | T | Number | Item | `0.01` | Maximum gap treated as a face contact. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Contacts | C | PackedContact | List | Pair indices, axis, overlap rectangle, center plane. |
| Planes | P | Plane | List | Contact planes at overlap centers. Preview only; Bake on this component skips planes. |
| Rectangles | R | Curve | List | Overlap rectangles. |
| Axis | A | Text | List | `Z`, `X`, or `Y`. |

---

### Select Contacts (`PickContacts`)

**What it does:** Filters packed face contacts. No geometry.

Old canvases may still show nickname `PickJoints`; same component (GUID unchanged). Leftover `Seams` / `Connected` mode strings warn and behave as All.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Contacts | C | PackedContact | List | From Packed Contacts. |
| Mode | M | Text | Item | Auto value list: `All`, `Z` (beds only), `XY` (side stitches). |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Contacts | C | PackedContact | List | Kept subset. |
| Planes | P | Plane | List | Planes of kept contacts. Preview only; Bake on this component skips planes. |

---

### Contact Tenon (`ContactTenon`)

**What it does:** Cuts a **matching tenon** from both members at each selected contact. The same solid is boolean-differenced from both Offcuts; `J` is the tenon body (loose tenon / key), not a male stub left on one stick. Placement is the **center of the shared overlap rectangle**, with X along the longer in-plane side.

Old canvases may still show **Contact Joints** (`PackJoints`); same GUID. Re-wire: `W` is gone and `D` changed meaning (see below).

`D` is the **mill constraint, not the tenon size**. On the old Contact Joints the pocket was `W × D` square; now `JX` and `JY` are real sizes in model units and `D` only sets the floor for them and for `R`. A ¼″ bit (`D = 0.25`) cannot cut a tenon narrower than `0.25″`, nor an inside corner tighter than `0.125″`. Raising `JX` / `JY` to `D` warns; raising `R` to `D / 2` is silent.

Do **not** feed this from Alignment Tenon, or feed packed contacts into Alignment Tenon.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | — | Packed Offcuts (same list / order as Packed Contacts). |
| Contacts | C | PackedContact | List | — | From Select Contacts. |
| Tool Diameter | D | Number | Item | `0.25` | CNC bit diameter. Floors `JX`, `JY`, and `R`; does not set size. |
| Joint X | JX | Number | Item | `1` | Tenon size along the overlap long side. Raised to `D` if smaller. |
| Joint Y | JY | Number | Item | `1` | Tenon size along the overlap short side. Raised to `D` if smaller. |
| Depth | Dep | Number | Item | `0.5` | Total depth, centered on the contact. Clamped to thinner member / 3. |
| Tool Radius | R | Number | Item | `0.125` | Corner fillet. Raised to `D / 2` if smaller (silent); capped below `min(JX, JY) / 2`. |
| Joint Type | JT | Text | Item | — | Auto value list: `tenon`, `cross tenon`, `custom tenon`. |
| Tenon Count | TC | Integer | Item | `1` | Number of tenons along the long side. |
| Custom Shape | CS | Curve | Item | — | Closed planar curve (custom tenon only). Optional. |
| Clearance | Cl | Number | Item | `0.005` | Gap on each side, including both ends of the depth. Auto slider is `0.001` to `0.01`. `J` is the key; the pocket is larger. |

Skipped when the tenon does not fit inside the overlap inset by `D` on all sides (`JX × TC ≤ long − 2D`, `JY ≤ short − 2D`), depth is 0, custom curve is missing, or the boolean fails. Failed cuts keep the last successful solid.

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Pieces after tenon cuts. |
| Joints | J | Brep | List | Tenon solids (one per tenon). |
| Joint Volume | JV | Number | List | Volume of each `J` solid. |
| Skipped | Sk | Plane | List | Planes of contacts that were not cut. Preview only; Bake on this component skips planes. |
| Skipped Contacts | SkC | PackedContact | List | Same skips as `C` objects. Wire to a second Contact Tenon (`C`) with a smaller `JX` / `JY`; wire this component's `Oc` into that second `Oc`. |

---

### Contact Spline (`ContactSpline`)

**What it does:** Cuts an **edge-open rectangular slot** from both members at each selected contact. The same channel is boolean-differenced from both Offcuts; `J` is the loose key that slides in **after** the two scraps are already stacked. One overlap edge is left open (no `D` inset on the mouth) so the key is not captured. This is the packing spline; Alignment Spline Joints is still the dovetail on a curve chain.

`D` floors `JY` and `R` the same way as Contact Tenon. The key is the full slot, from the open edge to the closed stop (`run − D`). `JX` is still on the component so later pins do not shift, and it does not set length. Closed end and both long edges keep `D` of meat.

Mouth search (first free edge): world **up** (`+Z`) when the contact plane is vertical, then either end of the overlap long side, then either end of the short side. A mouth is free when a probe just outside that edge, as long as the key, misses every packed box except the two members. No free mouth, no fit, depth 0, or a failed boolean → skip (`Sk` / `SkC`).

Typical split: Contact Tenon on `Z` beds, Contact Spline on `XY` stitches. The same contact sent to both components gets both cuts.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | — | Packed Offcuts (same list / order as Packed Contacts). |
| Contacts | C | PackedContact | List | — | From Select Contacts. |
| Tool Diameter | D | Number | Item | `0.25` | CNC bit diameter. Floors `JY` and `R`. |
| Joint X | JX | Number | Item | `1` | Ignored. Key length is the slot, open edge to closed stop. |
| Joint Y | JY | Number | Item | `1` | Slot width across the run. Raised to `D` if smaller. |
| Depth | Dep | Number | Item | `0.5` | Total depth, centered on the contact. Clamped to thinner member / 3. |
| Tool Radius | R | Number | Item | `0.125` | Fillet on the **closed stop** only. Mouth stays square to the edge. Raised to `D / 2` if smaller (silent). |
| Tenon Count | TC | Integer | Item | `1` | Parallel channels across the overlap. |
| Clearance | Cl | Number | Item | `0.005` | Gap on each side of the slot and at the closed stop. Auto slider is `0.001` to `0.01`. `J` is the key. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Pieces after spline cuts. |
| Joints | J | Brep | List | Key solids (one per channel), full slot length. |
| Joint Volume | JV | Number | List | Volume of each `J` solid. |
| Skipped | Sk | Plane | List | Planes of contacts that were not cut. Preview only; Bake on this component skips planes. |
| Skipped Contacts | SkC | PackedContact | List | Same skips as `C` objects. Wire to a second Contact Spline with a smaller `JY`; use this component's `Oc` as that second `Oc`. |
| Direction | Dir | Line | List | Drive-in line per key, open edge toward the closed stop. Same length as the key. Preview only; Bake skips these lines. |

---

### Outside Key (`OutsideKey`)

**What it does:** Cuts a **face key** into the packed column’s vertical skin at seams where both Offcuts share that outer face. The same pocket is boolean-differenced from both members; `J` is the loose key that goes in **after** the stack is up. Horizontal seams on a side face come from Z contacts; vertical seams come from X/Y stitches. Interior seams and stepped faces (one piece set back) are skipped.

The hull is the axis-aligned box of the packed Offcuts. Top and bottom faces are not used. One contact can get a key on more than one side.

`D` floors `JX`, `JY`, and `R` the same way as Contact Tenon. `JX` is along the seam; `JY` is across the seam (half in each piece). Depth is into the face, clamped to the thinner piece’s inward thickness / 3. Rectangular keys are filleted with `R`. A custom curve on `CS` is scaled into `JX` × `JY` and extruded as drawn.

Skip when the seam misses the skin, the key does not fit (`JX × TC ≤ seam − 2D`, `JY / 2` in each piece), depth is 0, the custom curve is missing, or the boolean fails. The cutter overruns the face by `0.01`; `J` stops flush.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | — | Packed Offcuts (same list / order as Packed Contacts). |
| Contacts | C | PackedContact | List | — | From Packed Contacts or Select Contacts. |
| Tool Diameter | D | Number | Item | `0.25` | CNC bit diameter. Floors `JX`, `JY`, and `R`. |
| Joint X | JX | Number | Item | `1` | Key length along the seam. Raised to `D` if smaller. |
| Joint Y | JY | Number | Item | `1` | Key width across the seam. Raised to `D` if smaller. |
| Depth | Dep | Number | Item | `0.5` | Depth into the outer face. Clamped to thinner member / 3. |
| Tool Radius | R | Number | Item | `0.125` | Corner fillet on a rectangular key. Raised to `D / 2` if smaller (silent). |
| Joint Type | JT | Text | Item | — | Auto value list: `rectangular`, `custom key`. |
| Tenon Count | TC | Integer | Item | `1` | Number of keys along the exposed seam. |
| Custom Shape | CS | Curve | Item | — | Closed planar curve (`custom key` only). Optional. |
| Clearance | Cl | Number | Item | `0.005` | Gap on each side in the face, plus extra depth inward. Auto slider is `0.001` to `0.01`. `J` stays flush and at `JX` / `JY`. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcuts | Oc | Offcut | List | Pieces after face-key cuts. |
| Joints | J | Brep | List | Key solids (one per key), flush with the outer face. |
| Joint Volume | JV | Number | List | Volume of each `J` solid. |
| Skipped | Sk | Plane | List | Planes of contacts that were not cut. Preview only; Bake on this component skips planes. |
| Skipped Contacts | SkC | PackedContact | List | Same skips as `C` objects. Wire to a second Outside Key with a smaller `JX` / `JY`; use this component's `Oc` as that second `Oc`. |
| Direction | Dir | Line | List | Drive-in line per key, from outside the face inward. Preview only; Bake skips these lines. |

---

## Fabricate

Move pieces to a machine plane, lay them out for a Fusion import, read/write files, and round-trip Offcut data.

### Orient on Plane (`OrientOc`)

**What it does:** Transforms each aligned Offcut (geometry and all planes) from a chosen local plane onto a target plane — typically World XY for CAM. Also rebuilds a **stock** box (uncut rectangular prism) in the same pose so you can compare blank vs machined shape.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Aligned Offcuts | AOc | Offcut | List | — | Pieces with planes set. |
| Target Plane | TP | Plane | Item | World XY | Where to send the chosen local plane. |
| Plane Index | PI | Integer | Item | `0` | Which Offcut plane to match: `0` Base, `1` First, `2` Second, `3` Average. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Oriented Offcuts | OOc | Offcut | List | Fabricated solids and planes in the new pose. |
| Offcut Stock | OcS | Brep | List | Rectangular blanks (viewport-hidden). |

---

### Lay Out Parts (`LayOut`)

**What it does:** Squares every part to a base plane and parks it either in a row or stacked on one origin. Baking the component writes one Rhino block per scrap. The block name is the scrap number (`Index`). Fusion opens a 3dm of those blocks as components with those names, each origin on the part corner (length on the component Y axis). A loose brep, even with a name, comes into Fusion as Body 1, Body 2, and so on inside one component, so bake **Lay Out Parts** itself and save that 3dm.

Each solid is turned so its **longest edge runs along the base Y axis**, its **middle edge along X**, and its **thinnest edge along Z**. The corner of that frame lands on the base origin (Point) or steps along base X (Line).

**Line** sorts by the scrap number (`Index`, the number written on the piece) from lowest to highest, so the row matches the order you cut them. The same number keeps its incoming order. A brep with no Offcut number stays in input order after the numbered pieces. **Point** does not sort, because the parts share one origin.

Accepts Offcuts (packed or aligned) or plain breps. A part with no planar faces is moved by its world box only; the component warns because that one may still be tilted.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| Parts | G | Offcut or Brep | List | — | Pieces to lay out. Wire the Offcuts, not only the breps, so each block is named with the scrap number. |
| Layout | L | Text | Item | `Line` | `Line` spaces parts along base X, lowest scrap number first. `Point` stacks every part on the base origin, in input order. A value list is added when the input is empty. |
| Spacing | S | Number | Item | empty | Clear gap between parts in `Line`. Leave empty and the gap is the thickest part's smallest side. `0` puts them touching. Ignored for `Point`. |
| Base | BP | Plane | Item | World XY | Plane the parts sit on. Length runs along Y, the row along X, Z up. |
| Scrap Numbers | N | Number | List | empty | Optional numbers in the **same order** as Parts. Used when Parts are bare breps. Do not wire the sorted Used Offcuts list; that order does not match the parts. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Parts | G | Brep | List | Laid-out solids for the Grasshopper preview. Baking this wire writes unnamed breps. Bake the component instead. |
| Offcuts | Oc | Offcut | List | Same pose. Original scrap index and X/Y/Z are kept when the input was an Offcut. |
| Frames | F | Plane | List | Corner frame of each part (viewport-hidden). |

---

### Get Coordinates (`Coords`)

**What it does:** Reads a CSV of **points** (not Offcuts). Each row: `x`, `y`, `z` after splitting on the delimiter.

**Inputs**

| Name | Nick | Type | Access | Default | Description |
| --- | --- | --- | --- | --- | --- |
| File Path | file | Text | Item | — | Path to CSV. |
| Delimiter | D | Text | Item | `;` | Split character (first character only). |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Coordinates | C | Point | List | One point per row. |

---

### Get CSV Files (`CSV`)

**What it does:** Lists every `*.csv` in a folder (top level only, no subfolders).

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Folder Path | F | Text | Item | Directory path. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| File Paths | FP | Text | Tree | One branch per file, containing the full path. |

---

### Offcut to JSON (`To JSON`)

**What it does:** Serializes a list of Offcuts to a JSON file (Newtonsoft.Json). Overwrites the path if the file exists.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | Data to save (including geometry/planes if present). |
| File Path | file | Text | Item | Destination path including filename. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| File Path | file | Text | Item | Same path after a successful write. |

---

### JSON to Offcut (`To Offcut`)

**What it does:** Inverse of Offcut to JSON. Reads a JSON array of Offcuts.

**Inputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| File Path | file | Text | Item | Path to the JSON file. |

**Outputs**

| Name | Nick | Type | Access | Description |
| --- | --- | --- | --- | --- |
| Offcut Data | OcD | Offcut | List | Deserialized Offcuts. |

---

## Suggested wiring

```text
CSV / Excel / Construct Offcut
        ↓ OcD
Curve Alignment  or  Optimized Alignment  ←  design Curve
        ↓ AOc                    ↓ UOc  (next curve or packing)
   Unification (optional)
        ↓
Tenon Joints  or  Spline Joints
        ↓
Find Intersections (centroid curves) → Intersection Joints
        ↓
Orient on Plane → CAM / bake
        ↓
Lay Out Parts (Line or Point) → bake Parts → import the 3dm into Fusion
        ↓
Offcut to JSON  (optional archive)
```

Example Grasshopper files live under `Documentation/Upstream/Examples` and `Documentation/Upstream/Reproduce` as described in the main README.
