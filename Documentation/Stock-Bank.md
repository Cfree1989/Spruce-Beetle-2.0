# Stock bank and photo measure

**Measure** and **Stock Bank** are on the Create tab. Details are in [Component-Reference.md](Component-Reference.md). How a column is packed once **Free** has stock: [Column-Fill-2x2x8.md](Column-Fill-2x2x8.md).

Shop notes from 16 November 2026: the first column took most of a day, including figuring out import, the setup, and the export script. Cutting was about two and a half hours and the build about three, done in segments. The second column took about 30 minutes to import and about two hours to cut and build. Cutting and stacking are fast enough. The slow work is measuring each board and getting new boards into the old unused groups.

---

## What the plugin does today

Each physical board is an **Offcut**. The number written on the board is the Offcut **Index**. A stock file is one row per board, `index;x;y;z`, in the Rhino document’s units. Test stock is in inches. **CSV to Offcut** (`CSV 2 Oc`) reads that file.

**Remaining Offcuts** (`Remain`) makes the leftovers. Merge every stock CSV into **Pile**. Merge each packed column `Oc` into **Used**. The output is Pile with those scrap numbers removed. One pin takes one wire, so a Grasshopper **Merge** sits in front of each pin whenever a column has more than one source.

That is the list-making the stock bank is meant to replace.

---

## The stand

The camera looks straight down and does not move during a session. A measuring square of known side length stays in the frame. Boards are laid flat in that view, on the square or beside it, with the square still visible.

The square is the scale. **Square** is the length, in inches, of the long leg from the corner to the last mark you can see in the frame. Type that once. A top-down photo can see length and width. It cannot see thickness. Thickness is the pile setting for the boards being photographed.

The first check of a session is one board already measured with a tape. When the readout matches the tape, the rest of the pile uses the same setup.

---

## One bank

**Stock Bank** is one component. It remembers every scrap in the Grasshopper file: scrap number, thickness, width, length, and whether a column has claimed it. It can keep writing that same record out to one CSV.

Two things change the bank.

- **Measure** accepts a board. That board is added.
- **Claim Column** takes the packed `Oc`. Press **Claim** on that component. Those scrap numbers are marked used in the bank. The wire does not go back into the bank, so Grasshopper does not call it a loop. **Release** puts those numbers back into **Free**.

**Free** is every scrap in the bank that no column has claimed. The next column reads **Free**. There is no leftovers list and no merge.

A group is a thickness. The 1.5-inch pile is every free scrap whose thickness is 1.5. A new 1.5-inch board joins that pile because Accept wrote it into the bank.

---

## Session

1. Open the file. The bank already holds the scraps from earlier columns, used and free.
2. Set the measuring square’s real side on **Measure**.
3. Lay one taped board in the frame. Continue once the inches match.
4. Sort the floor into piles that share a thickness.
5. Set **Measure** to the first pile’s thickness. The window shows the next scrap number, one higher than the highest number already in the bank.

## Each board

1. Read the number on the window.
2. Write that number on the board.
3. Lay the board in the frame. The square stays visible.
4. The window draws a rectangle and shows length and width.
5. If the outline sits on a split or a dark edge, drag a corner onto the board you mean.
6. Accept.

Accept stores that Offcut under the number just written. The window advances to the next number. **Free** updates, and the new board is available to pack.

If the rectangle is wrong, fix the corners and accept that same board. The counter moves only after Accept, so the number already written on the wood is still the number being stored.

When the pile is finished, change the thickness and keep going.

## Pack the next column

Wire **Free** into **Bond Column**. **Label Offcut Numbers** sits on that packed `Oc`, and **Dowel Column** takes the labeled `Oc`. The letter cut and the dowel holes are on the same solids.

Wire **Bond Column** `Oc` into **Claim Column**, then press **Claim** on **Claim Column**. Those numbers leave **Free**. They keep the numbers written on them. The number cut into the face is that same integer.

The following column reads the same **Free** output. It sees boards photographed since the last pack, and it does not see boards already claimed.

---

## Canvas

```text
Measure Oc ──► Bank Add

Bank Free ──► Hold Stock ──S──► Bond Column ──Oc──┬─► Label Offcut Numbers ──Oc──► Dowel Column
Box 24×24×96 ─────────────────────────────────────┘                             
                                                   └─► Claim Column
```

