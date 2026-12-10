# Documentation

Index for this thesis fork of Spruce Beetle. Original plugin examples and the Offcut Tales demonstrator are unchanged.

## What to read

| Doc | Role |
| --- | --- |
| [Component-Reference.md](Component-Reference.md) | User-facing component catalog. |
| [Packing-Joints.md](Packing-Joints.md) | Thesis spec for the packed-column joint path (Packed Contacts → Contact Tenon / Contact Spline / Outside Key). |
| [Column-Fill-2x2x8.md](Column-Fill-2x2x8.md) | How to pack leftover stock into a 24″ × 24″ × 96″ column (Rhino inches). |
| [Stock-Bank.md](Stock-Bank.md) | Photo stand, **Measure**, and **Stock Bank**. One column with dowels. |
| [../Thesis/](../Thesis/README.md) | Thesis folder: lab notebook ([Thesis-Change-Log.md](../Thesis/Thesis-Change-Log.md)), work timeline ([Timeline/Work-Timeline.md](../Thesis/Timeline/Work-Timeline.md)), graduation calendar, proposal, and submissions. |
| [joint-placement.png](joint-placement.png) | Seam / T-junction placement diagram used by the packing-joints spec. |

Maintainer build/load notes live in [Setup/Grasshopper-Plugin-Dev-Guide.md](../Setup/Grasshopper-Plugin-Dev-Guide.md).

## Data and originals

| Path | Role |
| --- | --- |
| [TestData/](TestData/) | Stock CSVs and JSON twins for packing tests (`index;x;y;z`, inches). |
| [Markers/](Markers/) | Printable ArUco markers used with Measure. |
| [Upstream/Examples/](Upstream/Examples/) | Original Spruce Beetle example `.gh` / `.3dm` and screenshots (read-only). |
| [Upstream/Reproduce/](Upstream/Reproduce/) | Offcut Tales demonstrator (metres CSV, `.gh`, `.3dm`, `.obj`). |
| [../Shop/](../Shop/README.md) | Shop files: Measure mat and Fusion scripts. Not Grasshopper components. |
