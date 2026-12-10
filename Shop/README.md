# Shop

Files for the physical shop, not Grasshopper components. Plugin code for the Fabricate tab stays in `Fabricate/`.

| Path | What it is |
| --- | --- |
| [MeasureMat/](MeasureMat/README.md) | 30×20 in calibration mat for **Measure**. Preferred cut path is Rhino → Universal Laser (`MeasureMat/uls/measure_mat_uls.3dm`). |
| [Fusion/MeasureMat/](Fusion/MeasureMat/) | Alternate: build the same mat as a Fusion solid (CNC pockets). |
| [Fusion/PostParts/](Fusion/PostParts/) | Fusion script that posts one NC file per scrap-named component. Pairs with the Grasshopper **Lay Out Parts** component. |