Each column gets its own **Hold Stock**. **Take** copies the free scraps into that hold. After that, a new CSV on **Seed** and a claim on another column leave this column’s pack alone. Press **Take** on the next column only when you want it to pick up the leftovers.

The line under **Hold Stock** stays **N boards available** while any of those boards are still unused, and switches to **N boards used** once the bank has marked all of them used. It stays on **used** until **Take**. A second **Claim** on that same column does not take a new pack.

**Undo** on **Claim Column** puts back the last click, then the one before it. You do not delete the bank. **Release** still only returns the scraps on that column’s `Oc` wire.

**Measure** does not need a wire for the scrap number. The window reads **Next** from the **Stock Bank** on the canvas. **Square** is the visible length of the long leg. **Thickness** is the pile in front of the camera.

A board that does not fit in the photo is typed on **Stock Bank**. Set **Thickness**, **Width**, and **Length**, then press **Enter**. The scrap number is **Next**. Write that number on the board. Press **Enter** again to store another board of the same size. Wire **Number** only when you mean to replace a scrap that is already stored.

**Bond Column** keeps the wide faces aligned so the dowels run through the stack. Leave its stagger and bond at the defaults. **Label Offcut Numbers** cuts the scrap number into an exposed face. **Dowel Column** takes that labeled `Oc`. Leave the dowel diameter at 1/2 inch. **Claim Column** takes the other **Bond Column** `Oc` wire. Press **Claim** on **Claim Column** when that column is the one you are going to build.

**Packed Contacts** is not on this canvas. Add it on the same packed `Oc` when the column also gets keys.

---

## Components to build

**Stock Bank**, **Measure**, and **Claim Column** are in the plugin. Packing, cutting, and labeling stay on **CSV to Offcut**, **Bond Column**, **Bin Packing EB-AFIT**, **Dowel Column**, **Used Offcuts**, and **Label Offcut Numbers**.

### Stock Bank (`Bank`)

Holds every scrap in the Grasshopper file and writes the same record to one CSV.

| Pin | Direction | What it is |
| --- | --- | --- |
| Add | In | The Offcut just accepted by **Measure**. Stored under the scrap number already written on the board. |
| Seed | In | Optional. An existing stock list, usually from **CSV to Offcut**, loaded once so scraps 1 and up are in the bank before the first photo. |
| Thickness, Width, Length | In | One board that does not fit in the photo. **Enter** stores it. |
| Number | In | Optional. Empty uses **Next**. A wired number replaces that scrap. |
| Free | Out | Every scrap not yet claimed. This feeds the next packer. |
| Next | Out | The next scrap number: one higher than the highest index already in the bank. **Measure** displays this before Accept. |

### Claim Column (`Claim`)

Takes the packed `Oc` and a button. It has no output wire, so it can sit downstream of the bank without a loop.

| Pin | Direction | What it is |
| --- | --- | --- |
| Offcuts | In | Packed `Oc` from **Bond Column**. |
| Claim | Button | Marks those scrap numbers used in the **Stock Bank** on the canvas. |
| Release | Button | Puts those numbers back into **Free**. |

Accept and Claim write into the bank when the user commits them. A Grasshopper solve does not rebuild the bank from the wires, so **Free** can feed a packer whose `Oc` comes back to **Claim** without a merge.

### Measure (`Measure`)

Opens the camera window. The camera stays fixed over the square.

| Pin | Direction | What it is |
| --- | --- | --- |
| Square | In | The measuring square’s real side, in document units. Set once per session and checked against a taped board. |
| Thickness | In | The pile in front of the camera. A top-down photo cannot see this. |
| Next | In | Optional. Leave it empty. The window reads **Next** from the **Stock Bank** on the canvas. Wire a number only to override that. |
| Offcut | Out | One Offcut after Accept: that scrap number, the pile thickness, and the length and width from the photo. Wire this to **Add**. |

The window draws the rectangle, shows length and width, and lets a corner be dragged when the edge is wrong. The number advances only after Accept. Reject leaves the bank unchanged, and the number already on the board is still **Next**.
