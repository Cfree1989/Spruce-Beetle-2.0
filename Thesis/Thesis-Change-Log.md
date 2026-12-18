# Thesis Change Log

Working lab notebook for the master’s thesis on the Spruce Beetle Grasshopper plugin. This is **not** a user-facing changelog.

Original plugin: Dominik Reisach, *Spruce Beetle*. This repo (`Spruce-Beetle-2.0`) is a working copy for thesis development.

---

## Active research focus

<!-- Update this when the research question or primary workflow changes. The agent reads this when writing Motivation. -->

Pack leftover rectangular offcuts into a **2′ × 2′ × 8′ (24″ × 24″ × 96″) column** with Bin Packing EB-AFIT (Rhino inches). **Stagger Column**, **Spine Column**, and **Bond Column** are alternate packers for that box: stagger neighboring ends, stand 1–4 long scraps on the floor first, or keep every wide face pointing one way and offset the seams in plan so the dowels join one body. Bin Packing EB-AFIT stays the comparison. Joints: **Packed Contacts → Select Contacts → Contact Tenon** (captured blind keys), **Contact Spline** (edge-open keys), or **Outside Key** (face keys on the column skin after the stack). **Dowel Column** ranks horizontal through-dowels on the packed stack (widest vertical face, diameter and clearance). The full-height vertical placer is hidden as Legacy Dowel Placer. Alignment Tenon / Spline stay on the curve tab. Packed Stacks was deleted. Spec: [Packing-Joints.md](../Documentation/Packing-Joints.md).

Related guides already in the repo:

- [Documentation/README.md](../Documentation/README.md) — what each doc is for
- [README.md](README.md) — what is in this Thesis folder
- [Literature/README.md](Literature/README.md) — papers on irregular timber, offcuts, scanning, and digital fabrication
- [Timeline/Work-Timeline.md](Timeline/Work-Timeline.md) — dated order of the modeling work
- [Packing-Joints.md](../Documentation/Packing-Joints.md)
- [Component-Reference.md](../Documentation/Component-Reference.md)
- [Column-Fill-2x2x8.md](../Documentation/Column-Fill-2x2x8.md)
- [Stock-Bank.md](../Documentation/Stock-Bank.md) — design for the photo stand and one live stock bank
- [Grasshopper-Plugin-Dev-Guide.md](../Setup/Grasshopper-Plugin-Dev-Guide.md)

---

## How to log

1. Put the **newest entry at the top** of the Log section (reverse chronological).
2. One entry per coherent change (one feature, fix, experiment, or docs/setup batch).
3. Copy the template below; fill every field. Use `N/A` only when a field truly does not apply.
4. Types: `feature` | `fix` | `experiment` | `docs` | `setup`
5. Log failures and reverted approaches — they are thesis evidence.

### Entry template

```markdown
### YYYY-MM-DD — <type>: <one-sentence summary>

- **Motivation:** Which thesis question or workflow this serves (see Active research focus).
- **Files:** Paths touched.
- **Before → after:** Observable Grasshopper / plugin behavior.
- **Result / observation:** What we learned (including failures).
- **Follow-ups:** Next tests, docs, or open questions.
```

---

## Log

### 2026-12-18 — fix: Refuse implausible lens calibrations (second live calibration warped every frame)

- **Motivation:** User: "after all this calibration the detection lines just keep on moving constantly." Screenshot: straightened frame visibly warped (mat edges bowed, picture pulled into the middle); outline on the left ~60 % of a pale board; readout 3.59 × 16.35 in; status `camera 64.8 in up`, `Steady: kept exposure -8`.
- **Diagnosis:**
  - Second live calibration (2:52 PM, 13 views) had RMS **0.87 px** (passes a fit-only check) but fx **3284** / fy 3291 (C920 at 1080p ≈ 1360 from 70.42° HFOV), k2 **−12.2**, k3 **+89.3**. Same signature as the synthetic flat-views run (fx ≈ 19,000): with too little tilt the focal length is unobservable and the radial terms absorb it. The wrong focal length also drove the camera-height solve to 64.8 in, so the top-face scale was wrong.
  - Separately the board's right part was pale and glossy under the lamp, so the wood mask split it at a different place frame to frame (the jumping outline).
  - The tape check logged at 3:03 PM (3.64 × 13.42 vs 3.48 × 12.875) was taken through this model with Thickness 0.125 in; not usable as accuracy evidence.
- **Action:** Calibration file renamed to `lens-137bf10a-1920x1080.rejected-1452.txt` (kept, not loaded).
- **Files:** `Create/LensModel.cs`, `Create/Measure_GH.cs`
- **Before → after:** Any solved model was saved and applied → `LensModel.Implausible` refuses models with RMS > 1 px, fx or fy outside 0.75–1.35 × the 70.42° nominal, fx/fy more than 5 % apart, or straightening that moves a frame corner more than 6 % of the width. Applied when solving and when loading a saved file. Calibrator also counts tilted views (log side ratio > 0.12) and needs 5 before solving; status shows views and tilted views.
- **Result / observation:** Synthetic tilted set (15 views, 5 tilted) accepted, fx 1358. Both live calibrations refused: 2:52 "Focal length 3284 px is not plausible (about 1360)"; 2:46 "Fit 1.79 px is worse than 1 px". Compiles to `obj` / `Compiled`; Rhino locked `bin`.
- **Follow-ups:** Lens correction is optional; the uncorrected reading was within 0.065 in on the bark board. Recalibrate only with a rigid board and deliberate ~30° tilts. Fix the lamp glare on pale boards, then Lock. Consider deleting the 3:03 check row.

### 2026-12-18 — feature: Lock button holds the picture settings

- **Motivation:** User: "sometimes the lighting gets perfect but then it changes. can i have a button that stops it from changing?" The changes come from Measure itself: Auto on every camera open, and the steadiness search re-tuning when readings spread.
- **Files:** `Create/CameraTune.cs` (`Held`, `ReadHeld`, `ApplyHeld`, `LoadHeld`, `SaveHeld`), `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** No way to freeze a good look across re-tunes or sessions → **Lock** reads exposure, brightness, white balance and focus from the camera (gain from Measure's own last write, since C920 gain reads back wrong below 64), saves them per camera to `%APPDATA%\SpruceBeetle\measure-lock.txt`, stops Auto and the steadiness search, and disables the sliders. On camera open a held look is applied (again after 1.5 s, because the C920 was seen to fall back to auto exposure when a stream starts) instead of running Auto. **Unlock** or **Auto** removes the hold.
- **Same session:** First live lens calibration: 20 views, RMS **1.79 px**, fx 1559 / fy 1554 (C920 at 1080p expected ~1360–1430), k1 0.173, k2 −0.955, k3 1.736, tangential p1 −0.0065, p2 −0.0072. Judged unreliable (large opposing radial terms and non-zero tangential terms point to blurred, defocused or non-flat views). Deleted at the user's request; Measure runs uncorrected until a recalibration.
- **Result / observation:** Builds to `bin` and `Compiled`. Not yet run live.
- **Follow-ups:** Consider refusing to save lens calibrations above ~1 px RMS. Recalibrate with the sheet on rigid board, near mat height, pausing at each pose.

### 2026-12-18 — feature: Measure size-accuracy tools: per-board thickness, tape checks, lens calibration, full-resolution outline

- **Motivation:** User: "size is most important by far." Suggestions ranked from this session's findings and sources (reference-part correction, [arXiv 2508.03721](https://arxiv.org/abs/2508.03721); gauge R&R practice, [Kyptec](https://www.kyptec-automation.com/blogs/posts/machine-vision-gauge-rr); learned/standard lens correction, [PRISM 2019](https://duongnhatthang.github.io/pdfs/PRISM19.pdf)). User chose four: thickness field, tape-check log, lens calibration, full-resolution outline. Learned correction from checks deferred until checks exist. No-code steps suggested alongside: reference test of 6–10 known pieces at several mat positions, and checking the printed mat with a steel rule (marker outer corners 29.50 × 19.50 in).
- **Files:** `Create/Measure_GH.cs`, `Create/LensModel.cs` (new), `Create/MeasureCheckLog.cs` (new), `Create/MarkerScale.cs` (`RefineEnvelope`, `CameraHeightInches` with intrinsics, `PreloadNative` internal), `Create/BoardMeasure.cs` (`FromBitmap` with intrinsics, `SharpenedSides`), `Shop/LensCheckerboard/lens_checkerboard_letter.pdf` and `.png` (new: 10 × 7 squares of 1.00 in, 9 × 6 inner corners, 300 dpi letter), `Documentation/Component-Reference.md`
- **Before → after:**
  - **Thickness:** component input only, shown as text → numeric field in the window (3 decimals, 1/16 steps). Overrides the input for measuring and Accept; a changed input takes over again. Changing it clears the median history and re-measures. Sensitivity at ~27.3 in camera height: 0.1 in thickness error ≈ 0.37 % size error.
  - **Check:** none → dialog for tape width and length (parses `5 3/8`, `5-3/8`, `28 5/8"`, `5.375 in`); appends a row to `%APPDATA%\SpruceBeetle\measure-checks.csv` (reading, tape, error, thickness, exposure, gain, brightness, camera height, markers, fitted edges, sharpened sides, lens corrected, board centre on mat, angle, readings in median, spread) and shows running bias and RMS for width and length.
  - **Lens:** none → `LensModel.Calibrator` collects 9 × 6 checkerboard views (fast detection on a 960 px copy, sub-pixel corners at full size; a view is kept only if moved > 8 % of frame width, resized > 10 %, or tilted differently by > 0.06 in log side ratio), solves `Cv2.CalibrateCamera` at 20 views or on Finish with ≥ 8, saves per camera moniker and frame size. Every camera frame is then remapped on the camera thread (`GetOptimalNewCameraMatrix` alpha 1, so no picture is cropped), and the straightened camera matrix replaces the 70.42° FOV guess in the camera-height solve. Photos opened from file are not remapped.
  - **Outline:** rough box (700 px mask, plus guarded edge fit) was final → `RefineEnvelope` walks every side on the full photo: orange profile (R − B) ±reach (1.5 mask px + 3, min 6 px) at 0.5 px steps, averaged over 3 px along the side; station kept when board is ≥ 20 more orange than background; outermost half-level crossing; side moved parallel to the 95th percentile of crossings (needs 30 % of stations). Runs on every frame (self-limits where colour contrast is low).
- **Result / observation:**
  - Outline: the saved 1920 × 1080 frame of the 5 3/8 × 28 5/8 bark-edge board: 5.47 × 28.58 → **5.44 × 28.59 in** (3 of 4 sides sharpened); same at Brightness 107: 5.45 × 28.59. Direct pixel measurement of that frame's wood: max 5.45 in. Remaining +0.065 in vs tape is now inside the image itself (lens, mat print scale, or tape reading), not the outline.
  - Lens: synthetic test (18 renders of the checkerboard at 28 in through K fx 1360, cx 965, cy 538, k1 0.12, k2 −0.25, k3 0.10, tilted ±0.5 rad): first run with near-flat views gave fx ≈ 19,000 (focal length unobservable without tilt). With tilted views: fx 1358.0 / fy 1358.2, cx 966.0, cy 535.8, k1 0.116, k2 −0.224, RMS 0.18 px from 15 kept views. View filter initially rejected same-place tilted views; tilt check added.
  - Inch parser: `5 3/8` 5.375, `5-3/8` 5.375, `28 5/8"` 28.625, `3/8` 0.375, `5.375 in` 5.375, `11 1/16` 11.0625; `abc` and `5 3/0` rejected.
  - Builds to `bin` and `Compiled`. Window features not yet run live.
- **Follow-ups:** Live: calibrate the C920 lens (20 views), then re-measure the bark board and do tape checks on 6–10 pieces spread over the mat. Check the mat print with a steel rule. Once ~10 checks exist, decide whether a learned correction is needed (and what it should depend on: position, edge type, thickness).

### 2026-12-18 — fix: Edge fit may only tighten the rough box into a rectangle

- **Motivation:** Live reading **5.57 × 28.67 in** (`3 of 4 edges fitted`, median of 3, ±0.00) for a pine board with a bark edge and an angled end, taped at **5 3/8 × 28 5/8 in**. User confirmed the tape width is the maximum across, bark included.
- **Diagnosis (full 1920 × 1080 frame captured with Measure closed; plugin's `BoardMeasure.FromBitmap` and `MarkerScale.FitEdges` called by reflection; exposure −8, gain 0):**
  - Wood pixels mapped through the mat layout with the top-face scale: width **5.38–5.45 in** across 14 stations (median 5.42, max 5.45).
  - `FromBitmap` on that frame: **5.47 × 28.58 in**, `0 of 4 edges fitted` (rough box only). Same at Brightness 107.
  - `FitEdges` with the narrow search (non-mat path, 11 px): all sides fitted but a corner moved past 3 × search, so the whole fit was discarded. With the wide mat search (33 px): "fitted 4", but the left end jumped ~49 px outward (≈ 1 in) and the angled right end skewed the bottom-right corner.
  - Conclusion: the rough box (min-area rectangle of the board mask) already matches the board's widest extent; the fitting step, on an angled end or bark edge, locks onto the wrong step and pushed the live reading ~0.1 in wider.
  - Separate finding: a camera stream started by another program reverted the C920 to auto exposure (frame fully blown at "−8" set before start); setting exposure after the stream starts held. Measure already sets it after start.
- **Files:** `Create/BoardMeasure.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Any FitEdges result with ≥ 1 fitted side replaced the rough box → kept only if no side grows past rough × 1.005 + 2 px and every corner stays within 2° of square; otherwise the rough box is used and the status reports 0 fitted.
- **Result / observation:** Guard rejects both wide-search fits from the frame and accepts a 2 px inward fit. That frame reads 5.47 × 28.58 in (tape 5.375 × 28.625): +0.10 / −0.05 in. Live, after reload with the lamps re-arranged: **5.47 × 28.59 in, median of 10, ±0.00**; steadiness search kept exposure −7 (no bands), gain 0. User: "this lighting looks great and the size looks good too."
- **Follow-ups:** Re-measure the same board live. Remaining +0.05–0.1 in on width matches the mask including the soft transition pixels at the bark edge; consider a full-resolution mask edge before the min-area rectangle if more is needed.

### 2026-12-18 — feature: Measure tunes the camera by how steady the readings are

- **Motivation:** User, after the exposure search: "much much better"; asked whether detection and adjustment could talk to each other, so a jumpy reading drives further adjustment until it is steady, and asked for research.
- **Sources:** Task-driven exposure control picks exposure by what the vision task gets out of the image rather than brightness: Shim et al., *Gradient-based Camera Exposure Control for Outdoor Mobile Platforms* (IEEE TCSVT 2018, [arXiv 1708.07338](https://arxiv.org/abs/1708.07338)), maximising gradient information; Zhang, Forster, Scaramuzza, *Active Exposure Control for Robust Visual Odometry in HDR Environments* (ICRA 2017, [pdf](https://www.ifi.uzh.ch/dam/jcr:cc5c71f1-3491-4c7e-9490-bb16278aa75e/ICRA17_Zhang_updated.pdf)), percentile-of-gradient metric. Metrology practice judges a setup by repeated measurements of a stationary part (gauge R&R; [Kyptec](https://www.kyptec-automation.com/blogs/posts/machine-vision-gauge-rr)), wants edge contrast without clipping at the edge ([Quality Magazine](https://www.qualitymag.com/articles/98336-tips-on-making-precision-measurements-with-machine-vision-part-2)), and treats auto-tuning as a setup aid with settings fixed during acquisition ([Lumaspec](https://lumaspecvision.com/blogs/learn/lock-exposure-gain-and-focus-for-repeatable-machine-vision)).
- **Design choice:** Use the measurement's own repeatability as the score (closest to the thesis task: board size), not an image-gradient proxy. Search as a setup step, then hold settings, per the metrology sources; re-run only when an unmoved board's readings spread out.
- **Files:** `Create/Measure_GH.cs`, `Create/BoardMeasure.cs` (`FittedEdges`), `Documentation/Component-Reference.md`
- **Before → after:**
  - New steadiness search after Auto, once a board is in view. Candidates: Auto's exposure/gain, exposure ±1 (within −11…−5), and gain ×0.5 and ×1.5 (+8) when gain > 0. Each: set, wait 0.7 s, take 8 readings. Score = robust σ (1.4826 × MAD) of short side + of long side + 0.5 × missed share + 0.02 × unfitted edges per reading + clipped share when above 5 %. Keep the lowest; hold it.
  - Re-trigger: 10 readings of the same board with robust σ (worse side) > 0.05 in and > 2 × the spread the last search reached; 30 s cooldown. Slider moves stop all tuning until **Auto**.
  - Status line split: board reading on the first line, camera tuning on a second line (before, each measurement overwrote Auto's result within 250 ms). Readout adds `±` spread.
- **Result / observation:** Compiles (Rhino locked `bin`; `Compiled` updated). Not yet run live. Limitation: a setting can be steady and still biased (e.g. clipped mat consistently stretching an edge); steadiness does not replace the lighting fix.
- **Follow-ups:** Live check with a still board: watch the second status line step through candidates, then the `±` value. Log chosen settings and spread with diffused vs. direct lamps.

### 2026-12-18 — feature: Measure runs its own exposure search on the mat

- **Motivation:** User asked for Measure to auto-adjust, using settings found online or on GitHub.
- **Sources:** OpenCV forum (C920e via OpenCvSharp, settings drifting): "if you want reproducible results, you should aim to disable auto-anything" ([thread](https://forum.opencv.org/t/c-wpf-opencvsharp4-obtaining-all-camera-initial-settings/17806)). C920 v4l2 setups lock exposure, white balance and focus, with gain low and brightness/contrast/saturation at 128 ([jwhendy gist](https://gist.github.com/jwhendy/12bf558011fe5ff58bd5849954e84af4), [BrodieRobertson fixcam](https://github.com/BrodieRobertson/scripts/blob/master/fixcam)). Software exposure loops meter highlights rather than the mean, e.g. the p90–p95 band in [openmantaclaus camera_control.py](https://github.com/kushagra77/openmantaclaus/blob/main/src/cv/cv/utils/camera_control.py).
- **Files:** `Create/CameraTune.cs` (saved-settings file, settle-and-lock and auto exposure removed; `StartSearch`, `LockColor`, `SetGain`, `ExposureStep` added), `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Camera auto exposure settled for 1.5 s then froze (or a saved exposure/brightness was applied) → camera auto modes off. Start: brightness/contrast/saturation to defaults, exposure −7, gain 0, white balance and focus on auto for 1.5 s then locked. Then Measure meters the middle 60 % of the frame (every 6th pixel): 95th-percentile luminance and share of pixels with any channel ≥ 250. Each step waits 0.5 s. Clipped (> 1 %) or above 240: gain down, then shorter exposure (−7 first; −8 to −11 only if still clipped). Below 200: longer exposure (to −5) when doubling stays ≤ 240, else gain up. Up to 16 steps. Status reports the settings, mat level, clip share, and says when the light is too strong at −11 or too weak at full gain. New **Auto** button reruns it; slider moves stop it (manual for the session). `%APPDATA%\SpruceBeetle\measure-camera.txt` no longer used.
- **Result / observation (live C920, current shop lamps, Rhino closed, harness calling the built `ExposureStep`):** −7: mat 254, 88.1 % clipped → −8: 87.0 % → −9: 53.5 % → −10: 29.0 % → −11: mat 237, 9.2 % clipped → TooBright. First build stopped at −9 (52 % clipped), so the floor was moved to the camera's −11. The lamps are too strong for the C920 even at 1/2048 s; the search now says so instead of silently clipping.
- **Follow-ups:** Diffuse or bounce the clamp lamps and rerun Auto; expect it to settle at −7 or longer with no bands. Then re-measure the 3.48 × 11.06 board.

### 2026-12-18 — fix: Measure locks white balance and focus; readout is a 10-frame median

- **Motivation:** User: "why its so jumpy and constantly off". Listed causes (auto white balance still on, flicker bands below −7, per-frame readout with no smoothing; clipping, lamp glare, uncorrected lens distortion, Thickness for bias). User chose two code fixes: lock white balance and focus, and a median readout.
- **Files:** `Create/CameraTune.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:**
  - Camera start set white balance and focus to auto with exposure; only exposure was frozen, and only when nothing was saved → white balance (VideoProcAmp 7) and focus (CameraControl 6) run auto for the 1.5 s settle, then freeze at their settled values every time. With a saved exposure the settle freezes colour only. Moving the Exposure slider during the settle keeps the user's exposure but still freezes colour (the Brightness slider no longer cancels the settle).
  - Readout and Accept used the latest frame's corners → median of up to 10 recent live readings (short and long side separately) for the same source. History resets on Detect, click, new camera or photo, or when a reading differs from the median by more than 0.75 in (new board). Dragged corners bypass the median. Readout shows `(median of N)`.
- **Result / observation:** Builds to `bin` and `Compiled`. Not yet run live. Bias sources (clipping, glare, lens) are unchanged by this.
- **Follow-ups:** Watch the readout spread with lamps diffused; compare median against the 3.48 × 11.06 board.

### 2026-12-18 — fix: Slider buttons placed on open; glare traced as the length error

- **Motivation:** User: − / + buttons hidden or under the "Exposure" label until the window was resized. Reading **3.31 × 12.02 in** for the 3.48 × 11 1/16 board; status `4 markers on the mat layout, off by 0.034 in ... 3 of 4 edges fitted ... Top face, camera 27.3 in up`. User taped 28 in from the camera face to the mat.
- **Files:** `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Slider row laid out only on bar `Resize` → same layout also runs on form `Load`.
- **Observation, height:** 27.3 vs 28 in changes the top-face factor from 0.9451 to 0.9464 (0.14 %, about 0.016 in on 11 in). Not the cause. PnP finds the lens's optical centre, which sits behind the camera face.
- **Observation, length (screenshot analysis, mat-layout mapping, 28 in correction):** Along the board's mid rows, warmth (R − B) is 85–110 to about pixel 644, then 45–57 across a yellow lamp hot spot on the mat to about 665. The outline ran into that spot. Wood start 358 → end ~645 gives about **11.08 in** against 11.06 taped. Red reads 196–200 on both wood and mat (clipped at Exposure −9, Brightness 48), and pale grain mid-board also reads R − B 45, so colour alone cannot split this pine from the hot spot.
- **Correction to earlier advice:** Brightness is applied after the sensor; it darkens the preview but does not undo clipping. Docs now say to dim, move or diffuse the lamps.
- **Follow-ups:** Re-shoot with lamps bounced or diffused and Exposure −7, Brightness near 128, check red is below clipping on the mat. If glare persists, consider ending the mat outline at the strongest warmth step (≈ 99 → 57 here) rather than the colour mask.

### 2026-12-18 — feature: − / + step buttons on the Measure sliders

- **Motivation:** User asked for plus and minus buttons for fine-tuning the Exposure and Brightness sliders.
- **Files:** `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Sliders could only be dragged → a − button left and a + button right of each slider move it one step (exposure one stop, brightness one unit) and go through the same label, 200 ms debounce, camera write and save as a drag. Layout recomputed on resize so the buttons stay beside their sliders.
- **Result / observation:** Builds to `bin` and `Compiled`. Not yet seen in the live window.
- **Follow-ups:** If one brightness unit is too fine, raise the step.

### 2026-12-18 — fix: Measure darkens with Brightness, holds gain at its floor

- **Motivation:** User: "gain is acting weird. i lower it and it gets brighter so i make it higher and it gets even brighter than before."
- **Diagnosis (live C920, Rhino closed, 1920 × 1080 @ 30, mean frame brightness 0–255 sampled every 8th pixel):**
  - Gain readback is wrong below 64: set 0 → reads 109, 16 → 173, 32 → 237, 48 → 255; 64 and up read back as set. `HRESULT` was 0 every time.
  - Exposure −7 gain sweep 0 → 255: mean 238 → 254 (white mat near clipping across the range).
  - Exposure −8: set 0 (read 109) → 215, set 64 (read 255) → 242.
  - Brightness at exposure −7, gain 0: 128 → 238, 112 → 230, 96 → 218, 80 → 205, 64 → 191, 48 → 178; reads back as set.
  - Measure read gain back into the slider, and the settle-lock froze gain by reading it and writing the same number back, so a low gain could come back as a high one. Saved file held exposure −8, gain 169.
- **Files:** `Create/CameraTune.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Exposure + **Gain** sliders → Exposure + **Brightness** sliders (VideoProcAmp 0). Gain is set to its minimum on saved-apply and on settle-lock; no gain readback is written back. Settle-lock still holds exposure at −7 or longer. Saved line format adds a fourth column `brightness`; older three-column (gain) lines are ignored.
- **Result / observation:** Builds to `bin` and `Compiled` (includes the mat-layout mapping fix below). Not yet run in the Measure window.
- **Follow-ups:** In Measure, Exposure −7 and lower Brightness until the mat is just under white and the board shows grain; then re-measure the 3.48 × 11.06 board.

### 2026-12-18 — fix: Measure maps the photo with the mat's known marker layout

- **Motivation:** Live reading **2.86 × 9.82 in** for a board taped at **3.48 × 11 1/16 in**; camera taped at 28 in. Status: `4 markers disagree, so each was used alone ... Top face, camera 27.3 in up. White mat.` Camera height estimate matched the tape; the outline sat on the board.
- **Diagnosis:** The joint mapping only knew each marker is a 2 in square; marker places relative to each other were left free. When that fit exceeded 0.1 in, the code used each marker alone, extrapolating a 2 in square across an 11 in board (both sides read small, by different amounts). The mat layout was already coded for the camera-height estimate (`MatCorners`) but not used for mapping. Offline test on the user's screenshot (Python OpenCV, same dictionary): all four markers fit the printed 30 × 20 layout at **0.038 in rms** (0.066 max), so the mat was flat; mapping the green box through that layout gave **3.63 × 11.33 in** after the 28 in top-face correction. The remaining ~0.15 / 0.27 in is at least partly the screenshot's scale (about 25 px per inch, outline drawn a couple of pixels outside the board).
- **Files:** `Create/MarkerScale.cs`, `Create/BoardMeasure.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Mapping order: shared 2 in-square fit → per-marker fallback. Now: mat layout first (homography from every corner of markers 0–3 to its printed spot; needs 2+ markers; accepted when rms ≤ 0.15 in) → shared 2 in-square fit → per-marker. Status reads `N markers on the mat layout, off by X in.`
- **Result / observation:** Compiles to `obj` / `Compiled`; Rhino locked `bin`. Not yet run live. Same frame was at Exposure −9 (bands), gain 109.
- **Follow-ups:** Reload, re-measure the 3.48 × 11.06 board at full camera resolution; expect the status to say "on the mat layout". If a steady few percent remains, check C920 lens distortion near the frame edges and the board-top height scale.

### 2026-12-15 — fix: Reopened Measure stuck at "Opening…"; camera reset to defaults

- **Motivation:** After the off-thread build, user closed Measure and reopened it: black preview. User also asked to set every camera setting back to default.
- **Diagnosis:** Status read `Opening HD Pro Webcam C920...`; Windows listed the C920 as OK. The camera is opened from the window constructor, before the window has a handle. The background open finished and posted `StartCamera` through `OnUi`, which dropped calls when `IsHandleCreated` was false. First open worked because AForge's capability listing took long enough; AForge caches that list per camera, so the reopen finished early and the start was lost. Separately, the stop task was per window, so a new window did not wait for the closed window's camera to let go.
- **Files:** `Create/Measure_GH.cs`
- **Before → after:** Calls posted before the handle existed were dropped → they are held and run from `OnHandleCreated`. The stop task is shared by all Measure windows, so a reopen waits (up to 3 s) for the previous camera.
- **Camera reset (outside the repo):** External tool set every VideoProcAmp and CameraControl property to its driver default, auto where supported: brightness/contrast/saturation/sharpness 128, white balance auto, backlight 0, gain 0, power line 2 (60 Hz), zoom 100, exposure auto, focus auto. Deleted `%APPDATA%\SpruceBeetle\measure-camera.txt`.
- **Result / observation:** Compiles. Rhino was open, so `bin` keeps the previous build until restart; `Compiled` has the fix. Without a saved pair, Measure still runs settle-and-lock on open (locks exposure, holds −7 if auto went shorter, 60 Hz).
- **Follow-ups:** Restart Rhino and reopen Measure twice in a row to confirm the camera starts both times.

### 2026-12-15 — fix: Measure camera work moved off Rhino's thread; newest frame only; 1080p cap

- **Motivation:** User: black feed, then Measure froze, would not close, and other programs became unusable. Investigation (no code changed at that point) found: the C920 on a Terminus FE1.1 USB 2.0 hub (`1A40:0101`) with USB power-drain / re-enumerate events on Dec 9 and a full drop-off today; Windows Camera (12:29) and Device Manager (12:40) logged as hung once the driver stuck; Measure's window runs on Rhino's thread and called the driver there (`WaitForStop` with no timeout, a new `CreateFilter` per slider move / read); every frame was cloned and queued with `BeginInvoke`, so a blocked thread let full-size bitmaps pile up in unmanaged memory.
- **Files:** `Create/CameraTune.cs` (rewritten), `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:**
  - Frames: clone + `BeginInvoke` per frame → one pending slot holding the newest frame, older ones disposed, at most one hand-off queued.
  - Driver calls: static helpers opening a fresh filter per call on Rhino's thread → `CameraTune` session object with one background thread and one filter handle for the session; reads/writes posted as jobs, results marshalled back. Saved settings, settle-and-lock (now 1.5 s after the first frame), sliders and the post-property-page read all go through it.
  - Stop: `SignalToStop` + `WaitForStop` on the window thread → done on a background task; closing the window no longer waits. Opening a camera waits up to 3 s for the old one to stop, else tells the user to replug. Device construction and capability listing also run off the window thread.
  - Disconnect: AForge `PlayingFinished` with `DeviceLost` now closes the camera and tells the user, instead of a black preview.
  - Resolution: largest pixel count → largest size with ≥ 15 fps, capped at 1920 × 1080; status shows size and fps.
- **Result / observation:** Full rebuild clean (no new warnings), copied to `bin` and `Compiled`. Not yet run live. User also chose to buy a USB 2.0 extension and connect directly to the PC.
- **Follow-ups:** Live check: open/close Measure repeatedly, move sliders while streaming, pull the USB cable while streaming (expect the disconnect message, Rhino stays responsive). Confirm the status shows 1920 × 1080 at 30 fps and re-check measuring accuracy at that size.

### 2026-12-15 — fix: Stall restart tries once, then closes the camera (C920 dropped off USB)

- **Motivation:** After the stall-restart build, user: "nothing that uses it will load now." Windows Camera app: `0xA00F4271 <MediaCaptureFailedEvent> (0x8007001F)` (device not functioning). Measure black, status showed the restart message.
- **Diagnosis:** `Get-PnpDevice` listed the C920 camera, media and microphone interfaces with Status **Unknown**: the camera had dropped off USB. Writes were only exposure, gain, 60 Hz and backlight (all reset by a replug). Contributing load: repeated driver writes from slider moves and external probe tools opening a second filter instance while the stream ran, then the 4 s watchdog reopening a missing device every 4 s.
- **Files:** `Create/Measure_GH.cs`
- **Before → after:** Watchdog restarted every 4 s with no limit → restarts once; if still no frames, it stops the camera and tells the user to unplug for 10 s and pick it again. Selecting the camera clears the flag.
- **Result / observation:** Compiles. User told to close Camera app and Measure, unplug C920 10 s, replug (preferably direct to PC), confirm in Camera app first.
- **Follow-ups:** Avoid probe tools against the live camera while Measure streams. If drop-offs repeat, check USB port/hub power and cable.

### 2026-12-15 — fix: Measure restarts the camera when frames stop

- **Motivation:** User: "any reason the camera is totally black?" Measure preview black, readout "no board", status still `Saved exposure -5, gain 204.`
- **Diagnosis:** Probe showed the C920 at Manual −5, gain 204 (would be a bright, blown frame, not black). Status had not been overwritten by any Detect pass, so no frames were arriving at all. Likely the C920 stream stalled after slider driver writes, or another app holding the camera (Microsoft Teams was running).
- **Files:** `Create/Measure_GH.cs`
- **Before → after:** A stalled stream left the window black with no message → each new frame stamps a time. If 4 s pass with the camera open and no frame, the window restarts the stream (re-applying the saved exposure/gain) and says so in the status line.
- **Result / observation:** Compiles. Live check pending.
- **Follow-ups:** If restarts repeat, check Teams/other camera apps and USB. Saved pair −5 / 204 is far brighter than the −7 / low-gain look; expect a blown mat until Gain comes down.

### 2026-12-15 — fix: Measure Gain slider ran off the window edge

- **Motivation:** User screenshot: Gain slider extended past the right edge of the Measure window.
- **Files:** `Create/Measure_GH.cs`
- **Before → after:** Gain TrackBar was anchored Left|Right while the bottom bar still had its pre-dock width, so the right margin came out negative → anchor removed; on every bar resize, Exposure fills the left half and Gain fills the right half, 8 px from the edge.
- **Result / observation:** Builds to `bin` and `Compiled`. Same screenshot: Exposure −8 `(bands)` and Gain 78 left the mat blown out; Detect outlined only 3.33 × 7.59 in of the board.
- **Follow-ups:** Confirm layout after reload and at a resized window.

### 2026-12-15 — fix: Measure exposure sliders debounce, save per camera, avoid flicker bands

- **Motivation:** First live use of the sliders: Exposure slider stuttered, horizontal bands covered the mat, gain read **255**, and the user asked whether settings save. Detect on that frame read 3.43 × 10.28 in (outline covered only part of the board); status showed `Top face, camera 34.4 in up` against the user's ~33 in tape.
- **Diagnosis:** Each TrackBar Scroll tick opened the DirectShow filter and wrote the driver, stalling the preview. Exposure −9 is about 1/512 s; 60 Hz mains lights flicker at 120 Hz, so any shutter shorter than about 1/120 s bands. Yesterday's clean look was −7 (1/128 s). Settle-and-lock had frozen auto's short shutter with gain at its 255 ceiling.
- **Files:** `Create/CameraTune.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Every slider tick wrote the camera, nothing persisted, auto lock could freeze −9 / gain 255 → slider writes wait 200 ms after the drag pauses and skip unchanged values. Exposure + gain are saved per camera moniker to `%APPDATA%\SpruceBeetle\measure-camera.txt` and applied on start (with 60 Hz and backlight off) instead of the auto settle. Label shows `(bands)` below −7. When auto settles shorter than −7, the lock holds −7 and drops gain to its minimum.
- **Result / observation:** Builds. Live check pending after Rhino reload. Camera height estimate 34.4 in vs ~33 in tape is within the expected FOV-guess error.
- **Follow-ups:** Set Exposure −7, lower Gain until the mat is white but not clipped, reopen Measure to confirm the saved pair loads. Re-measure the 14.875 in board once the full board is outlined.

### 2026-12-15 — feature: Measure window Exposure and Gain sliders

- **Motivation:** With shop lights on the white mat the locked C920 look was too bright (board washed; Detect only covered part of the length). User asked how to adjust brightness themselves and whether settings could live in the Measure window instead of an external DirectShow probe.
- **Files:** `Create/CameraTune.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Exposure only via settle-and-lock or the driver’s **Camera** page → Measure bar has **Exposure** (Darker ← → Brighter) and **Gain** sliders. `CameraTune` adds Get/Set for exposure and gain. Scroll cancels settle and writes Manual. Sliders sync after camera start, after lock, and after the driver page closes.
- **Result / observation:** Live C920 was blown out under work lights at Manual −7. Code ready to build; reload needed so the bar appears (prior Measure UI still lacked the Camera button).
- **Follow-ups:** Close Rhino, rebuild/reload, drag Exposure left until wood and markers hold contrast, then Detect. Prefer Gain near 0 once Exposure is in range.

### 2026-12-14 — fix: Measure scales board size from mat plane to board top

- **Motivation:** Markers are printed on the 20 × 30 in mat, all 2.00 in. The board sits on the mat, so the top face is 1.5 in closer to the camera. Latest live reading with 4 markers: **3.64 × 16.30 in** for a board taped at **14.875 in** long. Outline looked correct.
- **Files:** `Create/MarkerScale.cs`, `Create/BoardMeasure.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Marker mapping stayed on the mat plane, so the board read large. `Find` now also returns marker IDs. New `CameraHeightInches` runs SolvePnP on the known 30 × 20 layout (inset 0.25 in, IDs 0–3 upright) with the C920 70.42° horizontal FOV. Measure passes Thickness into `FromBitmap`. `PlanSize` multiplies by `(H − T) / H`. Status adds `Top face, camera N in up.`
- **Result / observation:** Builds to `obj/Debug/net48` (Rhino still locks `bin`). Synthetic overhead camera at 18 in, board 3.47 × 14.875 at Z = 1.5: uncorrected 3.79 × 16.23, corrected 3.47 × 14.875. Not yet re-read on the live C920.
- **Follow-ups:** Close Rhino, reload, Detect the same board. Status height should be near a tape from lens to mat. Length should move toward 14.875. If height is far off, the FOV guess is wrong and we can take a measured camera height instead.

### 2026-12-14 — fix: Lock C920 exposure so shop lights do not darken Measure

- **Motivation:** User turned lights on the white mat; the HD Pro Webcam C920 stayed dark and showed horizontal bands. Auto exposure was shortening the shutter.
- **Diagnosis:** DirectShow probe of the connected C920: exposure was Auto at **-8** (range -11 to -2, default -5). Power-line frequency already 60 Hz. Gain was 109. Short shutter under shop lights reads as banding and drops marker contrast (live frame found 2 of 4 markers).
- **Files:** `Create/CameraTune.cs` (new), `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Measure started the camera with driver auto exposure → on start, and again on the first frame, it sets exposure to the camera default in Manual (-5 on this C920), 60 Hz anti-flicker when VideoProcAmp property 13 exists, gain 32, backlight compensation off. New **Camera** button opens the driver property page.
- **Result / observation:** Applied Manual -5 on the live C920. User screenshot immediately after: mat fully blown out, markers washed, "No board found." Gain had risen to 237 while exposure stayed at -5. Forced default exposure was too long for the lit white mat.
- **Follow-ups:** Darken the live camera, then lock the settled auto value instead of the camera default.

### 2026-12-14 — fix: Settle C920 auto exposure, then freeze it

- **Motivation:** Locking the C920 at its default exposure (-5) plus extra gain blew out the white mat. Measure could not see the board.
- **Files:** `Create/CameraTune.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** On camera start, Measure forced exposure default -5 and gain 32 → it turns auto exposure back on, waits about 20 frames, then freezes the settled shutter and the current gain. Live camera was set back to Manual -7 and gain 0 so the blown preview could recover before the plugin reload.
- **Result / observation:** Live camera set to Manual **-7**. User: "oh thats perfect." Recheck: exposure still Manual -7; gain had drifted back to 109 (auto gain still moving). Plugin rebuilt to `obj`/`Compiled`. Rhino still holds `bin\Debug\net48` until restart.
- **Follow-ups:** Close Rhino so Measure can settle auto, then freeze. If that freeze lands away from this -7 look, pin -7 for this C920.

### 2026-12-10 — fix: White-mat Measure drops soft shadow that tilted the box

- **Motivation:** After white-mat mode, the user's photo still read 4.66 × 16.75 in with the green box tilted into the paper ("0 of 4 edges fitted. White mat."). They asked whether shadows or curled markers caused it.
- **Diagnosis:** Marker misfit stayed 0.045 in (curl is minor). Warm soft shadow on the sheet is nearly the same RGB as the board, so the wood mask grew into an L-shape; the rotated box then stuck out into white. The real right edge is a sharp orange drop; the shadow tip is a weak fade. FitEdges search was also too short to pull inward from that oversized rough box.
- **Files:** `Create/BoardMeasure.cs`, `Create/MarkerScale.cs`
- **Before → after:** Mat wood needs stronger orange (yellow/sat ≥ 55). Core cleanup uses the top 40% most-orange pixels. Mat `FitEdges` searches farther (12 mask px) and prefers the strongest wood-to-paper step instead of the outermost fade.
- **Result / observation:** Compiles to `obj/Debug/net48`. Rhino had `bin\Debug\net48\SpruceBeetle.gha` locked; `Compiled/SpruceBeetle/SpruceBeetle.gha` refreshed from obj. Retest on the white mat: status `4 markers, off square by 0.042 in. All 4 edges fitted. White mat.` Taped board **3.47 × 14.875 in** → Measure **3.49 × 14.94 in** (+0.02 / +0.065 in, about +0.6% / +0.4%). Green box still sits a hair outside the top face (shadow/arris), which matches the slight oversize.
- **Follow-ups:** Optional: pull mat edges slightly inward (foot-of-arris / shadow trim) if more boards show the same +0.02–0.07 in bias. Flatten the sheet and light from more than one side when thick bounce shadow returns. Drag corners still works as a manual override.

### 2026-12-10 — fix: Measure finds the whole board on a white calibration mat

- **Motivation:** Stock Bank intake. User photo on the printed white measure mat: 4 markers OK (off square 0.045 in), but the green outline covered only the right half of the board (4.20 × 7.71 in, "1 of 4 edges fitted"). Accept would store the wrong scrap size.
- **Diagnosis:** Sampling the screenshot: paper ~RGB(215,216,218), board ~RGB(170,132,75). Wood is darker than the sheet. The floor-mode path needs wood brighter than the background (Otsu "bright" + orange), and `FitEdges` looks for a bright-to-dark step outward. Both assumptions fail on a white mat, so the mask shrinks and edges stay rough.
- **Files:** `Create/BoardMeasure.cs`, `Create/MarkerScale.cs`, `Documentation/Component-Reference.md`
- **Before → after:**
  - Detect white mat when the area between markers is ≥35% paper-white.
  - Mat path: wood = orange / mid-tone on the sheet inside the marker arena; skip the lit-floor split that keeps the brighter scrap; status adds "White mat."
  - `FitEdges`: if the profile rises going outward (wood darker than paper), fit that rise; if brightness cancels orange, fall back to an orange drop.
  - Dark-floor path unchanged.
- **Result / observation:** Debug build compiles. `bin/Debug/net48/SpruceBeetle.gha` and `Compiled/SpruceBeetle/SpruceBeetle.gha` updated. Python mask sim on a synthetic 8×4 in board on a white sheet recovered the full footprint (~1.01× length/width). Not yet re-tested on the user's live photo in Rhino.
- **Follow-ups:** Close/reload Grasshopper if it still has the old `.gha`. Open the same mat photo, confirm the green box covers the whole board and the status says "White mat" with more edges fitted, then Accept into Bank Add. If a pale board still splits, click the board before Accept.

### 2026-12-10 — setup: Repo folder sweep

- **Motivation:** Shop files, upstream demos, and literature PDFs were mixed in ways that made unused-looking folders hard to tell from the plugin. The prebuilt `.gha` in `Compiled/` was still the June snapshot.
- **Files:** `.gitignore`; `Fabrication/` → `Shop/` (deleted Rhino `.rhl`, wrong-size `marker_*_2in_300dpi.png`, ULS full-raster `.png`/`.tif`, and marker raster `.png` sidecars; `build_uls.py` no longer writes those); `Documentation/Examples` and `Documentation/Reproduce` → `Documentation/Upstream/`; literature PDFs → `Thesis/Literature/core|background|archive` per Relevance tiers; `Compiled/SpruceBeetle/` refreshed from Release `net48` (`.gha` plus packing, JSON, AForge, OpenCvSharp, and `dll/x64`); `README.md`, `Documentation/README.md`, `Shop/README.md`, literature indexes, Component-Reference, setup guides.
- **Before → after:** One shop tree named like the Fabricate tab, demos at the Documentation root, 54 PDFs loose in `Literature/`, June `.gha` (~168 KB, packing DLL only) → `Shop/`, `Documentation/Upstream/`, tier folders, Release `.gha` (2026-12-10) with the DLLs Measure and packing need. Component `.cs` files and GUIDs were not changed. Large PDFs and the Offcut Tales / example `.3dm`/`.obj` stayed in git.
- **Result / observation:** Release build succeeded with the existing `DeconstructOffcut` and `StockBank` warnings. Redundant csproj `EmbeddedResource` icon entries were left in place so icon loading was not changed without a Grasshopper check.
- **Follow-ups:** Load `Compiled/SpruceBeetle` in Grasshopper and confirm Measure finds `dll/x64`. `Documentation/Component-Reference.md` packing tables may still be stale (unchanged by this sweep).

### 2026-12-10 — setup: Rhino .3dm Measure mat for Universal Laser

- **Motivation:** Shop cuts from Rhino, not Corel/PDF.
- **Files:** `Fabrication/MeasureMat/uls/measure_mat_uls.3dm`, `build_rhino3dm.py`; `uls/README.md` + parent README point to the 3dm first.
- **Before → after:** PDF/DXF only → inches `.3dm` with layers CUT (red), SCORE (blue), ENGRAVE (black ArUco cell curves+meshes), NOTES (green). Markers 2.00 in, IDs 0–3 at corners.
- **Result / observation:** Built with `rhino3dm` (Rhino MCP was offline). Layer colors must be RGBA tuples on this rhino3dm build.
- **Follow-ups:** Open in Rhino, NOTES off, Print to ULS; hatch ENGRAVE if the shop raster path requires it; verify 2.00 in after engrave.

### 2026-12-10 — setup: Universal Laser job pack for Measure mat

- **Motivation:** Shop will laser-cut/engrave the calibration mat on Universal Laser Systems instead of only Fusion CNC.
- **Files:** `Fabrication/MeasureMat/uls/` (`measure_mat_uls.pdf`, `.svg`, `_cut_score.dxf`, full-face 300 dpi raster, `markers_raster/*_500dpi.bmp`, `README.md`); `build_uls.py`; parent README link.
- **Before → after:** No ULS-ready file → Corel/UCP package with red=cut, blue=score, black=raster markers at 2.00 in corners.
- **Result / observation:** PDF is the preferred print-to-Universal path; full BMP/TIF available if the blank is already cut.
- **Follow-ups:** Confirm shop color mapping in UCP; verify engraved marker squares measure 2.00 ± 0.02 in.

### 2026-12-09 — fix: Regenerate Measure mat DXF for Fusion Insert

- **Motivation:** Hand-written DXF failed Fusion **Insert → DXF** (missing tables / invalid structure).
- **Files:** `Fabrication/MeasureMat/measure_mat_30x20in.dxf` (ezdxf R2010), `measure_mat_30x20in_geometry.dxf` (polylines only), `build_dxf.py`, `build_dxf_geometry.py`; README insert steps.
- **Before → after:** Insert failed → valid R2010 LWPOLYLINE DXFs in inches; geometry-only file preferred for Fusion.
- **Result / observation:** Prefer `measure_mat_30x20in_geometry.dxf` or the Fusion script if Insert still errors.
- **Follow-ups:** User confirms Insert or script run; then fabricate.

### 2026-12-09 — setup: Measure calibration mat for Fusion + printable ArUco markers

- **Motivation:** Upcycling-timber accuracy comes from a fixed white mat with corner markers and known spans. Build a shop mat sized for Measure (`DICT_4X4_50`, 2.00 in markers, IDs 0–3) so perspective and contrast match that station.
- **Files:** `Fabrication/Fusion/MeasureMat/MeasureMat.py`, `MeasureMat.manifest`; `Fabrication/MeasureMat/README.md`, `measure_mat_30x20in.dxf`, `measure_mat_30x20in.svg`, `markers/marker_*_exact_2in.png`, `markers/marker_*_2in_300dpi.png`, `markers/markers_0-3_contact_sheet.png`.
- **Before → after:** No fabricate-ready mat → 30×20×0.25 in mat with four 2.00 in corner pockets (outer span 29.50×19.50 in, board zone 25.50×15.50 in); Fusion script builds the `.f3d` on run; DXF/SVG import alternate; print-ready markers.
- **Result / observation:** Native `.f3d` is not generated in-repo (Fusion binary); running the script or importing the DXF produces the file. Measure still uses per-marker 2.00 in scale today; outer span is documented for a later workspace warp.
- **Follow-ups:** Fabricate and verify marker print size with a ruler; paint mat white; optional Measure warp using 29.50×19.50 in outer corners.

### 2026-12-09 — feature: One marker mapping for all markers; edge rule keeps rounded and shaded edges
**Motivation:** Phone photo `IMG_4876.jpg` (3213 × 5712) of a board taped at 3.43 × 14.875 in, markers on 2×4 spacers. The window read 3.39 × 15.52 in: 0.04 in narrow, 0.65 in long. The error was not uniform, so it was not a printed-marker-size problem.
**Diagnosis on that photo:**

| What was checked | Result |
|---|---|
| Each marker's own mapping | 3.09 × 14.05, 3.27 × 15.40, 3.45 × 15.61, 3.40 × 15.45 in (the median was used) |
| Marker size in the photo | 358–371 px per side (about 182 px/in) |
| One mapping fitted to all four markers (test script) | 3.30 × 14.74 in, markers within 0.009 in rms of 2 in squares |
| Profiles across the fitted outline, top end | Line 19 px inside the real end. Band RGB (178, 154, 122), same as the board just inside (186, 159, 124) and unlike the concrete (195, 182, 164), so it is the board's shaded end. The real edge is where the spacer's shadow starts (brightness 64). The rough box stopped short because the shaded end failed the wood test, and the search reached only 18 px outward. |
| Profiles, left long side | Brightness falls gradually over about 18 px (the rounded arris). The band is wood-coloured (221, 185, 141), but the innermost-drop rule stopped at the start of the rounding. |

**Files:** `Create/MarkerScale.cs`, `Create/BoardMeasure.cs`, `Documentation/Component-Reference.md`
**Before → after:**
- **One mapping for all markers:** median of per-marker mappings → `MarkerScale.JointMapping`, used with 2 or more markers. It alternates up to 200 times:
  - map all corners with the current mapping (it starts from the largest marker's own),
  - fit a 2 in square to each marker's mapped corners by rotation and translation only,
  - refit one mapping (`Cv2.FindHomography`, least squares) from all 16 corners to those squares.
  
  It falls back to per-marker mappings if the rms misfit is over 0.1 in. `Find` now also outputs that misfit. The status line reads "N markers, off square by X in." or "N markers disagree, so each was used alone."
- **Edge search:** reaches 2× the search distance outward as well as inward (was 1× outward).
- **Edge profile and rule:** brightness alone → brightness + (r − b), so pine stands out from grey concrete of equal brightness. Innermost strong drop → outermost strong drop that has wood colour on its inner side ((r − b) ≥ 0.25 × brightness over 3–8 px inside). It falls back to the innermost drop if none qualifies (very pale wood).
- **Known trade-off:** a lit side face now counts as board. It only shows when the board is off-centre, so the docs say to keep the board near the middle of the frame.

**Result:** Builds.

| Step | `IMG_4876.jpg` reading | Error |
|---|---|---|
| Before | 3.39 × 15.52 in | −0.04 / +0.65 |
| After the joint mapping and the wider search | 3.27 × 14.90 in | −0.16 / +0.025 |
| After the edge rule | 3.35 × 14.90 in | −0.08 / +0.025 |

All 4 edges fitted.

Synthetic 3.5 × 13.0625 in board: 3.501 × 13.065 in sharp, dim, or with pine spacers. With a 15% perspective squeeze it reads 3.501 × 13.070 in, where single markers alone gave 12.94 to 13.13 in.

The remaining width shortfall is the rounded left arris. The line sits on the steepest part of an 18 px roll-off, and the foot is about 9 px further out. Placing edges at the foot (10% above floor level) would give about 3.41 × 14.93 in on this photo, but it is tuned on one photo, so it was not done.
**Follow-ups:**
- Photograph 3–5 boards of known size, including sawn and eased edges, before choosing an edge-position rule.
- Webcam: still not finding the board. Needs a frame or status text to diagnose.

### 2026-12-09 — feature: Measure finds the board under any light, skips spacer boards, and takes a click
**Motivation:** User's webcam test (screenshot): markers stood on pine boards used as spacers, dim warm light. The window outlined a 2.11 × 5.41 in sliver of a spacer board ("2 of 4 edges fitted"). Sampling the screenshot showed:
- **Colours:** the board was RGB (175, 150, 84), and only 2% of its pixels passed the fixed wood test (r > 190, g > 165, b > 130, lum > 160). The one patch that passed (26%) was a lit streak on the left spacer board.
- **Camera list:** the camera box showed "AForge.Video.DirectShow.FilterInfo" instead of the camera's name.

**Files:** `Create/BoardMeasure.cs`, `Create/MarkerScale.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
**Before → after:**
- **Wood test:** fixed colour numbers only → also an adaptive test.
  - Otsu's threshold on brightness, leaving out fixed-white pixels and each marker grown 1.4× about its centre. Used only when the two groups' averages are at least 25 grey levels apart.
  - Pixels above the threshold are pine if (r − b) ≥ 0.25 × brightness (and r + 15 > g), otherwise paper.
  - The old fixed test is kept as well (either one counts).
- **Board choice:** largest bridged blob → pieces of wood are labelled separately.
  - Wood within 2 px of paper connected to a marker (flood-filled from the marker, at most 2 marker widths out) is a spacer.
  - With markers, the board is the non-spacer piece nearest the centre of the markers, among pieces at least 15% of the largest. Without markers it is the largest piece. If every piece is a spacer, the code falls back to them and says so.
- **Bridging pitch streaks:** grew the whole mask 6 px → grows from the chosen piece only (6 px per round, up to 8 rounds, never across paper). It joins only non-spacer pieces of at least max(20 px, 1/20 of the chosen piece), so it cannot hop across floor specks.
- **New lit-floor split:** if the chosen piece splits under Otsu on brightness + (r − b) with the averages at least 40 apart and each group 10–90% of the pixels, keep the high group's piece nearest the seed. Up to 2 rounds.
- **Click to choose:** clicking the picture away from a corner measures the wood under or nearest the click (within 15 small-image px) and keeps that choice for later webcam frames. **Detect**, a new photo, or a new camera clears it. A click or Detect discards a measurement already running.
- **Webcam:** uses the camera's largest frame size and shows "name at W x H". The camera box now shows the camera's name. `MarkerScale.Find` also returns the marker corners in photo pixels.

**Result:** Builds. On a crop of the user's screenshot (613 × 458 px, a screen copy of the webcam frame):
- **First version** (adaptive test and spacers only): it picked the middle board but outlined 11.0 × 15.0 in. A pool of lit concrete in front of the board (RGB about 123–136, 111–124, 70–84; brightness 110–123 against the board's 153) passed the threshold and was joined to the board. Limiting joins to non-specks did not help (11.0 × 15.7 in), because that floor was one solid patch touching the board.
- **With the lit-floor split** (board score about 244, floor about 165–175): the outline hugs the middle board, all 4 edges are fitted, and it reads 3.27 × 15.15 in. Clicking the board gives the same result. The board's true size is not known here, and the frame is a screen copy at about 22 px/in, so this checks which board is picked, not accuracy.

Synthetic 4032 × 3024 board, 3.5 × 13.0625 in, reads 3.501 × 13.065 in in all four cases: bright or dim warm colours, with or without a pine strip under each marker. (My first synthetic spacer layout drew strips across the board itself, which joined them. That was a test error and was redrawn.)
**Follow-ups:**
- Retest with the real webcam at full resolution, and with a phone photo, on a board of known size.
- If a lit floor still leaks in, even out the light or use a darker floor.

### 2026-12-09 — fix: Refine marker corners on the full photo (removes +0.2 to +0.6% scale bias)
**Motivation:** In the synthetic check from the freeze fix below, the outline was exact but every marker read the board large (3.512 × 13.127 in for 3.5 × 13.0625 in).
**Files:** `Create/MarkerScale.cs`
**Before → after:**
- **Before:** Marker corners were found and sub-pixel refined only on the copy shrunk to 1600 px wide, then divided by the shrink factor.
- **Coordinate conversion:** Corners are now converted from the small copy's pixel centres to the photo's pixel centres (`(x + 0.5) / shrink - 0.5`). This only shifts them and does not change scale.
- **New `RefineCorners`:** runs `Cv2.CornerSubPix` again on a grey crop of the full photo around each marker.
  - The window is about 5 small-copy pixels (5 / shrink photo pixels), kept within half a marker cell.
  - It stops after 40 iterations or 0.001 px.
  - If any corner moves more than 2 small-copy pixels, that marker keeps its unrefined corners.
- **Unchanged:** photos 1600 px wide or smaller.

**Result:** Builds. Synthetic 4032 × 3024 photo, four generated `DICT_4X4_50` markers (2.00 in = 270 px), 3.5 × 13.0625 in board tilted 7°:

| Photo | Reading (in) | Per-marker spread |
|---|---|---|
| Sharp | 3.501 × 13.065 | all four the same |
| Blurred (drawn at 3× and shrunk) | 3.501 × 13.066 | all four the same |
| Blurred, noise σ = 6 | 3.498 × 13.060 | 3.498–3.499 × 13.057–13.067 |

Before this change it read 3.512 × 13.127, with the four markers spread over 3.506–3.524 × 13.111–13.142. That earlier run drew the markers unscaled and without blur, so the scenes are close but not identical. Full measurement took 185–225 ms. Not yet tested on a real photo.
**Follow-ups:**
- Re-measure the taped 3.5 × 13.0625 in board in Rhino. The earlier real result was 3.57 × 13.19 in, and this bias accounts for roughly 0.01 × 0.06 in of that.
- Check the printed marker size with calipers (2.00 in).

### 2026-12-09 — fix: Measure window froze after the edge-fit change
**Motivation:** In Rhino, Open photo took two tries. After opening a second photo, the Measure window stopped repainting and would not close.
**Files:** `Create/Measure_GH.cs`, `Create/MarkerScale.cs`
**Before → after:**
- **Cause:** A 250 ms timer re-measured the current picture on Rhino's main thread every tick, even for an unchanged still photo. The first edge-fit version converted the whole full-size photo to grey on every tick. Once a measurement took longer than the tick, the window had no free time to handle clicks or close.
- **One measurement per picture:** A still photo is now measured once when opened, and a webcam only when a new frame arrives. Detect forces a new measurement.
- **Background measuring:** Measurement runs on a background thread, one at a time. The result is applied on the window's thread, and it is dropped if a different photo or camera was chosen in the meantime.
- **Photo loading:** The photo is copied into memory when opened, so the file is released and the background copy shares nothing with the image being drawn. An unreadable file shows a message.
- **Smaller grey copy:** `FitEdges` converts only the rectangle around the rough box (plus 3 search widths) to grey, using `Bitmap.Clone(rect, 24bpp)` instead of a resampled full-photo copy.

**Result:** Builds. On a synthetic 4032 × 3024 photo with four generated `DICT_4X4_50` markers (2.00 in = 270 px) and a 3.5 × 13.0625 in board, the whole `BoardMeasure.FromBitmap` took 165–200 ms. The fitted outline was 472.5 × 1763.5 px against a true 472.5 × 1763.4 px (exact at 135 px/in). The reported size was 3.512 × 13.127 in. All four per-marker answers read large (3.506–3.524 × 13.111–13.142 in), so on a perfect image the remaining error is in the marker scale (+0.2 to +0.6%), not the outline. A likely cause is that marker corners are found on the copy shrunk to 1600 px. Not yet tested in Rhino.
**Follow-ups:**
- Refine the marker corners on the full-resolution image and re-run the synthetic check.
- Re-test Open photo in Rhino, including the two-tries issue.

### 2026-12-09 — feature: Fit the board's edges on the full photo in Measure
**Motivation:** The marker result was 3.57 × 13.19 in for a board taped at 3.5 × 13.0625 in. The outline came from a wood mask on a copy of the photo shrunk to 700 px wide (about 0.03 in per mask pixel). It was drawn as the smallest rotated rectangle around the mask's edge pixels, so it sat on whole mask pixels and one stray pale pixel could push it out. Online research (an OpenCV sub-pixel gauging tutorial; the upcycling-timber and remnant-x repos) pointed to fitting a straight line to each edge on the full-resolution image.
**Files:** `Create/MarkerScale.cs`, `Create/BoardMeasure.cs`
**Before → after:** Corners = rotated rectangle around the 700 px mask → that rectangle is now only a starting guess. New `MarkerScale.FitEdges` samples 20–200 brightness profiles across each side on the full photo, over the middle 80% of the side. Each profile runs twice as far inside the rough edge as outside (the search is 4 mask pixels, at least 8 photo pixels), averaged over a 5 px strip. The innermost steep bright-to-dark drop is the edge, but only if the brightness stays at least a quarter of the wood-to-floor contrast lower past it, so grain lines and pitch streaks are skipped. The drop is placed between pixels with a parabola. Each side gets a `Cv2.FitLine` with the Huber setting, which down-weights stray points, and corners are where neighbouring lines meet. A side with fewer than 8 good profiles keeps its rough position. If any corner moves more than 3 search widths, the whole fit is dropped. The status line now ends with "All 4 edges fitted." or "N of 4 edges fitted, the rest are rough." Only the marker path changed. The framing-square fallback is unchanged.
**Result:** Builds. Tested on synthetic 2000 × 1400 images: a bright tilted board blurred on a dark floor, with noise up to σ = 15 grey levels, and a rough box 12 px too big and tilted 0.3°. Results:
- **Plain edges:** fitted width and length within 0.03 px of true; worst corner 0.13 px.
- **Grain lines 7, 16, and 30 px inside the long edges:** same result; the lines were ignored.
- **Rough box 8 px too small:** corrected to 0.02 px.
- **Lit side face 12 px wide:** first version locked onto the side face's outer edge (312.7 × 1111.7 px for a 300 × 1100 px top). After widening the inside search and adding the stays-darker check: 300.02 × 1100.45 px.
- **Still failing:** a 20 px side face, which is beyond the inside search. Also a 10 px rounded (eased) edge running smoothly into a lit side face, where there is no step between top and side to find. Both fall back to the side face's outer edge. Only the photo setup fixes that (2× lens, camera farther away and centered over the board).

Not yet tested on a real photo or in Rhino.
**Follow-ups:**
- Re-measure the taped 3.5 × 13.0625 in board in Rhino and compare against 3.57 × 13.19 in.
- Photograph the 6 in check bar at board height to separate scale error from outline error.
- `Documentation/Component-Reference.md` (Measure) does not quote the status text and its corner-drag advice still holds. Add photo-setup advice there once the real-photo test shows whether side faces matter.

### 2026-12-09 — docs: Rank the literature PDFs against the Fall 2026 work

- **Motivation:** The literature folder had an index and a bibliography, and no record of which papers sit next to the column packing, the wood-only joints, and the photo measure.
- **Files:** `Thesis/Literature/Relevance.md`, `Thesis/Literature/README.md`
- **Before → after:** The 54 PDFs were listed by filename. `Relevance.md` now ranks them in four tiers against the proposal and the Fall 2026 workflow, and names five papers to read before the rest. The literature index links to that ranking.
- **Result / observation:** Reisach 2023 and 2024 stay the baseline. The closest papers not yet in the proposal are Zanetti et al. 2024, Augustynowicz and Aigner 2023, Blum et al. 2025, and Bergsagel and Heisel 2023.
- **Follow-ups:** Cite Zanetti et al. 2024, Han et al. 2023, Augustynowicz and Aigner 2023, Pedersen et al., and Bergsagel and Heisel 2023 when the literature review is drafted.

### 2026-12-07 — fix: Green corners can be grabbed on large photos
**Motivation:** After switching to full-size phone photos, the green corners could not be dragged.
**Files:** `Create/Measure_GH.cs`
**Before → after:** The grab test used a radius of 18 image pixels. That fit a small camera frame but is a few screen pixels on a phone photo thousands of pixels wide. The test now uses 16 screen pixels.
**Result:** Compiles. Not yet tested in Rhino.
**Follow-ups:** Drag each corner to the true board edge and compare the readout with the taped size.

### 2026-12-07 — fix: Use the netstandard OpenCvSharp build; status text wraps
**Motivation:** After the full-path native load, Rhino reported "TypeLoadException: Could not load type 'System.Web.HttpContext' from assembly 'System.Web'". The net48 build of OpenCvSharp checks `HttpContext` when loading natives, and Rhino 8 appears to run the plugin on .NET where that type is not available. Separately, the long error text in the Measure window was cut off by a fixed-size label.
**Files:** `SpruceBeetle.csproj`, `Create/MarkerScale.cs`, `Create/Measure_GH.cs`
**Before → after:** `OpenCvSharp4` net48 assembly plus `OpenCvSharp4.Extensions` → `OpenCvSharp.dll` from the package's `netstandard2.0` folder (direct reference, package compile/runtime assets excluded), `Extensions` removed, `System.Memory` and `System.Runtime.CompilerServices.Unsafe` referenced directly so they are copied. The photo is now converted to grey and resized by our own code instead of `BitmapConverter`. The status label is 44 px high, wraps, and stretches with the window; the bottom bar is 116 px.
**Result:** Tested in Rhino with the same photo: "4 markers. 3.57 in by 13.19 in" for a board taped at 3.5 x 13.0625 in. Framing-square result for the same photo was 4.71 x 17.03 in (about 35% and 30% over). Marker result is about 2% over on width and 1% over on length, about 0.07 in and 0.13 in.
**Follow-ups:** The remaining error is probably the outline edge (shadow on the right side, or the board's side face) and not the scale. Compare against more boards before adjusting anything.

### 2026-12-07 — fix: Load OpenCvSharp native DLL by full path inside Rhino
**Motivation:** The first Rhino test of marker Measure showed "OpenCV failed (TypeInitializationException: The type initializer for 'OpenCvSharp.Internal.NativeMethods' threw an exception)", so the framing-square result (4.71 x 17.03 in for a 3.5 x 13.06 in board) was shown. The same detector worked from PowerShell, so the native DLL lookup inside Rhino is the problem.
**Files:** `Create/MarkerScale.cs`
**Before → after:** OpenCvSharp's default native search → `OpenCvSharpExtern.dll` is loaded first with `LoadLibraryEx` from `dll\x64` next to the `.gha`. Failures report the Windows error code and the innermost exception. The fallback message states why markers were skipped.
**Result:** Compiles; copy to bin was blocked by Rhino, so not yet tested in Rhino.
**Follow-ups:** If it still fails, read the new error text (missing dependency or wrong path).

### 2026-12-07 — feature: Measure uses printed ArUco markers (OpenCvSharp) for scale and perspective
**Motivation:** The framing-square scale read 14.20 in on a board that is about 13.5 in. The square sits at floor height and the board top is 1.5 in higher, so the scale is about 5% too small a pixel size (parallax). Markers placed at board-top height remove that error and also correct camera tilt.
**Files:** `SpruceBeetle.csproj` (OpenCvSharp4, OpenCvSharp4.Extensions, OpenCvSharp4.runtime.win 4.8.0.20230708), `Create/MarkerScale.cs` (new), `Create/BoardMeasure.cs`, `Create/Measure_GH.cs`, `Documentation/Component-Reference.md`
**Before → after:** Scale came only from the framing square and the box was axis-aligned in pixels → the photo is searched for ArUco 4x4 markers (IDs 0 to 3, 2.00 in). Each marker gives a perspective mapping from pixels to inches. The board outline is the smallest rotated rectangle around the wood pixels, mapped through every marker, and the middle value is reported. If no markers are found, the old framing-square method runs unchanged. `BoardMeasure.PlanSize` is now an instance method that uses the stored mappings. Marker detection runs on a copy shrunk to 1600 px wide to keep the 250 ms timer responsive.
**Result:** Compiles. Detection tested on the printed sheet PNG from PowerShell: all four IDs found, and the native `OpenCvSharpExtern.dll` loads from `bin\Debug\net48\dll\x64`. The `.gha` copy was blocked by Rhino, so the in-Rhino result is not tested. Not yet checked against a real board with markers.
**Follow-ups:** Print the sheet at 100% and measure the 6 in check bar. Place markers at board-top height and compare against a caliper measurement. Check that the `dll` folder ships with the `.gha`. Update `Documentation/Stock-Bank.md` if the stand description changes.

### 2026-12-07 — experiment: Printable ArUco marker sheet for a better photo scale

- **Motivation:** The framing square sits on the floor and the measured face is the top of a 1.5 in board. On a 13.5 in board the window read 14.20 in, about 5% long. Research on single-photo measurement says the scale has to lie in the same plane as the measured face. ArUco markers also give a perspective correction, which the square does not.
- **Files:** `Documentation/Markers/aruco_markers_letter.png`, `aruco_markers_letter.pdf`, `make_markers.py`
- **Before → after:** No marker sheet existed. One US Letter page now has ArUco 4x4 markers, IDs 0 to 3, each black square 2.00 in at 300 dpi, plus a 6 in check bar to confirm the printer did not scale the page. `Measure` still reads the framing square. Marker detection is not in the plugin yet.
- **Result / observation:** The sheet was rendered and checked by eye. It has not been printed or photographed.
- **Follow-ups:** Print at 100%, confirm the bar measures 6.00 in, mount the four markers at board-top height around the board, then add marker detection to `BoardMeasure` and compare against taped boards.

### 2026-12-07 — fix: Claim result says what changed, and the bubble fits the words

- **Motivation:** "Claimed 39. Already claimed 0. Not in the bank 0. 49 free." reads like two errors. The sentence also ran past the black bubble on both sides.
- **Files:** `Create/StockBank_GH.cs`, `Create/ClaimColumn_GH.cs`
- **Before → after:** A clean claim listed the zero counts. It now says "39 boards used. 49 still free." Already-used boards and boards missing from the bank are mentioned only when the count is not zero. Release says "39 boards back in the pile. 49 still free." The built-in caption was the component width, so a long line spilled out. The result is drawn in its own bubble, wider than the measured text.
- **Result / observation:** The first copy failed because Rhino had the `.gha` open. A later Debug build wrote `bin\Debug\net48\SpruceBeetle.gha` (398,336 bytes, 2:33). Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and press Claim. The bubble should read "39 boards used. 49 still free." with the words inside the black shape.

### 2026-12-07 — fix: Stock Bank icon and nicknames sit in the capsule

- **Motivation:** Widening Stock Bank for the Enter button left the icon off center and the pin letters off the capsule. A fast second click on Enter opened the component search.
- **Files:** `Create/StockBank_GH.cs`
- **Before → after:** The extra width was applied to the outer bounds, then the pins were laid out in that outer box. The icon stayed in the original inner box. The inner box is now widened about its own center, the pins are laid out in that box, and the button hangs below it. A double-click on Enter stores the second board and does not open the search.
- **Result / observation:** Debug build wrote `bin\Debug\net48\SpruceBeetle.gha`. Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and look at the Stock Bank icon and the letters on the pins. Click Enter twice quickly.

### 2026-12-07 — fix: Stock Bank count updates on Enter, and F and N sit on the edge

- **Motivation:** After several Enter clicks the caption under Stock Bank stayed at 3 free, then jumped to 8. The wires for Free and Next met the component inside the right edge.
- **Files:** `Create/StockBank_GH.cs`
- **Before → after:** Enter waited on a scheduled solve before the caption changed, so several stored boards showed up as one jump. It also stored the size from the previous solve, so the sliders could already read 0.1 while Enter still wrote 1.5 x 5 x 13. Enter now reads Thickness, Width, and Length at the click, writes the free count, and solves immediately. The component was widened for the button after the pins were placed, so F and N stayed on the old right edge. The pins are placed again after the widen, and the button is added below that rectangle.
- **Result / observation:** The copy at 12:39 failed because Rhino had the `.gha` open. A later Debug build wrote `bin\Debug\net48\SpruceBeetle.gha` (396,800 bytes). Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and press Enter once. The caption should step by one board. The slider for a file path is F. Thickness, width, and length are T, W, and L.

### 2026-12-07 — feature: Enter a board on Stock Bank without a photo

- **Motivation:** A few pieces are too long or too wide for the camera stand. Those still need a scrap number in the same bank as the photographed boards.
- **Files:** `Create/StockBank_GH.cs`, `Documentation/Component-Reference.md`, `Documentation/Stock-Bank.md`
- **Before → after:** A board reached the bank only from **Measure** **Add** or from **Seed**. **Stock Bank** now has **Thickness**, **Width**, and **Length**. **Enter** stores one board under **Next**, with the longer face edge as the length. **Number** is optional and replaces that scrap instead. Pressing **Enter** again stores another board of the same size.
- **Result / observation:** The first copy failed because Rhino 8 had `SpruceBeetle.gha` open. A later Debug build wrote `bin\Debug\net48\SpruceBeetle.gha` (396,288 bytes, 12:13). Component-Reference lists the new inputs.
- **Follow-ups:** Reopen Rhino and enter one taped board. Write the number from the remark on the wood.

### 2026-12-07 — fix: Measure box stays on the wood, not the pitch-streak fill

- **Motivation:** On the shop photo the default outline read 3.72 by 14.54 in. Pulling the corners onto the ends of the board read 3.49 by 14.18. The free end sat on the concrete.
- **Files:** `Create/BoardMeasure.cs`
- **Before → after:** Six dilations bridge a pitch streak and also paint the floor around the board. The rectangle was the edge of that paint, about six working pixels past the wood on each open side. The dilations still run, so a streak still joins the blob, and the rectangle is now the pale-wood pixels inside that blob.
- **Result / observation:** On the screenshot of that photo, the green corners sat about eight displayed pixels outside the wood on every side, which is the dilation and not a second bright region past the end. After the rebuild, the same photo read 3.49 by 14.20 in with no corner drag. The hand fit on that photo had been 3.49 by 14.18. Component-Reference does not need an update.
- **Follow-ups:** A full-height streak wider than the bridge can still split a board.

### 2026-12-07 — fix: Accept sits next to Detect in the Measure window

- **Motivation:** A shop photo of a board butted into the square had a reading (scrap 1, 1.5 × 3.33 × 12.27 in) and no way to store it. The session notes say Accept is the step that writes the Offcut.
- **Files:** `Create/Measure_GH.cs`
- **Before → after:** Accept was created at x = 820 with a right anchor while its parent panel was still the default 200 px wide. The anchor margin was computed against that width, so after the panel docked to the form the button stayed past the right edge. Resize could not bring it in. Accept is now in the button row, immediately after Detect, and stays there when the window is resized.
- **Result / observation:** The open window in the screenshot has the green outline and the size line, and no Accept control. Component-Reference does not need an update; Accept still sends one Offcut to Stock Bank Add.
- **Follow-ups:** Rebuild, replace the `.gha`, reopen Measure, and Accept this board. Write 1 on the wood before the next board.

### 2026-12-04 — feature: Outlines and shading on the new icons

- **Motivation:** The icons drawn for the stock bank and the column tools were flat pink shapes. The older icons have a navy edge and a darker face.
- **Files:** `Resources/24x24_StockBank.png`, `24x24_HoldStock.png`, `24x24_Measure.png`, `24x24_ClaimColumn.png`, `24x24_BondColumn.png`, `24x24_DowelColumn.png`, `24x24_LabelNumbers.png`, `24x24_PackedContacts.png`, `24x24_StaggerColumn.png`, `24x24_SpineColumn.png`, `24x24_OutsideKey.png`, `24x24_ContactSpline.png`, `24x24_SelectContacts.png`
- **Before → after:** Those thirteen icons were a single pink fill. Each now has a navy outline, a light top edge, and a darker bottom edge. The shapes are the same. The pin on Hold Stock stays navy.
- **Result / observation:** Component-Reference does not need an update.
- **Follow-ups:** Restart Rhino and look at the Stock, Place, and Join groups.

### 2026-12-04 — feature: Ribbon groups follow the order of the work

- **Motivation:** Create mixed the board list with the offcut utilities, and Packing mixed the packers with the joints. The curve tools were a separate tab instead of part of the same sequence.
- **Files:** `Ribbon.cs` and the component constructors under `Create/`, `Packing/`, `Alignment/`, and `Fabricate/`. `Documentation/Component-Reference.md`.
- **Before → after:** The Spruce Beetle tab had Create, Alignment, Fabricate, and Packing. It now has Stock, Place, Join, and Fabricate, left to right. Inside each group the icons run top to bottom: column tools first, then the older curve tools in the order they are used. List Update and Legacy Dowel Placer stay hidden. Component GUIDs are unchanged, so existing canvases still find the same components.
- **Result / observation:** Grasshopper sorts icons in a group by name, then draws them down the column. An invisible prefix on the name sets that order. The visible name is unchanged.
- **Follow-ups:** Restart Rhino and check the Spruce Beetle tab. If the old groups remain, the saved ribbon layout is still in use.

### 2026-12-04 — fix: Hold Stock says available or used

- **Motivation:** The tooltip said the message stays Ready until the scraps are claimed, then Claimed. The same word showed up twice and did not say what the line under the component meant.
- **Files:** `Create/HoldStock_GH.cs`, `Documentation/Component-Reference.md`, `Documentation/Stock-Bank.md`
- **Before → after:** The line under Hold Stock read "Ready — 88 scraps" or "Claimed — 88 scraps". It now reads "88 boards available" or "88 boards used". With no bank connected it reads "88 boards saved".
- **Result / observation:** The plain tooltips from the previous edit were not loaded. Rhino 8 (pid 46648) had `bin\Debug\net48\SpruceBeetle.gha` locked, so the copy failed. The screenshot still showed the older "Ready until every held scrap is claimed, then Claimed" tooltip.
- **Follow-ups:** Quit Rhino and rebuild so both the tooltip and the status line update.

### 2026-12-04 — fix: Plain hover text for a first-time user

- **Motivation:** The first tooltips described Free, Oc, and frozen lists. Someone opening the components for the first time could not tell what to connect or what the buttons do.
- **Files:** `Create/StockBank_GH.cs`, `Create/HoldStock_GH.cs`, `Create/ClaimColumn_GH.cs`
- **Before → after:** Hover text used the internal names. It now says, in short sentences, that Stock Bank is the list of boards, Hold Stock saves the boards for one column, Take loads the available boards into that column, and Claim records that this column's boards have been used.
- **Result / observation:** No packing or bank behavior changed. Component-Reference does not need an update.
- **Follow-ups:** Restart Rhino and read a component tooltip, a grip tooltip, and Take / Claim / Undo / Release.

### 2026-12-04 — feature: Hover text on the stock bank, hold, and claim

- **Motivation:** Take, Claim, Undo, and Release were unlabeled actions, and the pin tooltips did not say what each wire does.
- **Files:** `Create/StockBank_GH.cs`, `Create/HoldStock_GH.cs`, `Create/ClaimColumn_GH.cs`
- **Before → after:** Hovering a component or a grip showed a short description. The buttons had none. Hovering the component, a grip, or Take / Claim / Undo / Release now says what that control does, including that Take changes only that hold and Claim marks only the packed boards on Oc.
- **Result / observation:** No packing or bank behavior changed. Component-Reference does not need an update.
- **Follow-ups:** Restart Rhino and hover Take, Claim, Undo, and Release.

### 2026-12-03 — feature: Hold Stock stays Ready or Claimed

- **Motivation:** A finished column still read "62 held", the same as one that had not been claimed, so a second Take was easy to press.
- **Files:** `Create/HoldStock_GH.cs`, `Create/StockBank_GH.cs`, `Documentation/Stock-Bank.md`, `Documentation/Component-Reference.md`
- **Before → after:** The line under Hold Stock reset to "N held" after every solve. It now stays **Ready — N scraps** until every held number is used in the upstream bank, then **Claimed — N scraps**. Take copies the current free list and the next solve returns to Ready. A second Claim on the same pack still marks nothing new. No Forget button.
- **Result / observation:** The status is computed each solve from the bank’s used flags, so Undo or Release on those numbers returns the line to Ready. Component-Reference now has a Hold Stock section.
- **Follow-ups:** Reopen Rhino and claim one held column. The line should switch to Claimed and stay there until Take.

### 2026-12-03 — feature: Distinct icons for the column chain

- **Motivation:** Stock Bank and Hold Stock both used the CSV icon. Claim Column used the list-update icon, Measure used the construct icon, and Bond Column, Dowel Column, and Label Offcut Numbers shared icons with other tools.
- **Files:** `Resources/24x24_StockBank.png`, `Resources/24x24_HoldStock.png`, `Resources/24x24_Measure.png`, `Resources/24x24_ClaimColumn.png`, `Resources/24x24_BondColumn.png`, `Resources/24x24_DowelColumn.png`, `Resources/24x24_LabelNumbers.png`, `Properties/Resources.resx`, `Properties/Resources.Designer.cs`, `SpruceBeetle.csproj`, and the seven component files.
- **Before → after:** Those seven components now have their own 24×24 pictures: a stack, a pinned board, a framing square, a check, offset courses, a rod through two boards, and a tag. Bin Packing, Stagger Column, and Spine Column still share the packing icon.
- **Result / observation:** Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and check the Create and Packing tabs.

### 2026-12-03 — feature: Separate the remaining shared packing icons

- **Motivation:** On the Packing tab, Dowel Column was still the Find Intersections picture, the same one as Packed Contacts. The new dowel picture had been put on the hidden Legacy Dowel Placer.
- **Files:** `Packing/ColumnDowels_GH.cs`, `Packing/DowelColumn_GH.cs`, `Packing/PackedContacts_GH.cs`, `Packing/StaggerColumn_GH.cs`, `Packing/SpineColumn_GH.cs`, `Packing/OutsideKey_GH.cs`, `Packing/ContactSpline_GH.cs`, `Packing/SelectContacts_GH.cs`, and the new 24×24 pngs.
- **Before → after:** Dowel Column uses the pin icon. Packed Contacts is two faces. Stagger, Spine, Outside Key, Contact Spline, and Select Contacts no longer copy Bin Packing, Spline Joints, or Unification. Legacy Dowel Placer stays hidden on the old intersection icon.
- **Result / observation:** Contact Tenon still shares its picture with Alignment Tenon Joints. Bin Packing keeps the cube icon. Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and hover the Packing tab.

### 2026-12-03 — fix: Hold Stock output grip stays on the capsule

- **Motivation:** Moving **S** by its full label width left the grip floating off the right side.
- **Files:** `Create/HoldStock_GH.cs`
- **Before → after:** The output pivot and its box are shifted only by how much the component grew to the right. **F** stays where Grasshopper placed it. **S** meets the new right edge on that same line.
- **Result / observation:** Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and check **S** sits on the capsule edge.

### 2026-12-03 — fix: Hold Stock grips sit on the centerline

- **Motivation:** The Stock output grip sat inside the right edge of Hold Stock, above the input grip.
- **Files:** `Create/HoldStock_GH.cs`
- **Before → after:** Widening the component left **S** on the old right edge. **F** and **S** now share the vertical center of the component body. **F** is on the left edge and **S** is on the right edge.
- **Result / observation:** Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and check the wire lands on **S**.

### 2026-12-03 — feature: Hold Stock and claim undo

- **Motivation:** Adding a second CSV rebuilt column 1, and extra Claim clicks walked the free list until nothing was left. Restoring that meant deleting the bank.
- **Files:** `Create/HoldStock_GH.cs`, `Create/StockBank_GH.cs`, `Create/ClaimColumn_GH.cs`, `Documentation/Stock-Bank.md`
- **Before → after:** Every column read live **Free**, so a new seed or a claim rebuilt it. **Hold Stock** (`Hold`) copies **Free** once and keeps that list for **Bond Column**. **Take** copies again. **Undo** on **Claim Column** restores the last claim batch, then the one before it. The bank stores those batches in the Grasshopper file.
- **Result / observation:** Claims already made, before this undo list existed, cannot be stepped back. A new bank seeded from the CSV is still the way back to 88 free for those. Component-Reference does not list Hold Stock yet.
- **Follow-ups:** Reopen Rhino. Put **Hold Stock** between **Free** and each **Bond Column**. Press **Take** on column 2 only after column 1 is claimed.

### 2026-12-03 — fix: Claim Column grip and button press

- **Motivation:** Oc sat off the left edge, and Claim / Release did not look pressed when clicked.
- **Files:** `Create/ClaimColumn_GH.cs`
- **Before → after:** Widening the component and then shifting the input bounds moved Oc away from the capsule. The extra width grows to the right and the input is left where Grasshopper placed it. Mouse-down draws the button one pixel down in grey. Mouse-up inside the button runs Claim or Release.
- **Result / observation:** Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino. Oc should meet the left edge. The button should sink while the mouse is down.

### 2026-12-03 — fix: Claim reports which scraps were marked

- **Motivation:** Claim felt like it did nothing. A click during a canvas event can be dropped, an extra Stock Bank on the canvas can receive the claim, and “Claimed 0” was easy to read as success.
- **Files:** `Create/ClaimColumn_GH.cs`, `Create/StockBank_GH.cs`
- **Before → after:** The button called `ExpireSolution` directly and used whichever Stock Bank was first on the canvas. The click is now scheduled into the next Grasshopper solution. Scrap numbers are read from the Oc wire at that moment. The bank is the one upstream of that wire. The command line and the component say how many were newly claimed, how many were already claimed, and how many were not in the bank.
- **Result / observation:** After a real claim, Bond Column rebuilds from what is still free, so the column on screen changes. That part is the leftovers. Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino and press Claim once. The line should include a claimed count greater than zero.

### 2026-12-03 — fix: Claim Column input grip sits on the left edge

- **Motivation:** The Oc grip was inset, so a wire was hard to attach.
- **Files:** `Create/ClaimColumn_GH.cs`
- **Before → after:** Widening the component for the Claim and Release captions moved the left edge out from under the grip. The extra width now grows to the right, and the input pivot is placed on the new left edge.
- **Result / observation:** Component-Reference does not need an update.
- **Follow-ups:** Reopen Rhino after the rebuild and wire Oc from the left.

### 2026-12-02 — fix: Claim Column buttons show the result

- **Motivation:** The Claim and Release captions were cut off (`Cl...`, `R...`), and a click left no visible result.
- **Files:** `Create/ClaimColumn_GH.cs`, `Create/StockBank_GH.cs`
- **Before → after:** The two captions shared one short row. They are now full-width rows, Claim above Release, in black on white. A click writes the result under the component and on the Rhino command line (`Claimed 39. They left Free.`, `No packed scraps on Oc.`, or `No Stock Bank on the canvas.`). The bank’s own caption becomes `N free`.
- **Result / observation:** The click was already marking scraps. The bank remark was the only trace, and it was easy to miss. Component-Reference does not need an update.
- **Follow-ups:** Quit Rhino if the `.gha` is locked, rebuild, reopen.

### 2026-12-02 — fix: Claim Column breaks the stock-bank loop

- **Motivation:** Wiring **Bond Column** `Oc` into **Stock Bank** **Claim** made Grasshopper report “Recursive data stream found, this component depends on itself.” **Free** feeds the packer, so that wire is a loop.
- **Files:** `Create/StockBank_GH.cs`, `Create/ClaimColumn_GH.cs`, `Documentation/Stock-Bank.md`, `Documentation/Component-Reference.md`
- **Before → after:** **Claim** was an input on **Stock Bank**, with Claim and Release buttons on that component. The input is gone. **Claim Column** (`Claim`) takes the packed `Oc` and has the two buttons. It writes into the **Stock Bank** on the canvas and has no output wire.
- **Result / observation:** A Debug build succeeded. The orange Bond Column lines on the canvas (“39 of 88 packed”, “3 separate groups”) are the packer talking about that column. They are not the loop.
- **Follow-ups:** Quit Rhino, rebuild, reopen. Delete the extra **Stock Bank**. Wire **Bond Column** `Oc` to **Claim Column**, not back to the bank. Press **Claim** on **Claim Column**. Component-Reference lists the new component.

### 2026-12-02 — docs: Label Offcut Numbers sits between Bond and Dowel

- **Motivation:** The working canvas always cuts the scrap number before the dowels. The stock-bank note had skipped that component.
- **Files:** `Documentation/Stock-Bank.md`
- **Before → after:** **Bond Column** `Oc` went straight to **Dowel Column**. It now goes to **Label Offcut Numbers**, and that labeled `Oc` goes to **Dowel Column**. **Claim** stays on the **Bond Column** `Oc`, so the letter cut does not have to finish before a scrap number can be marked used.
- **Result / observation:** The ink on the board, the cut digit, and the bank index are the same integer. Component-Reference does not need an update. **Label Offcut Numbers** is unchanged.
- **Follow-ups:** None.

### 2026-12-02 — feature: Stock Bank and Measure

- **Motivation:** Measuring each board and merging leftover lists is the slow step. The photo stand is the scale. The canvas for one doweled column should be the bank, Bond Column, and Dowel Column.
- **Files:** `Create/StockBank_GH.cs`, `Create/Measure_GH.cs`, `Create/BoardMeasure.cs`, `SpruceBeetle.csproj`, `Documentation/Stock-Bank.md`, `Documentation/Component-Reference.md`, `Documentation/README.md`
- **Before → after:** Stock was a CSV wired through **CSV to Offcut**, and leftovers were a merge into **Remaining Offcuts**. **Stock Bank** (`Bank`) now keeps every scrap in the Grasshopper file. **Free** feeds the packer. **Add** takes the accepted board. The **Claim** button marks the packed `Oc` used, and **Release** puts those numbers back. **Measure** (`Measure`) opens a camera window, reads the long leg of the square, finds the pale board, and sends one Offcut to **Add**. The window shows the bank’s next scrap number. **Next** can be wired to override it. A still photo works from **Open photo**. Webcam capture uses AForge.Video.DirectShow, copied next to the `.gha` on build.
- **Result / observation:** A Debug build succeeded. On the dark-floor photo, with Square set to 18, the finder reported about 12.6 by 3.4 inches. The face of that board is in the neighborhood of a 2×4, and the picture is still tilted, so the taped-board check in the note still matters. Dragging a corner is there for a streak or a dark edge. Component-Reference lists both components.
- **Follow-ups:** Quit Rhino, rebuild, reopen, and accept one taped board into an empty bank before packing. Confirm `AForge.Video.dll` and `AForge.Video.DirectShow.dll` sit next to `SpruceBeetle.gha`.

### 2026-12-02 — docs: Stock bank build list

- **Motivation:** The photo stand and the live bank need a build list that names only the components that do not exist yet.
- **Files:** `Documentation/Stock-Bank.md`
- **Before → after:** The note described the session and the canvas. It now lists two components to build. **Stock Bank** (`Bank`) has Add, Seed, Claim, Free, and Next. **Measure** (`Measure`) has Square, Thickness, Next, and Offcut, plus the camera window. **CSV to Offcut**, **Bin Packing EB-AFIT**, **Used Offcuts**, and **Label Offcut Numbers** stay as they are. Component-Reference does not need an update until those two components exist.
- **Result / observation:** Seed is how the scraps already in the column CSVs enter the bank once. After that, photos add rows and packed `Oc` claims them.
- **Follow-ups:** Build **Stock Bank** first so a seeded list can pack a column. Add the camera window once Next and Add stay on the same scrap number.

### 2026-11-23 — docs: Photo stand and stock bank written up

- **Motivation:** Measuring each board and merging new scraps into old unused lists is the slow step. Cutting and stacking a second column already dropped to about two hours. The next build is a photo stand and one stock bank that both the camera and the columns update.
- **Files:** `Documentation/Stock-Bank.md`; `Documentation/README.md`; this log.
- **Before → after:** The workflow lived in conversation only. The note records the stand (camera fixed, measuring square as the scale), the per-board loop (read the next scrap number, write it on the board, accept), and one **Stock Bank** whose **Free** output feeds the packer and whose **Claim** input takes packed `Oc`. **Measure** and **Stock Bank** are not components yet. **CSV to Offcut** and **Remaining Offcuts** are unchanged.
- **Result / observation:** Thickness is a pile setting because a top-down photo cannot see it. The counter advances on Accept, so the number written on the board is the index stored. Component-Reference does not need an update until those components exist.
- **Follow-ups:** Build the webcam window and the bank against a taped board before pointing a phone folder at the same measurer.

### 2026-11-23 — docs: Open PDFs added for 37 bibliography citations

- **Motivation:** The bibliography in `Thesis/Literature/` had citations only. The open copies, and the files already in the OneDrive summer folder, needed to sit with those citations.
- **Files:** `Thesis/Literature/` (37 PDFs linked from `Bibliography.md`); `Thesis/Literature/Bibliography.md`; `Thesis/Literature/README.md`
- **Before → after:** `Bibliography.md` listed 74 citations and no files. 37 citations now have a PDF in `Thesis/Literature/`, with a file link under the citation. Eight were copied from the OneDrive summer folder. The Reisach 2023 file is the 15-page paper, taken from the local 675-page CAAD Futures volume. The Wood Handbook (Ross 2010) and its mechanical-properties chapter (Senalik and Farber 2021) came from the Forest Service. The other files are open copies from the publisher, a university repository, CUMINCAD, or eCAADe.
- **Result / observation:** 37 citations still have no file. Brown (2023) on ResearchWorks returned 403. Moradei et al. (2018) on EPFL Infoscience returned 429. The Branco and Descamps (2015) manuscript on the University of Minho repository did not download. The rest had no open PDF that could be downloaded. Nothing was taken from a paywall bypass.
- **Follow-ups:** Download the three blocked open copies from the links in `Bibliography.md` if a browser session can get them. Component-Reference does not need an update.

### 2026-11-23 — docs: Bibliography added under Thesis/Literature

- **Motivation:** The next set of sources for the offcut and joint work arrived as a reference list, without PDFs.
- **Files:** `Thesis/Literature/Bibliography.md`; `Thesis/Literature/README.md`
- **Before → after:** `Thesis/Literature/` held 17 PDFs and an index of those files. It now also holds 74 citations. Two exports of the same paper were kept once: Dissanayake, Gunawardena, and Mendis (2025), and Ilgın, Karjalainen, and Koponen (2022). `B. (2007). Snap-Fit Design Manual.` is entered as BASF Corporation (2007); the manual’s copyright line is © 2007 BASF Corporation. The all-caps step-joint title is Braun and Kromoser, WCTE 2023, https://doi.org/10.52202/069179-0192, pages 1409-1415. Repeated page numbers such as 5570-5570 were left as exported.
- **Result / observation:** No PDFs were added for this set. Nine of the citations already have a file in the OneDrive summer folder, listed at the bottom of `Bibliography.md`. The Reisach 2023 file there is the 675-page CAAD Futures 2023 volume. `petras-vestartas-thesis.pdf` is EPFL thesis no. 8928.
- **Follow-ups:** Copy those nine files into `Thesis/Literature/` if they should live in the repo. Component-Reference does not need an update.

### 2026-11-23 — docs: Research papers added under Thesis/Literature

- **Motivation:** The summer reading set on irregular timber, offcuts, scanning, and digital fabrication needed to live with the thesis notes in this repo.
- **Files:** `Thesis/Literature/` (17 PDFs and `README.md`); `Thesis/README.md`; this log.
- **Before → after:** The papers were only in the OneDrive folder `Personal\Masters\26 Summer`. Copies with the same short filenames are now in `Thesis/Literature/`. The index lists the title printed on each first page. `sylvan-scrapple.pdf` is the Macdonald and Schumann paper “From Roundwood to Round Walls”; the file name does not match that title. `tree-to-timber.pdf` is a University of Virginia studio brief, not a journal article.
- **Result / observation:** The 17 PDFs are about 43.5 MB together. They are in the working tree and are not committed.
- **Follow-ups:** Commit when the copies should be in git history. Component-Reference does not need an update.

### 2026-11-19 — docs: Twenty-piece third-column stock file

- **Motivation:** Column 3 needs its own measured-style pile, using the cross-sections already in the first two columns and new scrap numbers.
- **Files:** `Documentation/TestData/column_3.csv`
- **Before → after:** Test data had `column_1.csv` (scraps 1–88) and `column_2.csv` (89–101). Added 20 rows, scraps 102–121, `index;x;y;z`, no header. Sections are the existing ones: eight 1.5×3.5, four 1.5×2.5, three 1.5×7.125, three 1.625×2.625, two 1.3125×7. Lengths are new and run from 12″ to 44″.
- **Result / observation:** The single 1.875×3 board in column 2 was not repeated. Thickness and width match the other files; only the length changes from row to row.
- **Follow-ups:** Point a third CSV to Offcut at this file and merge it into Remaining Offcuts Pile. Component-Reference does not need an update (test data only).

### 2026-11-17 — fix: Remaining Offcuts flattens Pile and Used

- **Motivation:** Column offcut lists arrive on different branches. An unflattened Pile and Used pair does not subtract the packed scraps.
- **Files:** `Create/RemainingOffcuts_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Both inputs kept the incoming tree. The user had to right-click **P** and **U** and choose Flatten. Both pins now set `GH_DataMapping.Flatten` when the component is created and when an existing one is read.
- **Result / observation:** Seen on the canvas: the component only worked after those two pins were flattened. A later rebuild copied `bin\Debug\net48\SpruceBeetle.gha`. Grasshopper was not reopened.
- **Follow-ups:** Restart Rhino and reopen the file. The existing component should flatten P and U on load.

### 2026-11-17 — feature: Remaining Offcuts drops scraps already placed

- **Motivation:** A third column needs the scraps left after column 1 and column 2. The Python script did that subtraction. List Update does too, but it is hidden and throws when a used number is missing from the pile.
- **Files:** `Create/RemainingOffcuts_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** No visible component for leftovers. **Remaining Offcuts** (`Remain`) is on the Create tab. **Pile** is every scrap. **Used** is packed `Oc` from earlier columns, merged into one list. **Remaining** is the pile with those scrap numbers removed. A missing number warns instead of failing the solve.
- **Result / observation:** The first copy failed because Rhino 8 had `SpruceBeetle.gha` locked. A later rebuild copied `bin\Debug\net48\SpruceBeetle.gha` successfully. Grasshopper was not reopened.
- **Follow-ups:** Restart Rhino and wire column 1 `Oc` and column 2 `Oc` through Merge into Used.

### 2026-11-12 — docs: Test data reduced to column 1 and column 2

- **Motivation:** The test-data folder had generated piles and a placeholder. The two real measured piles need plain names.
- **Files:** `Documentation/TestData/` — every file removed except the two renames. `stock_measured_mixed.csv` is now `column_1.csv` (scraps 1–88). `stock_notes_2026-11-12.csv` is now `column_2.csv` (scraps 89–101).
- **Before → after:** 23 stock files, including JSON copies and the column-2 pick list. The folder now contains only `column_1.csv` and `column_2.csv`. Row contents of those two files are unchanged.
- **Result / observation:** Docs that still name `stock_measured_mixed.csv`, `stock_column_in.csv`, or the other deleted test files are stale.
- **Follow-ups:** Point Grasshopper at `column_1.csv` and `column_2.csv`. Component-Reference does not need an update (test data only).

### 2026-11-12 — docs: Placeholder 2×4 file removed; note batch starts at 89

- **Motivation:** `stock_2x4_36_50.csv` was a stand-in, not measured stock. The real note batch should continue from the measured file.
- **Files:** `Documentation/TestData/stock_2x4_36_50.csv` (deleted), `Documentation/TestData/stock_notes_2026-11-12.csv`, `Documentation/TestData/stock_column2_packed.csv`
- **Before → after:** The placeholder held scraps 89–98. It is deleted. The note batch moves from 99–111 to 89–101. The odd board is 95 (paper 7). Column 2’s pick list drops 95–98, which were the four placeholder boards that had been packed. Thirteen measured rows remain in that pick list.
- **Result / observation:** The next free scrap number after `stock_measured_mixed.csv` is 89.
- **Follow-ups:** Write 89–101 on these boards. Component-Reference does not need an update (test data only).

### 2026-11-12 — docs: Note batch continues at scrap 99

- **Motivation:** The note file has to merge with the measured pile and the added 2×4s without a repeated scrap number.
- **Files:** `Documentation/TestData/stock_notes_2026-11-12.csv`
- **Before → after:** Rows were numbered 1–13. They are now 99–111. `stock_measured_mixed.csv` ends at 88. `stock_2x4_36_50.csv` already uses 89–98, so 99 is the next free number. Sizes are unchanged. The odd board is 105 (was paper 7).
- **Result / observation:** Starting at 89 would have repeated the 36–50″ 2×4s.
- **Follow-ups:** Write 99–111 on these boards. Component-Reference does not need an update (test data only).

### 2026-11-12 — docs: Paper scrap 2 is 15.875″ long

- **Motivation:** The note batch was missing the length for paper number 2.
- **Files:** `Documentation/TestData/stock_notes_2026-11-12.csv`
- **Before → after:** No row 2. Added `2;1.5;2.5;15.875`, same 1.5 × 2.5 section as scraps 1 and 3–6. The file now has 13 rows, numbers 1–13.
- **Result / observation:** 15.875 is 15 7/8″. Number 2 still matches the paper label.
- **Follow-ups:** Component-Reference does not need an update (test data only).

### 2026-11-12 — docs: Note-batch scrap numbers start at 1

- **Motivation:** `stock_notes_2026-11-12.csv` is its own pile. The first column of that file is the number for that pile, not a continuation of scraps 1–98.
- **Files:** `Documentation/TestData/stock_notes_2026-11-12.csv`
- **Before → after:** Rows were numbered 99–110. They now use the paper numbers: 1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13. Paper 2 is still absent. Sizes are unchanged. Scrap 7 is still 1.875 × 3 × 15.4375.
- **Result / observation:** 99–110 was the wrong numbering for a separate file.
- **Follow-ups:** Component-Reference does not need an update (test data only).

### 2026-11-12 — docs: Hand-measured 2.5×1.5 and 2×4 batch, plus one odd piece

- **Motivation:** A new measured pile has to be added without reusing scrap numbers 1–98.
- **Files:** `Documentation/TestData/stock_notes_2026-11-12.csv`
- **Before → after:** Notes on paper only. Twelve rows, `index;x;y;z`, scraps 99–110. Paper 1 and 3–6 are 1.5 × 2.5 × 19.9375 (19 15/16). Paper 7 is 1.875 × 3 × 15.4375 (3 × 1.875 × 15 7/16). Paper 8–13 are dressed 2×4s, 1.5 × 3.5, lengths 21.625, 25.9375, 25, 22.8125, 21.9375, and 51.875. Paper 2 has no length and is omitted.
- **Result / observation:** The two groups share a section inside the group. Only paper 7 changes thickness, width, and length.
- **Follow-ups:** Confirm paper 7’s order is thickness 1.875, width 3. Component-Reference does not need an update (test data only).

### 2026-11-12 — docs: Second-column pick list from the packed scrap numbers

- **Motivation:** Column 1 used 39 scraps from `stock_measured_mixed.csv`. Column 2 was packed from the leftovers plus `stock_2x4_36_50.csv`, and the packed scrap numbers needed a reloadable cut list.
- **Files:** `Documentation/TestData/stock_column2_packed.csv`
- **Before → after:** No file for the second column. Seventeen rows, original scrap numbers kept, `index;x;y;z`, no header. Rows 1, 2, 3, 7, 11, 15, 46, 59, 60, 61, 85, 86, and 88 come from `stock_measured_mixed.csv`. Rows 95–98 come from `stock_2x4_36_50.csv` (46″, 48″, 49″, 50″). None of these numbers are in the column-1 used list.
- **Result / observation:** The Grasshopper count was pile 98, used 39, kept 59. Column 2 packed 17 of those 59. The other six new 2×4s (89–94, 36″ through 45″) were not in the packed list.
- **Follow-ups:** Component-Reference does not need an update (test data only).

### 2026-11-10 — docs: Ten added 2×4s, 36–50″, as a second stock file

- **Motivation:** A packed column should stay on its original CSV. Extra scraps for a second column need their own file and scrap numbers that do not match the first pile.
- **Files:** `Documentation/TestData/stock_2x4_36_50.csv`
- **Before → after:** No file for the added boards. Ten rows, `index;x;y;z`, no header. Indices 89–98 (after `stock_measured_mixed.csv`, which ends at 88). Every row is a dressed 2×4, `1.5;3.5`, with lengths 36, 38, 40, 42, 44, 45, 46, 48, 49, and 50 inches.
- **Result / observation:** These numbers also sit past `stock_column_2x4_2x6.csv` (ends at 71), so either existing column file can be merged with this one without a repeated Index.
- **Follow-ups:** Point a second CSV to Offcut at this path, Merge with the original stock, then List Update against the internalized column-1 Offcuts. Component-Reference does not need an update (test data only).

### 2026-11-03 — feature: Fusion script posts one NC program per scrap

- **Motivation:** Shop setup for the column is one fixture and one bore. Swapping the setup model updates the toolpath, and doing that by hand for every scrap took about 3–4 hours of computer time (user estimate, Nov 2). The script repeats that swap.
- **Files:** `Fabrication/Fusion/PostParts/PostParts.py`, `Fabrication/Fusion/PostParts/PostParts.manifest`
- **Before → after:** Each scrap needed its own setup, model pick, and NC program in Fusion. The script copies one selected master setup onto every component whose name is a scrap number (Lay Out Parts block names), generates the toolpath, and posts a file with that number.
- **Result / observation:** Fusion has no native “one setup per body” command. `OperationBase.duplicate` returns success or failure, so the script finds the new setup by name. Hole Recognition still cannot be created from scratch through the API; the script copies a setup that already has the bore. Not run inside Fusion yet.
- **Follow-ups:** Run it on two scraps in the fixture file and confirm the bore sits on the new part. If the copy keeps the master’s holes, switch this script to `RecognizedHoleGroup`. `Documentation/Component-Reference.md` (Lay Out Parts) could link this script.

### 2026-11-03 — fix: dowel clearance is added once to the hole diameter

- **Motivation:** A 0.395 dowel with `Cl` 0.004 drilled a 0.403 hole. Clearance was added on each side (`Dia + 2 * Cl`). For a round hole the shop number is the extra on the diameter, once.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Fit, spacing, the open-end test, and the `Holes` cylinder used `Dia + 2 * Cl`. They now use `Dia + Cl`. A 0.395 dowel with `Cl` 0.004 drills 0.399. The dowel solid stays at `Dia`.
- **Result / observation:** The clearance self-check expected `Dia + 2 * Cl` to miss a 1 inch face at `Cl` 0.01 (hole 1.01). That case now fits (hole 1.00). The miss case is `Cl` 0.02 (hole 1.01). `ColumnDowels.Check()` passed. Debug build succeeded (only the pre-existing `CS0472` warnings) and wrote `bin/Debug/net48/SpruceBeetle.gha`. Grasshopper was not reopened.
- **Follow-ups:** Recompute Dowel Column and measure `H`. It should read `Dia + Cl`. Component-Reference is updated.

### 2026-10-31 — fix: Baked block shows the scrap number once

- **Motivation:** The Rhino selection menu showed `39 - 39` and, after a second bake, `21-2 - 21-2`. The user wants the stock number once.
- **Files:** `Fabricate/LayOutParts_GH.cs`
- **Before → after:** The block definition and the instance were both named with the scrap number, and a name already in the file was saved as `21-2`. The definition is now the only name. The instance name is blank. Baking again updates that block instead of adding a `-2` copy, and deletes earlier `21-2` definitions.
- **Result / observation:** Seen in the selection menu after the previous bake. Not re-baked after this change.
- **Follow-ups:** Close Rhino, rebuild, delete the current blocks, bake once. Component-Reference does not need an update.

### 2026-10-31 — fix: Breps keep the scrap number for Lay Out Parts

- **Motivation:** Lay Out Parts warned that all 39 parts had no scrap number. The solids were breps, and the number only lived on the Offcut.
- **Files:** `Base/Offcut.cs`, `Base/Offcut_GH.cs`, `Create/GetBrep_GH.cs`, `Packing/PackedOffcuts.cs`, `Fabricate/LayOutParts_GH.cs`
- **Before → after:** A brep wire into Lay Out Parts was named `part-1`, `part-2`, and the component turned orange. Offcut-to-brep casts, Get Brep, and packed solids now store the scrap number on the brep. Lay Out Parts reads that number, so the warning clears when the geometry came from an Offcut.
- **Result / observation:** Seen on the canvas: Point layout of 39 parts, warning that none had a scrap number. The project compiled, but copying `SpruceBeetle.gha` failed because Rhino 8 had the file locked.
- **Follow-ups:** Close Rhino, rebuild, let the definition recompute. The orange warning should clear and block names should match Used Offcuts. Component-Reference does not need an update.

### 2026-10-31 — fix: Block names use the scrap number, not the list position

- **Motivation:** Baked blocks showed up as 0, 1, 2. The scrap numbers on the wood, and in Used Offcuts, start at 4, 8, 9.
- **Files:** `Fabricate/LayOutParts_GH.cs`, `Fabricate/PartLayout.cs`, `Documentation/Component-Reference.md`
- **Before → after:** A part with no Offcut was named from its place in the list, so the first block was `0`. Names now come from the Offcut index. Bare breps with no number are named `part-1`, `part-2`, and the component warns. Optional input `N` accepts a number list in the same order as Parts.
- **Result / observation:** The green Used Offcuts panel's left column is Grasshopper's row count. The scrap number is the right-hand value. The project compiled, but copying `SpruceBeetle.gha` failed because Rhino 8 had the file locked.
- **Follow-ups:** Close Rhino, rebuild, delete the old 0, 1, 2 blocks, wire Offcuts into Lay Out Parts, bake again. Component-Reference is updated.

### 2026-10-31 — feature: Bake lays out scraps as named Rhino blocks

- **Motivation:** Fusion toolpaths need each scrap as its own component, named with the number on the wood. Named breps import as Body 1, Body 2.
- **Files:** `Fabricate/LayOutParts_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Baking Lay Out Parts wrote unnamed breps. It now writes one block per scrap. The block and the instance are named with the scrap number (`12`, or `12-2` if that block name already exists). The block origin is the part corner, with length on the block Y axis. Fusion's 3dm import turns those blocks into components.
- **Result / observation:** Debug build succeeded. Not imported into Fusion this turn.
- **Follow-ups:** Bake a short row, save the 3dm, and open it in Fusion to confirm component names. Component-Reference is updated.

### 2026-10-31 — feature: Line layout sorts parts by scrap number

- **Motivation:** The spaced row should match the order the pieces are cut, which is the number written on each scrap.
- **Files:** `Fabricate/PartLayout.cs`, `Fabricate/LayOutParts_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Line mode placed parts in input order. It now sorts by Offcut `Index`, lowest first. Equal numbers keep their incoming order. Breps with no Offcut go after the numbered pieces, still in input order. Point mode is unsorted.
- **Result / observation:** Debug build succeeded (`bin\Debug\net48\SpruceBeetle.gha`). Not checked on the Grasshopper canvas.
- **Follow-ups:** Open Rhino and confirm a packed list comes out 1, 2, 3… along X. Component-Reference is updated.

### 2026-10-31 — feature: Lay Out Parts length runs along Y

- **Motivation:** Fusion import should see each part's length on Y, a quarter-turn from the first layout.
- **Files:** `Fabricate/PartLayout.cs`, `Fabricate/LayOutParts_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Longest edge on base X, middle on Y, row stepped by that length. Longest edge is now on base Y, middle on X, thinnest still on Z. Line mode still steps along X, by the middle dimension plus the gap, so the parts sit side by side.
- **Result / observation:** The project compiled. Copying `SpruceBeetle.gha` into `bin\Debug\net48` failed because Rhino 8 had the file locked, so Grasshopper is still running the previous orientation.
- **Follow-ups:** Close Rhino, rebuild, then confirm a long board's length is parallel to Y. Component-Reference is updated.

### 2026-10-31 — feature: Lay Out Parts for a Fusion import

- **Motivation:** Packed and curve-aligned parts keep the rotation of the column or the curve. Imported into Fusion, those bodies sit at odd angles to the origin.
- **Files:** `Fabricate/LayOutParts_GH.cs`, `Fabricate/PartLayout.cs`, `Documentation/Component-Reference.md`
- **Before → after:** No layout component. **Lay Out Parts** (`LayOut`, Fabricate) takes Offcuts or breps, squares each solid so the longest edge is on base X and the thinnest on base Z, then either spaces them along that X (`Line`, gap defaults to the thickest part's smallest side) or stacks them on the base origin (`Point`). Bake output `G` for the Fusion 3dm. Parts without square faces fall back to the world box and raise a warning.
- **Result / observation:** Debug build succeeded (`bin\Debug\net48\SpruceBeetle.gha`). Placement was not executed in Rhino: a Rhino session was open, but the MCP listener on port 1999 was not, so a tilted-box check did not run.
- **Follow-ups:** Open Grasshopper in the current Rhino (or restart Rhino if it was already open before this build) and confirm Line and Point on a packed column before the Fusion import. Component-Reference is updated.

### 2026-10-30 — docs: Last two length corrections on the measured stock

- **Motivation:** The hand check of the clipboard transcription was finished.
- **Files:** `Documentation/TestData/stock_measured_mixed.csv`
- **Before → after:** Still 88 rows. Row 2 length 28.5 → 25.5. Row 38 length 28.5 → 28.8125. Cross-sections are unchanged: rows 1–7 are 1.5×7.125, 8–72 are 1.5×3.5, 73–84 are 1.625×2.625, 85–88 are 1.3125×7.
- **Result / observation:** Measuring, copying to paper, and checking the transcription took about 3 hours. Lengths were written on the wood and again on paper; irregular pieces also needed width and thickness. The paper-to-CSV step misread several fractions.
- **Follow-ups:** Component-Reference does not need an update (test data only).

### 2026-10-30 — docs: Hand corrections on the measured stock file

- **Motivation:** The clipboard transcription had two bad 2×8 lengths and two wrong thicknesses.
- **Files:** `Documentation/TestData/stock_measured_mixed.csv`
- **Before → after:** Still 88 rows, `index;x;y;z`, no header. Row 4 length 42.875 → 42.375. Row 5 length 18.5 → 19.5. Rows 73–84 thickness 0.625 → 1.625 (section is now 1⅝ × 2⅝). Rows 85–88 thickness 1.9375 → 1.3125 (section is now 1 5/16 × 7). Lengths on 73–88 are unchanged.
- **Result / observation:** The other 86 lengths and the 2×4 block (rows 8–72) were left as transcribed.
- **Follow-ups:** Component-Reference does not need an update (test data only).

### 2026-10-30 — docs: Measured mixed-section stock from the clipboard notes

- **Motivation:** Column packing needs a real measured pile of mixed sections, not only generated test lengths.
- **Files:** `Documentation/TestData/stock_measured_mixed.csv`
- **Before → after:** File did not exist. 88 rows, `index;x;y;z` in inches, no header. Rows 1–7 are 1.5×7.125, 8–72 are 1.5×3.5, 73–84 are 0.625×2.625 (2⅝ × ⅝), 85–88 are 1.9375×7 (1 15/16 × 7). Sheet number 89 has no length and is omitted.
- **Result / observation:** Lengths are the close-up readings. Rows 4 and 5 are still 42.875 and 18.5; those two are the ones left for a hand edit.
- **Follow-ups:** Correct rows 4 and 5. Component-Reference does not need an update (test data only).

### 2026-10-29 — docs: One 44″ and one 60″ 2×4 added back to the column cut list

- **Motivation:** The user wanted a couple of longer parts in the otherwise ≤36″ pile.
- **Files:** `Documentation/TestData/stock_column_2x4_2x6.csv`
- **Before → after:** 69 parts, longest 36″ → 71 parts. New rows 64 (`1.5;3.5;44`) and 65 (`1.5;3.5;60`) sit after the 2×4s. The 2×6 rows moved from 64–69 to 66–71 with the same sizes. These two are added parts, not re-joined from the earlier cuts.
- **Result / observation:** Total 2×4 length is now 1609″ (was 1505″). The 2×6 total stays 192″. Volume is about 10,031 cubic inches. The 60″ part is the only piece longer than half the 96″ column height.
- **Follow-ups:** Same re-pack as the entry below. Component-Reference does not need an update (test data only).

### 2026-10-29 — docs: Column cut list capped at 36″ per part

- **Motivation:** The test pile for the 24 × 24 × 96 column should be made of shorter parts, with nothing longer than 36″.
- **Files:** `Documentation/TestData/stock_column_2x4_2x6.csv`
- **Before → after:** The file had 47 parts with 16 over 36″: 2×4s at 40, 42, 44, four at 48, 60, 64, two at 72, 78, and two at 84, plus two 2×6s at 96. Each one is now cut into two or three pieces of 12–36″ (for example 48 → 24 + 24, 78 → 36 + 30 + 12, 96 → 32 + 32 + 32 and 36 + 36 + 24). Parts at 36″ or shorter are unchanged. The file is now 69 parts: rows 1–63 are 2×4 (`1.5;3.5`), sorted shortest first, and rows 64–69 are 2×6 (`1.5;5.5`). Saw kerf is ignored.
- **Result / observation:** The longest part is 36″ and the shortest is still 12″. Total 2×4 length stays 1505″, total 2×6 length stays 192″, and volume stays 9,485 cubic inches, so this is the same lumber in shorter pieces. Nothing can run more than 36″ up the 96″ column now, so Spine Column has no long sticks to stand first. The pack results for this file in the 2026-10-28 Bond Column entry are for the old 47-part list.
- **Follow-ups:** Re-pack the 24 × 24 × 96 box with Bin Packing EB-AFIT, Stagger Column, and Bond Column and compare to the 47-part results. Component-Reference does not need an update (test data only).

### 2026-10-28 — docs: Examples.gh versions 27 and 28 filled in

- **Motivation:** The `Examples.gh` version table in the timeline had two rows marked "not listed".
- **Files:** `Thesis/Timeline/Work-Timeline.md`
- **Before → after:** Versions 27 and 28 were unknown. Version 27 is Sep 14, 10:53 PM, 24.2 KB; version 28 is Sep 19, 11:59 AM, 46.6 KB. The per-day table now reads Sep 14: versions 22–27, 11:30 AM – 10:53 PM; Sep 19: versions 28–34, 11:59 AM – 4:57 PM. The "Sep 14–19 not listed" row and the gap item asking for these two versions are removed.
- **Result / observation:** All 71 `Examples.gh` versions are now listed. No saves fall between Sep 14 and Sep 19.
- **Follow-ups:** `Dowel Model.3dm` and `.3dmbak` version history. Component-Reference does not need an update.

### 2026-10-28 — docs: Version-list screenshots removed from the timeline

- **Motivation:** The user sent the OneDrive version-list screenshots as a data source, not as images for the timeline.
- **Files:** `Thesis/Timeline/Work-Timeline.md`, `Thesis/Timeline/images/` (eight `*-versions.png` files deleted)
- **Before → after:** The timeline showed six screenshots of the `Examples.gh` version list and two for `Examples.3dm` and `Packed Tenon joints.gh`. Those images and their links are gone. The version tables, dates, sizes, and observations taken from them stay.
- **Result / observation:** 57 images remain, all linked, none unused.
- **Follow-ups:** None. Component-Reference does not need an update.

### 2026-10-28 — docs: File creation dates and two more OneDrive version lists in the timeline

- **Motivation:** The user sent version histories for `Packed Tenon joints.gh` and what was taken to be the dowel model, which showed only one version.
- **Files:** `Thesis/Timeline/Work-Timeline.md`, `Thesis/Timeline/images/2026-10-28_152755-examples-3dm-versions.png`, `Thesis/Timeline/images/2026-10-28_152809-packed-tenon-joints-gh-versions.png`
- **Before → after:** The snapshot table had only last-saved dates. It now has the Windows creation date for each file and the new version counts. A new "Other OneDrive version histories" table lists `Examples.3dm` (one version) and `Packed Tenon joints.gh` (two versions). The Oct 6 day entry notes when `Dowel Model.3dm` was created. The Examples.gh section no longer says the Aug 28 canvases were unsaved.
- **Result / observation:** The one-version history (308 KB, Sep 14 at 4:25 PM) is `Examples.3dm`, not `Dowel Model.3dm`, which is 68.8 MB and was last saved Oct 28 at 3:23:47 PM. `Dowel Model.3dm` and its `.3dmbak` were created Oct 6 at 11:00:39 AM, the same minute as `Examples.gh` version 53 and 14 minutes after the Oct 6 Rhino autosave, so that file holds work from Oct 6 on. `Initial_Tests.gh` and `.3dm` were created Aug 28 at 4:04–4:05 PM, right after that day's last screenshot, so the Aug 28 tests were saved there; the earlier timeline said the Aug 28 window was unnamed. `Examples.3dm` was created Sep 9 at 10:40 AM, the same minute as `Examples.gh` version 4. `Packed Tenon joints.gh` was created Sep 20, after its last save on Sep 19, so it was copied or downloaded onto this computer. Its two versions are Sep 19 at 2:48 PM (35.6 KB) and 3:11 PM (14.2 KB). Untested explanation for the short Rhino histories: a Rhino save with backup renames the old file to `.3dmbak` and writes a new `.3dm`, which OneDrive may treat as a new file. All 65 image links in the timeline resolve.
- **Follow-ups:** Check the version history on both `Dowel Model.3dm` and `Dowel Model.3dmbak`. Component-Reference does not need an update.

### 2026-10-28 — docs: Examples.gh OneDrive version history added to the timeline

- **Motivation:** OneDrive version history is the dated record of the Grasshopper definition. It shows which version to download to see the work as it was on a given day.
- **Files:** `Thesis/Timeline/Work-Timeline.md`, `Thesis/Timeline/images/` (six screenshots of the OneDrive version list, `2026-10-28_1526xx-examples-gh-versions.png` and `152703`)
- **Before → after:** The timeline listed OneDrive history as not pulled. It now has an `Examples.gh` section: a per-day table (versions, save times, sizes, the work logged that day), every version in a collapsible table, and the user's screenshots of the list. Gaps now ask for the `Dowel Model.3dm` history, the two missing `Examples.gh` rows, and a comparison of versions 54 and 55.
- **Result / observation:** 71 versions, from Sep 9 at 9:22 AM to Oct 28 at 3:23 PM. Versions 27 and 28 (between Sep 14 at 10:35 PM and Sep 19 at 12:16 PM) were not in the screenshots. Version 71 matches the local file (saved 3:23:40 PM, 511,168 bytes). Version 1 is from Sep 9, so the Aug 28 and Sep 2 canvases were not this file. Between version 54 (Oct 8, 3:08 PM, 40.3 KB) and version 55 (3:38 PM, 492 KB) the file grew by about 450 KB and stayed near 500 KB afterward; the cause is not known yet. Versions 21, 24, 69, and 70 share their minute with the saves of `Examples.3dmbak`, `Examples.3dm`, `Dowel Model.3dmbak`, and `Dowel Model.3dm`. All 63 image links in the timeline resolve.
- **Follow-ups:** Get the `Dowel Model.3dm` version history. Fill in versions 27 and 28. Open versions 54 and 55 to see what was added on Oct 8. Component-Reference does not need an update.

### 2026-10-28 — setup: Thesis-Planning renamed Thesis; change log and timeline moved into it

- **Motivation:** Thesis records (the lab notebook, the work timeline, the calendar, the proposal) were split between `Documentation/` and `Thesis-Planning/`. The user asked for them in one folder named `Thesis`.
- **Files:** `Thesis-Planning/` → `Thesis/` (git rename); `Documentation/Thesis-Change-Log.md` → `Thesis/Thesis-Change-Log.md` (git rename); `Documentation/Timeline/` → `Thesis/Timeline/` (was untracked); `Thesis/README.md`; `Documentation/README.md`; `README.md`; `.cursor/rules/thesis-change-log.mdc`
- **Before → after:** The change log lived at `Documentation/Thesis-Change-Log.md`, the timeline at `Documentation/Timeline/`, and the calendar and proposal in `Thesis-Planning/`. All three are now under `Thesis/`. The logging rule points at `Thesis/Thesis-Change-Log.md`. The links at the top of this log go to `../Documentation/` for the plugin docs. `Thesis/README.md` lists the log and the timeline with the calendar files. `Documentation/README.md` and the root `README.md` link to the `Thesis` folder instead of the old paths. Plugin docs stay in `Documentation/`: Component-Reference, Packing-Joints, Column-Fill, TestData, Examples, Reproduce. File paths in older entries below are left as they were written.
- **Result / observation:** A link check over every Markdown file in `Thesis/`, `Documentation/README.md`, and the root `README.md` found no broken links. No other file outside this log mentions `Thesis-Planning`, `Documentation/Thesis-Change-Log`, or `Documentation/Timeline`.
- **Follow-ups:** If `Packing-Joints.md` is treated as thesis writing rather than a plugin spec, it can move too. Component-Reference does not need an update.

### 2026-10-28 — docs: Timeline screenshots carry the issue, discussion, and outcome from each chat

- **Motivation:** The first timeline captions only described what was on screen. Showing the work needs the problem each screenshot was sent with and what came of it.
- **Files:** `Documentation/Timeline/Work-Timeline.md`, `Documentation/Timeline/images/` (now 57 PNGs)
- **Before → after:** Each day's table of one-line captions became one block per chat message. A block shows the screenshot or screenshots sent together, then what they show, the question or problem raised, what the reply found, and the outcome (taken from the change log when the chat reply ended before the fix), plus the chat ID. Fifteen screenshots that were missing were added from Cursor's workspace image folder: nine from the Sep 2 axis-mapping session, three from the Sep 25 outside-key discussion, and one each from Oct 12, Oct 13, and Oct 28. Every existing screenshot was swapped for the original from that folder, because the copies in the chat assets folder had been recompressed. Four `-pasted` names moved to the earlier time the image was pasted into the chat box (Aug 28 14:57 → 14:56, Oct 8 15:40 → 15:38, Oct 9 14:11 → 13:38, Oct 16 11:18 → 11:03). One Oct 9 image that repeated `133435` without the blue mark and was never sent was dropped.
- **Result / observation:** The Aug 28, 3:00 PM screenshot was a Logison CSV 2 Box definition, not a Spruce Beetle pack; the first timeline had captioned it as the first Bin Packing run. The Sep 2 session shows the path to the Z-up fix: the input box taken from a side face, beginner questions about Domain and Domain Box, a reply that wrongly assumed a Brep on Domain Box `B`, and then the Y-up library mapping found at 3:24 PM and fixed in code at 10:11 PM. All 57 image links in the page resolve, and no file in `images/` is unused.
- **Follow-ups:** Same as the earlier timeline entry: OneDrive version history, "not before" dates for the columns in `Dowel Model.3dm`, and checking `RhinoAutosave.3dm`. Component-Reference does not need an update.

### 2026-10-28 — docs: Reconstructed work timeline with dated screenshots

- **Motivation:** A month of iterations went into one Rhino file (`Dowel Model.3dm`) and one Grasshopper file (`Examples.gh`), saved over each other. Neither file records when an object was made. The order of the work is needed to show it in the thesis.
- **Files:** `Documentation/Timeline/Work-Timeline.md`, `Documentation/Timeline/images/` (43 PNGs), `Documentation/README.md`
- **Before → after:** No timeline existed. The new page lists the dated sources: change log entries, git commits, screenshots, snapshot files on OneDrive and in the Rhino and Grasshopper autosave folders, and a table giving the earliest day each visible feature could appear on a column. The day-by-day section runs from Aug 27 to Oct 28 with captions. Screenshots were copied from the Cursor chat image folder and renamed by date. Names with six digits keep the capture time from the original filename; names ending in `-pasted` use the time the image was pasted into chat. Three duplicate pastes were dropped. Five images that are not model work were left out: Fusion 360 preferences, two Rhino options dialogs, an Amazon product page, and a blank March 2027 calendar template.
- **Result / observation:** The current `Dowel Model.3dm` and `Examples.gh` were last saved Oct 28, 12:45 PM. Older snapshots exist from Sep 8 (`Initial_Tests`), Sep 13–14 (`Examples.3dm` and its backup), Sep 19 (`Packed Tenon joints.gh`), Oct 2 (`Examples_autosave.gh`), Oct 6 (`RhinoAutosave.3dm`), and Oct 27 (`Dowel Model.3dmbak`). Screenshots cover Aug 28, Sep 2, 9, 23, Oct 2, 5, 6, 8, 9, 12, 16, and 28. The Aug 28 and Sep 2 screenshots show packed pieces lying in a row beside the column, before the Sep 2 evening fix to container size and Z-up mapping. OneDrive version history was not checked.
- **Follow-ups:** Pull the OneDrive version history for `Dowel Model.3dm` and `Examples.gh` and keep one copy per working day. Give each column in the current file a "not before" date from the feature table. Open a copy of `RhinoAutosave.3dm` to see which file it was. Component-Reference does not need an update.

### 2026-10-28 — feature: Bond Column packs a running bond in plan so dowels join the whole column

- **Motivation:** Plan views of packed columns showed two or more bodies with no connection. Dowel Column only joins boards through their wide faces. The locked packers turn every board the same way, and in a grid of one width the seams inside a layer run straight through every layer. Boards across such a seam only meet edge to edge, so no dowel crosses it. In elevation the ends were already staggered well. The same brick bond was needed in plan.
- **Files:** `Packing/BondPacker.cs`, `Packing/BondColumn_GH.cs`, `Documentation/Component-Reference.md`, `Documentation/Column-Fill-2x2x8.md`
- **Before → after:** Cause in `AxisLockPacker.FindPose`: the turned footprint is only kept when it sits strictly lower, and ties go to the lowest X, then the lowest Z. Every board kept its first orientation on the same grid, so the seams lined up. New **Bond Column** (`BondCol`, GUID `B4C71E28-5D93-4A6F-8E12-7F3A0D9C6B41`) keeps every thickness on one plan axis, so every wide face points the same way. A board's side edges stay at least `Bo` (default 1.5) from every seam in a layer it touches face to face. Candidate spots include centered on a seam and `Bo` either side of it. The edge gap the offset leaves is filled by a narrower scrap when one fits, never by a turned board. Ends stagger by `St` (default 4) as in Stagger Column, and nothing bridges a hole. It packs with thickness along X and along Y and keeps the larger volume. The remark gives the axis, the number of groups joined through wide faces (contact at least `Bo` across and in height), the number of boards still next to a seam, and the number of aligned ends. It warns when there is more than one group. Stagger, Spine, and Bin Packing are unchanged.
- **Result / observation:** `BondPacker.Check()` passed with 0 failures, run by reflection on the built assembly outside Grasshopper. A 7 × 7.5 × 48 box of 2×4s forms one group with no board next to a seam. With `Bo = 0` the same pile packs a grid and splits into more than one group. A 24 × 24 × 96 column of 260 2×4s forms one group. In a 7 × 7.5 box, 1.5 × 1.5 scraps fill the wall gaps beside the offset boards. The table below compares the same stock with `St = 4` and contact `Bo = 1.5`; groups for Stagger were counted with the same rule.

  | Stock and box | Stagger packed / volume / groups | Bond packed / volume / groups |
  | --- | --- | --- |
  | `stock_column_2x4_2x6.csv`, 7 × 7.5 × 96 | 12 / 4,059 / 8 | 12 / 4,059 / 1 |
  | `stock_column_2x4_2x6.csv`, 24 × 24 × 96 | 47 / 9,485 / 6 | 47 / 9,485 / 1 (12 boards next to a seam) |
  | `stock_3.5x1.5_lengths_250.csv`, 7 × 7.5 × 96 | 10 / 3,954 / 2 | 12 / 3,966 / 1 |
  | `stock_3.5x1.5_lengths_250.csv`, 24 × 24 × 96 | 175 / 51,098 / 12 | 150 / 45,187 / 1 |
  | `parts_varied_250.csv`, 24 × 24 × 96 | 73 / 42,370 / 18 | 83 / 46,874 / 1 |

  The price of the bond shows in the full 2×4 column: 82% filled against 92%. Stagger turns boards to fill the 3 inch strip left at the wall (24 is not a multiple of 3.5). Bond Column will not, because a turned board would meet its neighbors edge on. In the 24 × 24 case with only 47 parts, the partly filled floor ran out of offset spots and 12 boards went beside a seam; it was still one group. Plan sections of the 7 × 7.5 pack showed the 2×6s and the 2×4 pairs alternating with offset seams. Run time on the 250-part piles was 0.8 s and 2.1 s for Bond, against 44 s and 108 s for Stagger. MSBuild Debug compiled. The copy to `bin/` was blocked because Rhino 8 (PID 36852) holds `SpruceBeetle.gha`; the built assembly is in `obj/Debug/net48/`. The Grasshopper viewport was not opened.
- **Follow-ups:** Close Rhino, rebuild, reload Grasshopper, and wire the same CSV and box into Stagger Column and Bond Column. Feed Bond Column `Oc` into Dowel Column and confirm that the rods cross the offset seams. The group count could also go on Dowel Column so every packer reports it. Component-Reference and the column-fill tweak table are updated.

### 2026-10-27 — docs: Drop full-length 2×4s from the bought-lumber cut list

- **Motivation:** An uncut 96″ 2×4 is a full board, so it would not show up as a scrap in this pile.
- **Files:** `Documentation/TestData/stock_column_2x4_2x6.csv`
- **Before → after:** Rows 46–48 were `1.5;3.5;96`. Those three rows are gone. The file is 47 parts. Longest 2×4 is 84″ (two of them). The two bought 2×6 × 8′ boards stay as rows 46–47, `1.5;5.5;96`. Combined 2×4 length is 1505″ (about 125.4 ft).
- **Result / observation:** Seven pieces are still at least 72″: two 72″, one 78″, two 84″, and the two 96″ 2×6s. Volume is about 9,500 cubic inches.
- **Follow-ups:** Component-Reference does not need an update (test data only).

### 2026-10-27 — docs: Column cut list from bought 2×4s and two 2×6×8′ boards

- **Motivation:** The next column pack should use the lumber actually purchased: dressed 2×4 (1.5″ × 3.5″) plus two 2×6 × 8′ boards, cut into parts long enough to handle and with a few sticks long enough to run up the 96″ column.
- **Files:** `Documentation/TestData/stock_column_2x4_2x6.csv`
- **Before → after:** That file did not exist. It is 50 rows, `index;x;y;z` in inches, no header. Rows 1–48 are `1.5;3.5` with lengths from 12″ to 96″ (shortest first). Nothing is under 12″. Eight of those are at least 72″ (3/4 of the column height): two at 72″, one at 78″, two at 84″, three at 96″. Rows 49–50 are the two bought boards left full length, dressed 2×6 as `1.5;5.5;96`. Combined 2×4 length is 1793″ (about 149.4 ft).
- **Result / observation:** 50 parts, minimum length 12″, ten pieces at 72″ or longer including the two 2×6s. Volume is about 11,000 cubic inches against the 55,296 cubic inch column, so this pile cannot fill the box solid.
- **Follow-ups:** Point CSV to Offcut at this file and pack the 24×24×96 box. Spine Column can take the 96″ sticks first. Component-Reference does not need an update (test data only).

### 2026-10-26 — docs: Weekday boxes wider than weekend boxes

- **Motivation:** Handwriting happens on work days. Equal seven-column boxes made Monday–Friday narrower than they need to be.
- **Files:** `Thesis-Planning/Printable-Calendar.html`, `Thesis-Planning/Printable-Calendar.pdf`
- **Before → after:** Sunday through Saturday shared the row equally, and a month with six weeks had shorter boxes than a month with five. Monday–Friday are now the same width and the same height on every page. Saturday and Sunday are narrower. Each week row is 1.14 inches tall.
- **Result / observation:** PDF is still letter landscape, 8 pages. Checked after reprint.
- **Follow-ups:** Component-Reference does not need an update.

### 2026-10-26 — docs: Printable calendar switched to landscape

- **Motivation:** The month grid was portrait. Landscape gives a wider box to write in.
- **Files:** `Thesis-Planning/Printable-Calendar.html`, `Thesis-Planning/Printable-Calendar.pdf`, `Thesis-Planning/README.md`
- **Before → after:** Each page was letter portrait (8.5 by 11 inches). Each page is now letter landscape (11 by 8.5 inches). The dates in the boxes are unchanged.
- **Result / observation:** The reprinted PDF MediaBox is 792 by 612 points, which is letter landscape, and it is still 8 pages.
- **Follow-ups:** Component-Reference does not need an update.

### 2026-10-26 — docs: Printable monthly calendar for handwriting

- **Motivation:** The date list and the Outlook file are not a page you can print and write on.
- **Files:** `Thesis-Planning/Printable-Calendar.html`, `Thesis-Planning/Printable-Calendar.pdf`, `Thesis-Planning/README.md`, `Thesis-Planning/Calendar.md`
- **Before → after:** No printable grid. Added eight letter-size months, October 2026 through May 2027, with LSU A&M employee holidays and the thesis deadlines in the day boxes. The rest of each box is blank.
- **Result / observation:** Checked October, December, January, and March in the browser. October 26 is Monday. December 24–25 and 28–31 are winter holiday. January 21–22 hold the add and forms deadlines. March 1 is Monday, March 25 is the upload, and March 26 is Good Friday. The PDF is 8 pages.
- **Follow-ups:** Component-Reference does not need an update.

### 2026-10-26 — docs: Outlook calendar file keeps employee holidays and thesis deadlines

- **Motivation:** The import file also carried student breaks. Those days do not change the employee work schedule.
- **Files:** `Thesis-Planning/Spring-2027-Thesis.ics`, `Thesis-Planning/README.md`, `Thesis-Planning/Calendar.md`
- **Before → after:** The `.ics` included student Thanksgiving, fall finals, the start of spring classes, the student Mardi Gras span, and spring break. Those events are removed. Employee closures and the Graduate School deadlines remain.
- **Result / observation:** Re-import replaces same-UID events. Events that were deleted from the file stay on a calendar that was already imported; those have to be deleted by hand.
- **Follow-ups:** Component-Reference does not need an update.

### 2026-10-26 — docs: Committee step is the defense form, not a fall appointment form

- **Motivation:** The planning checklist told the student to get committee approval in the fall without saying which form, if any, the Graduate School actually uses.
- **Files:** `Thesis-Planning/Calendar.md`
- **Before → after:** The checklist said to confirm the committee and finish outside-member approval this fall. It now says an email agreement is enough until the Request for Master’s Defense and Degree Audit, and a CV is added only for someone who is not LSU graduate faculty.
- **Result / observation:** The current Graduate School forms list has no separate committee-appointment form. The defense-and-audit form is what names the committee. Department practice can still be earlier.
- **Follow-ups:** Confirm with the graduate coordinator whether the department keeps its own committee sheet. Component-Reference does not need an update.

### 2026-10-26 — docs: Spring 2027 thesis calendar and planning folder

- **Motivation:** Graduation paperwork and the writing schedule have to sit on real days off. LSU A&M employee holidays are a different list from the student academic calendar.
- **Files:** `Thesis-Planning/README.md`, `Thesis-Planning/Calendar.md`, `Thesis-Planning/Spring-2027-Thesis.ics`, `Thesis-Planning/Proposal/README.md`, `Thesis-Planning/Submissions/README.md`, `Documentation/README.md`
- **Before → after:** The repo had no graduation calendar. It now has the Graduate School deadlines for a Spring 2027 thesis, the FY 2026–27 LSU A&M employee holidays (PM-5), and the student breaks that still count as work days, plus an Outlook import file and folders for the proposal and submission confirmations.
- **Result / observation:** Application for Degree has been open since September 5, 2026. Hard dates are January 21 (add 8000), January 22 (degree application and defense request, 4:30 p.m.), March 25 (upload, 4:30 p.m.), and April 16 (editor corrections, 4:30 p.m.). Employee winter closure is December 24 through January 1, return January 4. Mardi Gras day off is Tuesday, February 9 only. Spring break (March 8–12) is a class holiday; PM-5 still schedules employees to work. Research and writing milestones are not assigned yet.
- **Follow-ups:** Add the project proposal under `Thesis-Planning/Proposal/`. Confirm any earlier departmental deadline with the graduate coordinator. Build the research and writing schedule against the work-day windows in `Calendar.md`. Component-Reference does not need an update.

### 2026-10-16 — feature: Stagger Column and Spine Column packers

- **Motivation:** Similar scrap lengths end on one plane, so a packed column splits into bands that only meet end to end.
- **Files:** `Packing/AxisLockPacker.cs`, `Packing/PackedOffcuts.cs`, `Packing/BinPackingCS_GH.cs`, `Packing/StaggerColumn_GH.cs`, `Packing/SpineColumn_GH.cs`, `Documentation/Component-Reference.md`, `Documentation/Column-Fill-2x2x8.md`
- **Before → after:** Longest-first locked packing put the longest remaining scrap at the lowest supported height, so equal lengths shared a top. **Stagger Column** (`StaggerCol`, GUID `6F2A9C14-8B37-4E51-A6D0-3C91F7E24B58`) still fills that lowest height, and there takes the longest scrap whose top misses every side neighbor by at least `St` (default 4). When none can, it takes the largest gap, then the longest. **Spine Column** (`SpineCol`, GUID `2D8E5B70-1A64-4C93-9F28-6E0B4A7D15C3`) stands `N` scraps on the floor first (default 2, clamped to 1–4), spread to opposite corners, then fills the rest longest-first. A spine should reach 3/4 of the column height. Shorter scraps are used when the pile has fewer, with a warning that lists those lengths. Both lock the longest side on Z, still refuse a piece that would bridge a hole, and output `POc`, `C`, and `Oc`. The item-to-Offcut solid loop moved into `PackedOffcuts`; Bin Packing’s own placement is unchanged.
- **Result / observation:** On a 6×2×80 row, longest-first placed 40 beside 40 beside 20. Stagger placed 40, 20, 40 and reported 0 side joints within 4. On an 8×2×96 row, three 24s and one 48: the 48 stands on the floor and its top is 24 past the neighbor. Spine `N = 1` places that 48 first and warns that 48 is short of 72. Spine `N = 2` puts the 48 at the origin and the next scrap at the opposite corner. Two equal 24s still pack, and the remark says the ends could not stagger. MSBuild Debug succeeded (only the pre-existing `CS0472` warnings). The Grasshopper viewport was not opened.
- **Follow-ups:** Reload Grasshopper. Wire the same CSV into PackBin, Stagger Column, and Spine Column. Component-Reference and the column-fill tweak table are updated.

### 2026-10-16 — docs: 250 varied parts and 250 lengths of 1.5×3.5 stock

- **Motivation:** Cut lists for CSV to Offcut: boards that stay at least 3″ wide and at most 3″ thick, plus a separate pile of dressed 2×4 (1.5″ × 3.5″) with a different length on every row.
- **Files:** `Documentation/TestData/parts_varied_250.csv`, `Documentation/TestData/stock_3.5x1.5_lengths_250.csv`
- **Before → after:** Those two files did not exist. Both use `index;x;y;z` in inches, no header, same layout as the other test CSVs. Parts: x is thickness (0.75″–3″), y is width (3″–11.75″), z is length (12″–93″); all 250 size triples are unique. Stock: every row is `1.5;3.5` (x = thickness, y = width, matching `stock_2x4_scraps.csv`) with a unique z from 8″ through 96″.
- **Result / observation:** Checked in Python: 250 part rows, none under 3″ wide, none over 3″ thick; 250 stock rows, 250 distinct lengths, longest is 96″.
- **Follow-ups:** Component-Reference does not need an update (test data only). Reload is not required; point CSV to Offcut at either path.

### 2026-10-13 — feature: Dowel Column repeats a rod along Z at a spacing

- **Motivation:** A tall board was getting one rod at the center of its patch and another from a different patch near the top. The same sideways center should be able to carry more rods at a chosen spacing.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Each kept rod was a single height. New input `S` (default `0`, appended after `Contacts` so existing wires stay put) adds rods at that center ± `S`, `2S`, and so on. A station is skipped when the hole does not fit or the centerline is closer than one hole diameter to a rod already kept. These repeats do not consume `N`. `0` adds none.
- **Result / observation:** Box checks passed. Three boards from Z = 0 to 72 with `S = 24` keep rods at 12, 36, and 60. `S = 35.8` leaves only the center rod; the stations fall inside the edge gap.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. On a tall column, set `S` and confirm extra rods share the sideways center of an existing rod.

### 2026-10-12 — feature: Dowel Column passes unjoined contacts to a smaller dowel

- **Motivation:** A diameter that does not fit a pair should hand that pair to another Dowel Column, the same way Contact Tenon hands skipped contacts to a smaller tenon.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Dowel Column had no contact input or skip output. Optional `C` takes Packed Contacts, or `SkC` from a previous Dowel Column. When `C` is wired, only those pairs are joined. Pairs this diameter does not join come out as `Sk` (planes, preview only) and `SkC`. Wire `SkC` to a second Dowel Column `C` with a smaller `Dia` and the same Offcuts. Vertical contacts are ignored.
- **Result / observation:** Box check passed. Two separate stacks with only the second pair supplied dowel that pair and leave the first stack alone.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. Wire Packed Contacts into the first Dowel Column `C`, then `SkC` into a second Dowel Column with a smaller `Dia` and the same offcuts.

### 2026-10-09 — fix: dowel clearance is a separate hole cutter

- **Motivation:** Dowel Column only builds cylinders. The solid difference was using those cylinders, so the hole matched the dowel and `Cl` never reached the cut.
- **Files:** `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Output `D` is the dowel at `Dia`, and that was the only solid. New output `H` is the same cylinder at `Dia + 2 * Cl`. The open-end test uses the hole radius, so the fatter cutter does not stick into a neighboring board.
- **Result / observation:** No box check; this is only the Grasshopper solids. A difference of `D` is still a tight hole.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. Wire `H` into the solid difference. Keep `D` as the pin.

### 2026-10-09 — fix: dowel stick-out only on an open end

- **Motivation:** A half-diameter stub past the last board was entering the next board through its narrow edge.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Both ends of every rod extended half a diameter past the outer faces. An end now extends only when that stub misses every other board. If the stub would enter another board, including through a narrow edge, that end stays flush with the face.
- **Result / observation:** Box check passed. A rod from X = 0 to 2 with a narrow-edge board starting at X = 2 keeps the X = 0 end extended and the X = 2 end flush.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. An open end should stick out by half a diameter. An end aimed at another board should stay flush.

### 2026-10-09 — fix: dowels stick out half a diameter past the end boards

- **Motivation:** The rods stopped flush with the outer faces, so the ends disappeared into the wood.
- **Files:** `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Cylinder and axis ran from the outer face of the first board to the outer face of the last. Each end now continues half a dowel diameter past those faces. Which boards a rod pierces is unchanged.
- **Result / observation:** Placement checks were not re-run; the extension is only on the built curve and cylinder.
- **Follow-ups:** Rebuild once Rhino releases the `.gha`. The ends should show past the first and last board.

### 2026-10-09 — fix: extra dowels attach every board the first lines miss

- **Motivation:** A dowel should run through as many boards as it can, and every board that can share one should end up on a rod.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** `N` stopped the list. Boards outside those lines stayed loose unless a short tie-in could reach a neighbor through its thickness. After the `N` lines, the line through the most still-loose boards is added, then the next, until no such line fits. A line that would hit a kept dowel is skipped. Tie-ins still catch a board that cannot share a full line.
- **Result / observation:** Box checks passed. `N = 1` on three separate pairs keeps the first pair, then adds a dowel through each of the other two, so all six boards are on a rod. A loose board that shares a thickness with a neighbor is attached by that shared line instead of a short tie. The wide board still gets no dowel across its width.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. Boards the first `N` lines miss should each land on another rod, the one through the most boards still loose.

### 2026-10-09 — fix: dowels stay a set distance off the board edge, and the top rod only steps to the next board

- **Motivation:** After the height nudge, the top rod left the top of the column, and the rods that remained sat flush with a board edge. The rod should stay one dowel diameter off every edge, and that distance should be an input. The top rod should only move far enough to enter one more board.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** A line moved to the height that pierced the most boards, which pulled the top rod down onto a lower edge. The hole only had to fit, so the cylinder could touch the board edge. New input `E` (default `1`) is the wood outside the dowel, in dowel diameters. The center stays `Dia / 2 + E × Dia` inside every board. A line now steps only to the nearest height that adds a board.
- **Result / observation:** Box checks passed. With `E = 0`, the high line still drops from Z = 18 to Z = 15.75. With `E = 1` and a 0.5 dowel it drops to Z = 15.25, one diameter of wood inside the next board. A 1 inch face holds a 0.5 dowel at `E = 0` and drops it at `E = 1`.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. New input is `E`, default `1`. A rod should remain near the top, one diameter below the next board's top, and the lower rods should sit off the edges.

### 2026-10-09 — fix: a high dowel drops just far enough to enter the next board

- **Motivation:** The top rod in the column sits a few inches above one more board. It should drop into that board and keep piercing the boards it already crosses. Moving it to the center of the whole overlap was the wrong distance.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Each line stayed at the center of its own patch, so a band above a slightly shorter board never entered that board. The half-area ranking from the previous entry was reverted; it would have sent the rod to the middle of the tall patch. A line now shifts to the nearest height that adds a board, and only when every board already on the line still contains the hole.
- **Result / observation:** Box checks passed. Two boards to Z = 20 and one to Z = 16: the line centered at Z = 18 moves to Z = 15.75 and picks up the shorter board. The line at the center of the full overlap stays at Z = 8.
- **Follow-ups:** Debug rebuild copied `SpruceBeetle.gha` to `bin/Debug/net48/`. Reload Grasshopper. The top dowel should drop a few inches into the next board; the lower dowels should stay.

### 2026-10-09 — fix: Dowel Column keeps the large shared overlap instead of a thin band above it

- **Motivation:** The rod was landing above the overlap of the stacked parts. A thin band there threaded more pieces, so it outranked the tall patch the parts actually share.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Lines were ordered by piece count. The center of a thin band above the stack won when that band included extra scraps. The largest shared patch now wins when the other patch is less than half its area and sits in the same cross-section. A tie-in into that thin band is skipped too. The rod is the center of the large patch.
- **Result / observation:** Box checks passed, including a stack whose thin top band threads 6 pieces and whose tall overlap threads 4. The kept dowel is at the center of the tall overlap (Z = 8), and nothing is left in the band above it.
- **Follow-ups:** Close Rhino and rebuild so the copy lands in `bin/`. On the column, the dowel above the orange overlap should move to the center of that overlap.

### 2026-10-09 — fix: a tie-in dowel no longer bores across a board's width

- **Motivation:** Column dowels are drilled through the wide face. A leftover piece was still allowed to enter an already-doweled board on the narrow edge and run the full width, so a wide board got a hole from short edge to short edge.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** After the ranked lines, a loose piece could tie into a pinned neighbor along that neighbor's middle dimension and stop at the far side. A 1×4×8 stud was bored through the 4″ side. A wide board was bored through its width. The pinned piece now has to be thin on the same axis as the loose piece. The hole in it is the thickness, and a wide board on the other axis is left out.
- **Result / observation:** Box checks passed. The old 4″ edge tie is gone. A loose 1″ piece against the overhang of a pinned 1″ piece gets a 1″ tie. An 18″-wide board beside them is not on any dowel. Debug compile succeeded (only the pre-existing `CS0472` warnings). Copy to `bin/` was blocked because Rhino 8 (PID 42916) holds `SpruceBeetle.gha`. The built assembly is in `obj/Debug/net48/`.
- **Follow-ups:** Close Rhino and rebuild so the copy lands in `bin/`. On the column, the long rod through the wide board's short edge should disappear.

### 2026-10-08 — fix: bake skips joint and dowel axis lines; dowels run both ways and can stop on a short side

- **Motivation:** Baking a joint was writing the drive line into the document along with the solids. On the column, every kept dowel was the same direction and ran the full chain, so a side stack with no dowel of its own stayed loose.
- **Files:** `Packing/ContactTenon_GH.cs`, `Packing/ContactSpline_GH.cs`, `Packing/OutsideKey_GH.cs`, `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`, `Documentation/Packing-Joints.md`
- **Before → after:** Component Bake skipped planes and still baked `Dir` on Contact Spline and Outside Key, and `Ln` on Dowel Column. Those lines and curves are preview only now. Contact Tenon has no axis curve; its bake skips lines too, so a later curve output would not land in the document. Dowel count `N` is spent across both horizontal axes: the best line, then the best line on the other axis, and so on. After that, a piece with no dowel gets a shorter rod through its wide face that stops at the far short side of the first already-doweled piece it meets, and does not continue through the rest of the column.
- **Result / observation:** Box checks outside Grasshopper: the earlier cases still pass. `N = 2` on an X run of 3 and a Y run of 2 keeps one dowel each way. A loose piece against the short side of a pinned pair gets one extra dowel from the outer face of the loose piece to the far short side of the pinned piece, and a further piece beyond that short side is not included. Debug compile succeeded (only the pre-existing `CS0472` warnings). Copy to `bin/` was blocked because Rhino 8 (PID 29124) holds `SpruceBeetle.gha`. The built assembly is in `obj/Debug/net48/`.
- **Follow-ups:** Close Rhino and rebuild so the copy lands in `bin/`. Bake Contact Spline, Outside Key, and Dowel Column: solids should appear, axis lines should not. On the column, the undoweled side should grow a dowel that stops on the short side of a piece that already has one.

### 2026-10-08 — fix: Dowel Column does not add a clearance slider

- **Motivation:** Clearance stays an input, but the canvas should not grow a slider every time Dowel Column is placed.
- **Files:** `Packing/ColumnDowels_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** `BeforeSolveInstance` called `ClearanceSlider.Ensure`, which dropped a `0.001`–`0.01` slider onto an unwired `Cl` pin. That call is gone. `Cl` still defaults to `0.005`, and a negative value is still raised to 0. A slider already wired on a canvas stays until it is deleted.
- **Result / observation:** Other joint components still auto-add their clearance sliders. This change is only Dowel Column. Debug compile succeeded (only the pre-existing `CS0472` warnings). Copy to `bin/` was blocked because Rhino 8 (PID 29124) holds `SpruceBeetle.gha`. The built assembly is in `obj/Debug/net48/`.
- **Follow-ups:** Close Rhino and rebuild so the copy lands in `bin/`. Delete any clearance slider already connected to Dowel Column if the pin should sit at the default.

### 2026-10-08 — feature: Dowel Column ranks horizontal dowels through a packed stack

- **Motivation:** The column is packed first. Dowels are then cylindrical rods perpendicular to world Z, plunged through the widest face so a 3-axis router can drill them with that face on the bed. The earlier full-height vertical placer is not the working path.
- **Files:** `Packing/ColumnDowels.cs`, `Packing/ColumnDowels_GH.cs`, `Packing/DowelColumn_GH.cs`, `Documentation/Component-Reference.md`, `Documentation/Packing-Joints.md`
- **Before → after:** **Dowel Column** (`DowelCol`, GUID `C4A91E72-6B38-4F05-9D14-2E7B8A0C5F61`) placed stock onto full-height vertical rods and ignored an existing pack. That component is now hidden and retitled **Legacy Dowel Placer** (`DowelPlace`); its GUID is unchanged. The packing tab's **Dowel Column** is a new component (GUID `E8C4B1A6-3D72-4F58-9A14-7B6E0C5D2F93`, Find Intersections icon). Inputs: packed `Oc`, count `N` (default 4), diameter `Dia` (default 0.5), clearance `Cl` (default 0.005, same slider as Contact Tenon). A dowel axis is X or Y only, and only when that axis is normal to the widest face. Pieces do not have to touch; the cylinder includes empty spans and ends on the outer faces. The hole used for fit and spacing is `Dia + 2 * Cl`. The preview cylinder is `Dia`. Lines are ranked by how many pieces they pierce. `N` keeps that many, one per footprint, and skips a lower line whose hole would come closer than one hole-diameter to a kept hole. Outputs are cylinders, axes, scores, and a tree of packed indices. It does not cut the offcuts.
- **Result / observation:** Box checks outside Grasshopper passed: three boards stacked on their thickness give one horizontal dowel of score 3; a gap between the second and third stays on that rod and the span includes the air; the same boards stacked flat on Z give no dowel; a hole larger than the face, including `Dia + 2 * Cl`, is dropped; two separate stacks with `N = 1` return one line; two pieces whose thicknesses point different ways do not share a dowel; a stud touched on the narrow edge gets none, and the same stud touched on the 3.5 × 20 face gets one dowel through the 1.5 thickness; four pieces on one footprint are one line of score 4; a pair that overhangs that footprint is a second, lower-ranked line; an X dowel and a Y dowel closer than one hole-diameter keep only the higher line. MSBuild Debug succeeded (only the pre-existing `CS0472` warnings). `.gha` wrote to `bin/Debug/net48/SpruceBeetle.gha`. The Grasshopper viewport was not opened.
- **Follow-ups:** Reload Grasshopper. Wire Bin Packing `Oc` into Dowel Column on a Longest Z column and confirm the cylinders are horizontal through the wide faces. Component-Reference is updated. Cutting the holes into the offcuts is a later pass.

### 2026-10-05 — fix: locked packing no longer bridges holes

- **Motivation:** Longest Z / Shortest Z kept a single vertical side, but EB-AFIT still packed in flat courses. A board could sit across a shorter neighbor and leave a shelf of air underneath. The ragged top of each stack is a separate issue and is left as-is.
- **Files:** `Packing/AxisLockPacker.cs`, `Packing/BinPackingCS_GH.cs`, `Packing/EB_AFIT_AxisLock.cs` (removed), `Documentation/Component-Reference.md`, `Documentation/Column-Fill-2x2x8.md`
- **Before → after:** Locked modes called the filtered EB-AFIT copy. They now place each piece at the lowest plan position where its whole bottom touches the floor or the tops of pieces already there. A piece that would have to bridge a hole is omitted. `Unlimited` still uses the NuGet packer. On a 24×24×96 box, shelf air under packed boards (not the open top) went to 0: `stock_short_scraps.csv` Longest Z stayed at 100 pieces and the column height dropped from 39″ to 20″; `stock_column_in.csv` Longest Z went from 21 pieces to 26; `stock_2x4_scraps.csv` Longest Z was already solid (100 pieces) and stayed there. Shortest Z on mixed sections omits more pieces instead of bridging (`stock_short_scraps.csv` 100→88, `stock_column_in.csv` 33→16).
- **Result / observation:** The shelves were a layer-packer artifact. Refusing a placement unless the footprint is fully supported removes them. Uneven stack tops remain, because a short board beside a long one is open above.
- **Follow-ups:** Close Rhino and rebuild. This Debug compile succeeded, but `bin/Debug/net48/SpruceBeetle.gha` was locked by Rhino 8, so the running plugin does not have the tighter placement yet. Then re-pack the column in Longest Z. Component-Reference is updated.

### 2026-10-02 — feature: Dowel Column places pieces on a chosen number of vertical dowels

- **Motivation:** The column box should be a boundary. A chosen number of vertical dowels is what each piece has to hit, so placement can follow a dowel line instead of filling the box with EB-AFIT.
- **Files:** `Packing/DowelColumn.cs`, `Packing/DowelColumn_GH.cs`, `Documentation/Component-Reference.md`
- **Before → after:** Packing only filled a box with EB-AFIT and never looked at a line. New component **Dowel Column** (`DowelCol`, GUID `C4A91E72-6B38-4F05-9D14-2E7B8A0C5F61`, PackBin icon). Inputs: offcuts, box, dowel count `N` (default 3), optional points, lap `L` (default 1). `N = 1` puts one dowel at the section center. `N ≥ 2` puts dowels on a regular polygon at 75% of the inscribed radius, first vertex toward −Y. Points inside the section replace that layout; `N` above 32 is capped. Each piece must contain `min(2, N)` dowels. Solids stay inside the supplied box. The six axis assignments are tried; the larger footprint wins when several poses sit at the same height. Pieces that share a dowel and overlap in plan overlap in Z by the lap (that band is shared volume). Pieces that only meet on a face may sit at the same height. A piece that cannot cover the dowels is unused.
- **Result / observation:** Checked the placer outside Grasshopper. In a 24×24×96 column with lap 1: three 10×10×20 blocks on one center dowel all placed, lying 10″ tall at Z = 0, 9, 18. Two 10×10×50 blocks on that dowel: one placed, because 50+50−1 = 99″ exceeds 96″. Three 16×3.5×8 studs on the 3-dowel polygon placed and lapped by 1″; the second stud reached the third dowel; a 2×2×8 did not span a pair. A 30×10×10 on one dowel stood with the 30″ side on Z, because 30″ does not fit in the 24″ plan. MSBuild Debug succeeded (only the pre-existing `CS0472` warnings). `.gha` wrote to `bin/Debug/net48/SpruceBeetle.gha`. The Grasshopper viewport was not opened.
- **Follow-ups:** Reload Grasshopper and run `stock_2x4_scraps.csv` with `N = 1` and `N = 3` in a 24×24×96 box. Component-Reference is updated.

### 2026-10-02 — feature: orientation lock on Bin Packing

- **Motivation:** Column fills were mixing upright sticks and flat boards in one pack. Both layouts are useful; they should not share a column unless the user asks for free rotation.
- **Files:** `Packing/BinPackingCS_GH.cs`, `Packing/EB_AFIT_AxisLock.cs`, `Documentation/Component-Reference.md`, `Documentation/Column-Fill-2x2x8.md`
- **Before → after:** PackBin had no rotation control. EB-AFIT tried all 6 item orientations and all 6 container orientations. New input `Or`: `Unlimited` (default, same NuGet packer), `Longest Z` (longest side on world Z), `Shortest Z` (thickness on world Z). The other two sides may still swap in plan. Pieces that do not fit the locked pose are omitted. On a 24×24×96 column a stud longer than 24″ cannot lie flat, so `Shortest Z` skips it.
- **Result / observation:** The NuGet class has no rotation flag and its loops are private, so the locked modes are a local MIT copy of EB-AFIT (`EB_AFIT_AxisLock`) limited to container variants 1–2. `Unlimited` still calls `CromulentBisgetti.ContainerPacking` 1.0.0. A checked pack of 1.5×3.5×16, 1.5×3.5×48, and 10×10×4 into 24×24×96 put the locked side on library height (world Z) for both locks, and left the 48″ stick unpacked under `Shortest Z`.
- **Follow-ups:** Close Rhino and rebuild. The Debug compile succeeded, but `bin/Debug/net48/SpruceBeetle.gha` was locked by Rhino 8 so the running plugin does not have `Or` yet. Then pack a column with each value and confirm the viewport. Component-Reference is updated.

### 2026-10-01 — experiment: drop scraps shorter than 8 inches

- **Motivation:** Pieces under 8″ are hard to hold on the table, so the scrap piles should only include stock that can be fixtured.
- **Files:** `Documentation/TestData/stock_2x4_scraps.csv`, `Documentation/TestData/stock_short_scraps.csv`
- **Before → after:** `stock_2x4_scraps.csv` started at 4″ (nine pieces from 4″ to 7.5″). Those lengths are now 8″, 10″, 12″, 14.5″, 16″, 18″, 24″, 36″, and 48″; the file is still 100 dressed `1.5 × 3.5` sticks, shortest 8″, longest 92″. `stock_short_scraps.csv` started at 2″. Eighteen studs under 8″ were replaced with lengths from 8″ to 19.5″, and seven non-stud lengths under 8″ were raised into that same band (sections unchanged). Both files still have 100 rows. Short-file lengths stay under 20″.
- **Result / observation:** Minimum length in both scrap files is 8″. An 8″ piece is kept; only lengths below 8″ were removed.
- **Follow-ups:** Reload the CSV in Grasshopper before the next pack. Component-Reference does not need an update (test data only).

### 2026-09-30 — experiment: short scrap pile under 20 inches

- **Motivation:** Column-fill tests also need a bin of short offcuts, mostly stud stock, with a minority of other thin sections, instead of only the longer 2×4 leftovers.
- **Files:** `Documentation/TestData/stock_short_scraps.csv`
- **Before → after:** No short mixed-section scrap file → 100 rows, `index;x;y;z` in inches. Rows 1–75 are dressed studs `1.5 × 3.5`, lengths 2″–19.5″ (shortest first), including repeated 6″, 8″, 12″, 14.5″, 16″, and 18″ cuts. Rows 76–100 are other sections with thickness 0.75″–2″ (1× boards, 2×2 through 2×12, a few 1″ and 1.75″, and three rough pieces at 2″ thick). Every length is under 20″.
- **Result / observation:** Stud rows stay the dressed 1½″ × 3½″ section. The other rows keep thickness in `x` at 2″ or below and put the wider face in `y`. Nothing in this file is a full stud or a piece 20″ or longer.
- **Follow-ups:** Pack `stock_short_scraps.csv` into the 24×24×96 column. Component-Reference does not need an update (test data only).

### 2026-09-30 — experiment: 100 dressed 2×4 stud scraps as packing stock

- **Motivation:** Column-fill tests need a scrap pile whose cross-section matches real stud stock, so packing uses the lumber you can actually buy rather than nominal names or the earlier mixed-section files.
- **Files:** `Documentation/TestData/stock_2x4_scraps.csv`
- **Before → after:** No 2×4-specific stock file → 100 rows, `index;x;y;z` in inches, every piece `1.5 × 3.5` (dressed size) with lengths from 4″ to 92″ (leftovers from a 96″ stud, including repeated 14.5″ and 22.5″ blocking). Sorted shortest to longest. No full 96″ sticks.
- **Result / observation:** Nominal 2×4 is 2″ × 4″; surfaced dry studs are 1½″ × 3½″, and an 8 ft stud is 96″ long (length is not dressed down). The CSV uses the dressed section so the box matches physical stock. All pieces fit a 24″ × 24″ × 96″ column on the length axis.
- **Follow-ups:** Pack `stock_2x4_scraps.csv` into the 24×24×96 column. Component-Reference does not need an update (test data only).

### 2026-09-25 — feature: Clearance slider on every joint cutter

- **Motivation:** Loose keys were cut to the same size as the pocket, so a key had no fitting gap. Shop clearance only needs a few thousandths of an inch.
- **Files:** `Base/ClearanceSlider.cs`; `Base/Joint.cs`; `Packing/ContactTenon_GH.cs`; `Packing/ContactSpline_GH.cs`; `Packing/OutsideKey_GH.cs`; `Alignment/TenonJoints_GH.cs`; `Alignment/SplineJoints_GH.cs`; `Alignment/IntersectionJoints_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Packing-Joints.md`; this log.
- **Before → after:** Joint components had no clearance pin. Each now has `Cl` at the end of its inputs (existing wires stay put). If `Cl` is unwired, a number slider is added with init code `0.001<0.005<0.01` (default `0.005`). `J` stays the key size. The boolean cutter is larger by `Cl` on each closed side. Centered tenons and contact splines also add `Cl` at each end of the depth. Outside keys add `Cl` inward only. Intersection laps offset the cutter solid by `Cl`.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). Copy to `bin/` blocked — Rhino 8 (PID 37704) holds the `.gha`. Built assembly is in `obj/Debug/net48/`. Viewport check still needs a Rhino reload. A `0.005` slider makes a `1` key cut a `1.01` pocket.
- **Follow-ups:** Close Rhino and reload. Confirm the slider range is `0.001` to `0.01` and that `J` is smaller than the notch.

### 2026-09-25 — feature: Outside Key cuts face keys on the packed column skin

- **Motivation:** Contact Spline opens a channel along the mating face and takes the first clear edge, usually world +Z. The shop lock is a pocket on the outer vertical face, overlapping the seam, inserted after the stack is up.
- **Files:** `Packing/PackedNeighbors.cs`; `Packing/OutsideKey_GH.cs`; `Base/Joint.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; `Documentation/README.md`; `Documentation/Column-Fill-2x2x8.md`; this log.
- **Before → after:** Packing cutters were Contact Tenon (blind) and Contact Spline (edge-open along the contact). New **Outside Key** (`OutsideKey`, GUID `9B4E7D12-…`) takes packed `Oc` + contacts and cuts a rectangular (or custom) pocket into ±X/±Y of the packed AABB where both members share that face. `JT` value list is `rectangular` / `custom key`. `J` is flush with the face; `Dir` points inward. Stepped and interior seams skip. Contact Tenon and Contact Spline are unchanged.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). Copy to `bin/` blocked — Rhino 8 (PID 30752) holds the `.gha`. Built assembly is in `obj/Debug/net48/`. Viewport proof (keys on flush cheeks, skip on 43/58 step, skip on lid) still needs a Rhino reload.
- **Follow-ups:** Close Rhino and reload. Wire Packed Contacts (All, or Z plus XY) into Outside Key. Confirm no keys on the top face or on stepped seams.

### 2026-09-23 — fix: Contact Spline key fills the slot

- **Motivation:** Edge-open keys were coming out `JX` long (1.25 in the column test) while the cut runs from the open edge to the closed stop. The viewport showed a short solid and a drive line for the rest of the joint.
- **Files:** `Packing/ContactSpline_GH.cs`; `Packing/PackedNeighbors.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** `J` was a `JX` box against the closed stop. Now `J` spans the slot: open edge to the stop (`run − D`). The cutter still overruns the mouth by `0.01`; the key stops flush with the edge. `JX` stays on the component so `JY` / `Dep` / `R` / `TC` wires do not shift, and the value is ignored. The mouth probe is the key length, not `JX`, so a mouth blocked for the full key is skipped.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). `.gha` wrote to `bin/Debug/net48/`. A contact that fit a 1.25 key may now skip if there is not a clear path as long as the slot outside the mouth. Viewport check still needs a Rhino reload.
- **Follow-ups:** Close Rhino and reload. Confirm `J` matches the cut from mouth to stop. If dense XY stitches skip, the probe length is the reason.

### 2026-09-23 — fix: Contact planes stay in the viewport and are not baked

- **Motivation:** Packed Contacts, Select Contacts, Contact Tenon, and Contact Spline draw contact planes that are useful in the viewport. Baking the component was also baking those planes.
- **Files:** `Packing/PackedContacts_GH.cs`; `Packing/SelectContacts_GH.cs`; `Packing/ContactTenon_GH.cs`; `Packing/ContactSpline_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** Component Bake wrote every bakeable output, including plane parameters (`P` and `Sk`). Bake now skips `Param_Plane`. Preview is unchanged. Overlap rectangles (`R` on Packed Contacts) still bake.
- **Result / observation:** Compiles with the key-length change (MSBuild Debug; only pre-existing `CS0472`). `.gha` wrote to `bin/Debug/net48/`. Bake behavior still needs a Rhino check.
- **Follow-ups:** Bake a Contact Spline and a Packed Contacts component. Planes should stay out of the document; joints, offcuts, and overlap rectangles should still bake.

### 2026-09-23 — fix: Contact Spline mouth is square to the edge

- **Motivation:** Edge-open spline has to accept a rectangular key. Filleting every cutter corner rounded the mouth where it breaks the member edge.
- **Files:** `Packing/ContactSpline_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** `CreateFilletCornersCurve` on the full slot rectangle → profile fillets only the two closed-stop corners; the mouth stays 90 degrees. `R` still mill-rounds the inside stop.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). Copy to `bin/` blocked — Rhino 8 (PID 2088) holds the `.gha`. Built assembly is in `obj/Debug/net48/`. Viewport check after reload: the opening on the face should be a rectangular notch, not a bullnose.
- **Follow-ups:** Close Rhino and reload. Check a cut XY stitch against the previous curved mouth.

### 2026-09-23 — feature: Contact Spline cuts edge-open keys after the column is stacked

- **Motivation:** Two perpendicular captured tenons on one stick cannot be closed in one move (each joint needs the other to be absent or already finished). An edge-open spline lets both scraps sit in their packed pose, then a loose key slides in through a free edge.
- **Files:** `Packing/PackedNeighbors.cs`; `Packing/ContactSpline_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; `Documentation/README.md`; this log.
- **Before → after:** Packing cutters were Contact Tenon only (blind pocket, inset `D` on all sides). New **Contact Spline** (`ContactSpline`, GUID `A8D31C47-…`) takes the same `Oc` + `PackedContact` list and cuts a rectangular channel that breaks one unblocked overlap edge. Mouth order is world `+Z` on vertical contacts, then long side, then short side. `J` is the `JX` key against the closed stop; `Dir` is mouth toward stop. Contact Tenon is unchanged.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). `.gha` wrote to `bin/Debug/net48/` this build. Viewport proof (open mouth, `Dir` arrow, skip on a buried bed) still needs a Rhino reload. Typical split: Tenon on `Z`, Spline on `XY`. Buried mouths (Z bed boxed in by a course) skip; those contacts stay on Contact Tenon.
- **Follow-ups:** Close Rhino and reload. Preview `Dir` on an XY stitch. Confirm a buried bed goes to `SkC`. Component-Reference packing section includes Contact Spline.

### 2026-09-19 — feature: Contact Tenon skips undersized faces (D edge meat) and outputs SkC

- **Motivation:** Column screenshots showed a pocket opening to a vertical edge on a thin bed. Centering was correct; `JX`/`JY` were allowed to fill the overlap flush, so the boolean chewed the rim. Need a mill inset, a way to see skips, and a way to retry those contacts with a smaller tenon.
- **Files:** `Packing/PackedNeighbors.cs`; `Packing/ContactTenon_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** Skip test was `JX×TC ≤ overlap long` and `JY ≤ overlap short` (flush allowed). Now the overlap is inset by **`D` on all sides** (`usable = overlap − 2D`). New output **Skipped Contacts `SkC`** (same GUID; `Sk` planes unchanged at index 3). `SkC` is the skipped `PackedContact` list so a second Contact Tenon can cut them with a smaller `JX`/`JY`. Second pass must take the first pass `Oc` (already cut), not the original pack list.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). Copy to `bin/` blocked — Rhino 8 (PID 28736) holds the `.gha`. A `D = 0.375`, `JX = 1.338` tenon now needs an overlap of at least `1.338 + 0.75` on the long side; the thin shoulder in the screenshot should skip.
- **Follow-ups:** Close Rhino and rebuild. Preview `Sk` to see skip planes. Wire `SkC` → second Contact Tenon `C` if those faces should still get a smaller joint.

### 2026-09-19 — feature: Alignment Tenon Joints uses Tool Diameter like Contact Tenon

- **Motivation:** Contact Tenon is driven by bit diameter. Alignment Tenon still used `R` as the mill input, and the "Nice Size Tenon" slider labeled Tool Radius was already set to `0.25` (a ¼″ bit diameter, not a fillet). Same mill language on both cutters.
- **Files:** `Alignment/TenonJoints_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Packing-Joints.md`; this log.
- **Before → after:** Pin 1 **Tool Radius `R`** (default `0.005`, used as fillet) → **Tool Diameter `D`** (default `0.01` = twice the old radius, so unwired fillet stays `0.005`). Existing wires on pin 1 keep their number and now mean diameter; fillet is `D / 2`. `JX` / `JY` raised to `D` (warns). New optional `R` after `CS` for a larger fillet; unwired or smaller than `D / 2` uses `D / 2` with no warning. `JZ`, `JT`, `TC`, `CS` indices unchanged. GUID unchanged. `ApplyPinNames` retitles pin 1 on old canvases.
- **Result / observation:** A slider of `0.25` on the old R pin becomes a ¼″ bit with `0.125` corners instead of a 0.25″ fillet. Spline Joints still uses `R` as fillet (not changed).
- **Follow-ups:** Close Rhino and rebuild. Relabel the Nice Size Tenon slider from Tool Radius to Tool Diameter. Optional: same `D` treatment on Spline Joints.

### 2026-09-19 — fix: Contact Tenon does not warn when raising R to D/2

- **Motivation:** Unwired `R` defaults to `0.125`. With `D = 0.375` the component correctly used `0.1875` but painted the box orange, which read as a failed solve even though 63 contacts cut.
- **Files:** `Packing/ContactTenon_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** Floor `R` to `D / 2` still happens; the runtime warning is gone. `JX` / `JY` raised to `D` still warn.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472`). Copy to `bin/` blocked — Rhino 8 (PID 25928) holds the `.gha`. Built assembly is in `obj/Debug/net48/`.
- **Follow-ups:** Close Rhino and rebuild. Unwired `R` with `D = 0.375` should stay grey except for the cut-count remark.

### 2026-09-19 — feature: Contact Tenon takes Tool Diameter as a mill constraint

- **Motivation:** Shops talk in bit diameter, and the earlier `W` pin ("Width Factor") read like a tenon width but was actually a multiplier (`pocket = W × D`). Confirmed this session that the confusion was the pin name, not the geometry. Wanted the bit size back as an explicit constraint without it silently setting the joint size again.
- **Files:** `Packing/ContactTenon_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** Inputs were `Oc`, `C`, `JX`, `JY`, `Dep`, `R`, `JT`, `TC`, `CS`. Added **Tool Diameter `D`** (default `0.25`) at index 2, so `JX` shifts to 3 and `CS` to 9. `D` is a **floor only**: `JX` and `JY` are raised to `D`, `R` is raised to `D / 2` (the tightest inside corner the bit can cut), each with a runtime warning naming the new value. `R` is still capped below `min(JX, JY) / 2`, which wins over the floor when a tenon is exactly `D` wide. `Dep` is unchanged (free value, still clamped to `thinner / 3` so a tenon cannot punch through). GUID unchanged.
- **Result / observation:** Compiles (MSBuild Debug; only the pre-existing `CS0472` pair). Copy to `bin/` blocked — Rhino 8 (PID 20036) holds the `.gha`; the built assembly is in `obj/Debug/net48/`. Rejected the literal reading "radius of the tool diameter or larger" (floor `D`) in favor of `D / 2`, since a `D` bit physically cuts a `D / 2` corner; user confirmed. Also rejected collapsing `JX` / `JY` into one square Width — user wants long narrow keys as well as square pegs.
- **Follow-ups:** Close Rhino, rebuild so the copy lands in `bin/`, then re-wire Contact Tenon (pins shifted by one from `JX` onward) and run the column test.

### 2026-09-19 — docs: packing nicknames, icons, and catalog sync

- **Motivation:** Packing tab names and the user catalog still described the adapter path (Packed Stacks, Contact Joints / `PackJoints`, `PackBinC#`) after Contact Tenon shipped.
- **Files:** `Packing/BinPackingCS_GH.cs`; `Packing/SelectContacts_GH.cs`; `Packing/PackedContacts_GH.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; `Documentation/README.md`; this log.
- **Before → after:** Nickname `PackBinC#` → **PackBin**; `PickJoints` → **PickContacts** (`ApplyDisplayNames` retitles existing boxes). Packed Contacts icon Intersection Joints → Find Intersections. Contact Tenon icon Tenon Joints. Component-Reference packing section now lists `Oc`, Packed Contacts, Select Contacts, and Contact Tenon. Column-Fill points joints at that path. Select Contacts still uses the Unification icon (cosmetic debt).
- **Result / observation:** GUIDs unchanged. Label Offcut Numbers and Used Offcuts stay on Create.
- **Follow-ups:** Close Rhino so existing boxes pick up the new nicknames.

### 2026-09-19 — feature: Contact Tenon full parity with Alignment Tenon knobs

- **Motivation:** Packed-column joints need matching pockets on both members at real face contacts, with the same size / type / count controls as Alignment Tenon, without feeding a contact graph into a chain cutter.
- **Files:** `Packing/ContactTenon_GH.cs` (was `Packing/ContactJoints_GH.cs`); `Packing/PackedNeighbors.cs`; `Documentation/Packing-Joints.md`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** Contact Joints (`PackJoints`) cut one square `W×D` pocket per contact using `CenterOnOverlap`. **Contact Tenon** (`ContactTenon`, GUID `7C2F5B18-…` unchanged) takes `JX`/`JY`/`Dep`/`R`/`JT`/`TC`/`CS`, types tenon / cross / custom (auto value list), and cuts the same solid from both members. `OrientOnOverlap` places the frame at the overlap-rectangle center with X along the longer in-plane side. Skip if `JX×TC` exceeds the long side or `JY` exceeds the short side. Depth is `min(Dep, thinner/3)`, centered. `J` is the tenon body; `JV` is per-solid volume. `D`/`W` pins are gone — re-wire old canvases. `ApplyDisplayNames` retitles Contact Joints boxes.
- **Result / observation:** Compiles (MSBuild Debug; only pre-existing `CS0472` in DeconstructOffcut). `.gha` wrote to `bin/Debug/net48/`. Not yet re-tested in Grasshopper; column cut/skipped counts still unknown for the new knobs (defaults `JX=JY=1`, `Dep=0.5`).
- **Follow-ups:** Close Rhino, reload. Re-run `stock_column_in.csv` pack → Packed Contacts → Select Contacts → Contact Tenon and record cut/skipped counts in Packing-Joints.md.

### 2026-09-19 — experiment: delete Packed Stacks (adapter into Alignment Tenon failed)

- **Motivation:** Packed Stacks existed only to graft Z-groups into Alignment Tenon. Contact Tenon now cuts Z beds and XY stitches from Packed Contacts, so the adapter has no remaining joint use case. Keeping it would keep a known-wrong path on the ribbon.
- **Files:** deleted `Packing/PackedStacks_GH.cs`; `Packing/PackedNeighbors.cs` (`ZStacks` / `ZContact` removed); `Packing/BinPackingCS_GH.cs` (`Oc` description); `Documentation/Packing-Joints.md`; this log.
- **Before → after:** Spec said keep Packed Stacks as a parallel Z-only path. Deleted. Union-find stacks were not linear chains (a bridging piece grouped side-by-side neighbors), and Tenon centered each cut on that piece's own `FirstPlane`/`SecondPlane` (packing sets those at the piece bbox center, not the shared overlap). Result on packed offcuts: mating pockets offset, overlapping tenons, and joints where nothing touched. Canvases that still contain Packed Stacks (GUID `8F3A6C21-…`) show a missing-component placeholder.
- **Result / observation:** The 2026-09-02 / 2026-09-08 “keep both paths” decision is reversed. Alignment Tenon is unchanged and remains the curve-chain cutter.
- **Follow-ups:** Remove leftover Packed Stacks boxes from `Initial_Tests.gh` when that file is next opened.


### 2026-09-19 — fix: drop Select Contacts Seams and Connected

- **Motivation:** T-junction placement is gone (overlap-center pockets). Seams was the leftover filter for those junctions and already kept 88 of 88 on the column test. Connected only existed to prefer those “seams” then stop at a spanning set — no separate thesis use once All / Z / XY remain.
- **Files:** `Packing/SelectContacts_GH.cs`; `Packing/PackedNeighbors.cs`; `Documentation/Packing-Joints.md`; this log.
- **Before → after:** Modes All / Z / XY / Seams / Connected → **All / Z / XY**. Deleted `SharesSeam`, `SelectSeams`, `SelectConnected`, `Rank`, `BoxesOverlap`. Pins `N` (piece count) and `T` (seam gap) removed; inputs are `C` then `M`. GUID unchanged. Auto value list is rewritten to the three modes on solve. A leftover `Seams` or `Connected` string warns and behaves as All.
- **Result / observation:** Not yet re-tested in Grasshopper. Existing PickJoints boxes may need `M` re-wired if Grasshopper shifted the Mode pin from index 2 to 1.
- **Follow-ups:** Close Rhino and rebuild. Confirm the value list shows All / Z / XY. Use All for every pocket, Z for beds, XY for side stitches.

### 2026-09-19 — feature: Contact Joints pockets centered on the shared overlap rectangle; T-junction placement removed

- **Motivation:** Contact Joints (packed `Oc` → Packed Contacts → Select Contacts → cut) skipped 65 of 88 contacts on the column test because the pocket had to sit inset `D` from a detected third-piece edge. Decision this session: place each pocket at the **center of the smallest shared contact surface** — the overlap rectangle where the two touching faces intersect — and drop the T-junction / seam logic as too complicated for the thesis scope.
- **Files:** `Packing/PackedNeighbors.cs`; `Packing/ContactJoints_GH.cs`; `Documentation/Packing-Joints.md`; this log.
- **Before → after:** `PackedNeighbors.OffsetTowardSeam` (plus private `EdgeSeams`, `TryPlaceOnEdge`, `TouchesX`, `TouchesY`, ~130 lines) deleted. New `CenterOnOverlap(contact, width, out plane, out canCut)` returns the overlap-rectangle center plane along the contact axis and `canCut = overlap ≥ pocket width in both in-plane directions`. Contact Joints calls it instead; `D` no longer acts as an inset, only width / depth cap / fillet. Component, `D`, and `Sk` descriptions updated. GUID, inputs, and outputs unchanged. The center plane equals Packed Contacts' `P` output for that contact. Select Contacts **Seams** mode and Connected's seam-first ranking are untouched (still the known 88/88 bug).
- **Result / observation:** Compiles (MSBuild, only pre-existing warnings); copy to `bin/` blocked by Rhino 8 holding the `.gha`. Not yet re-tested in Grasshopper.
- **Follow-ups:** Close Rhino, rebuild, re-run the column test and record cut/skipped counts in Packing-Joints.md (expect far fewer skips; remaining skips = overlap narrower than `W × D` or boolean fail). Decide whether Select Contacts Seams / Connected should also lose the T-junction logic. Component-Reference still does not document Contact Joints.

### 2026-09-19 — fix: Used Offcuts title sticks on existing canvases

- **Motivation:** Shop pick list was still reading as **Used Indices** / `UsedI` on placed components. “Index” is the Offcut field name, not how scraps are talked about.
- **Files:** `Create/UsedOffcuts_GH.cs` (was `Create/UsedIndices_GH.cs`); `Documentation/Component-Reference.md`; this log.
- **Before → after:** Constructor already said Used Offcuts, but Grasshopper restores the serialized name from the `.gh` file. After Read / AddedToDocument the title is forced to **Used Offcuts** (`UsedOc`). Class/file renamed; GUID unchanged. Pins `U`/`Un` still output scrap numbers. Search “Used Indices” will not find a second component.
- **Result / observation:** N/A until Rhino is restarted with the new `.gha`.
- **Follow-ups:** Close Rhino and rebuild. Existing Used Indices boxes should retitle without re-wiring.

### 2026-09-14 — fix: Label Offcut Numbers prefers exposed (non-contact) faces

- **Motivation:** Packed-column numbers were only readable on +X/+Y. Equal-area opposite faces always tied to the larger X then Y, so the −X/−Y half of the stack was engraved on inner contact faces.
- **Files:** `Create/LabelOffcutNumbers_GH.cs`; `Packing/PackedNeighbors.cs`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; this log.
- **Before → after:** Largest vertical face, +X/+Y tie-break → prefer an uncovered vertical patch (AABB neighbor overlap, gap `0.01"`), else an exposed top, else any vertical face if the piece is fully buried. Partial covers place the number on the largest empty rectangle of that face. Failed faces fall through to the next candidate.
- **Result / observation:** Explains the “labels only on positive X,Y” screenshot: not missing Index values, hidden interior cuts. GUID unchanged.
- **Follow-ups:** Close Rhino and rebuild. Orbit the column: −X/−Y outer faces should show numbers; the component remark reports exposed vs buried counts. Interior pieces may still be labeled on a contact face.

### 2026-09-14 — fix: Label Offcut Numbers cuts every digit of a two-digit Index

- **Motivation:** Column labels must match the unique scrap / CSV number. Repeated 1s and 4s on different pieces made the pack unreadable.
- **Files:** `Create/LabelOffcutNumbers_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; this log.
- **Before → after:** `CreateTextOutlines` makes one solid per glyph. Join/Union of disjoint digits failed, so the cutter fell back to `parts[0]` (the first digit only). 11 and 19 both showed as 1; 40–49 as 4. Now every glyph is subtracted (batch boolean, then per-digit fallback). Partial cuts are rejected so a lone first digit is not kept.
- **Result / observation:** Used Offcuts was already unique (5, 9, 11, 19…). The viewport numbers were truncated Index values, not duplicate stock. LabelN input from packing `Oc` is correct; its `Oc` was unwired from Get Brep / Contact Joints (preview-only).
- **Follow-ups:** Close Rhino and rebuild. Confirm packed pieces show full numbers (11, 19, 33, 48…), not single digits. Rhino MCP was not connected this session.

### 2026-09-14 — feature: Label Offcut Numbers engraves Index on the largest vertical face

- **Motivation:** Shop/model labels should be 3D letters cut into an outside face (like `_TextObject` curves + gumball Cut), not center dots. One largest vertical face per piece.
- **Files:** `Create/LabelOffcutNumbers_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; this log.
- **Before → after:** `LabelN` placed Rhino `_Dot`s at AveragePlane → cuts Index into the largest vertical Brep face (`Curve.CreateTextOutlines` + inward BooleanDifference). GUID unchanged. Inputs `S` (letter height, default 1, clamped to face) and `Dep` (default 0.125, max ~40% of thickness). Outputs `Oc` (cut Offcuts), `C` (letter solids), `Sk` (failed faces). Old `D` dot pin is gone (re-wire).
- **Result / observation:** N/A until a column pack is re-tested in Grasshopper. Boolean fail keeps the uncut solid.
- **Follow-ups:** Close Rhino and rebuild. Check a packed `Oc` list: numbers upright on the big side, holes in 8/0/6/9, no punch-through on thin scraps.

### 2026-09-14 — feature: Label Offcut Numbers places Rhino dots on packed pieces

- **Motivation:** After packing, need to see which numbered scrap sits where in the column (Used Offcuts is only a sorted pick list).
- **Files:** `Create/LabelOffcutNumbers_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; this log.
- **Before → after:** No in-model labels → Create component **Label Offcut Numbers** (`LabelN`): packed/aligned `Oc` → text dots at AveragePlane (Brep bbox center fallback), text = Index, optional height `S` default 2. Not sorted. Bake `D` to keep dots in the `.3dm`.
- **Result / observation:** Grasshopper 7.15 has no `AddTextDotParameter`; dots go out as generic goo plus component preview/bake. Dots sit at piece centers and can hide inside a dense pack; ghost geometry or hide `POc` to read them. Offset/explode left for later.
- **Follow-ups:** Rebuild after closing Rhino; confirm dots match CSV numbers on a column pack.

### 2026-09-14 — feature: Sort Used Offcuts lists numerically

- **Motivation:** Shop pick list should match numbered scraps in a pile and a CSV, not packing/build order.
- **Files:** `Create/UsedIndices_GH.cs`; `Documentation/Component-Reference.md`; this log.
- **Before → after:** `U` followed packed/aligned placement order (e.g. 88, 42, 82…) → `U` and `Un` sorted by Index (1, 2, 3…).
- **Result / observation:** Placement order is still on packing `Oc` if a walk-the-column list is needed later.
- **Follow-ups:** Close Rhino and rebuild so the sorted list loads.

### 2026-09-14 — feature: Rename Used Indices to Used Offcuts

- **Motivation:** Shop language is which offcuts were used, not “indices.”
- **Files:** `Create/UsedIndices_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; `Documentation/Packing-Joints.md`; this log.
- **Before → after:** Display name / nickname **Used Indices** (`UsedI`) → **Used Offcuts** (`UsedOc`). GUID unchanged; still outputs used/unused stock numbers, not Offcut objects.
- **Result / observation:** N/A — rename only.
- **Follow-ups:** Rebuild and restart Grasshopper so the canvas shows the new name.

### 2026-09-14 — feature: Used Indices lists written scrap numbers after packing or alignment

- **Motivation:** Shop workflow: number scraps as they are measured (CSV column 1), then after Bin Packing or Curve Alignment know which labeled pieces went into the column / curve.
- **Files:** `Create/UsedIndices_GH.cs`; `Documentation/Component-Reference.md`; `Documentation/Column-Fill-2x2x8.md`; `Documentation/Packing-Joints.md`; this log.
- **Before → after:** Used scrap IDs were only on Deconstruct Offcut pin `i` (buried among planes); packing docs said IDs were dropped. New Create component **Used Indices** (`UsedI`): packed/aligned `Oc` → used numbers in placement order; optional full stock `OcD` → leftover numbers in CSV order. Packing/alignment logic unchanged (Index was already preserved).
- **Result / observation:** Index is the number written on the wood. Alignment already had leftover Offcut objects (`UOc`); packing still has no unused Offcut list — unused **numbers** come from `OcD` minus packed `Oc`.
- **Follow-ups:** Place `UsedI` on a column-fill canvas and confirm Panel `U`/`Un` match CSV labels (including skipped numbers such as missing 11). Optional later: 3D tags on packed solids.

### 2026-09-12 — setup: Restore Custom Joints; do not delete components

- **Motivation:** Cleanup had removed `Alignment/CustomJoints.cs` as dead code (entire class commented out). User rule: do not delete any components.
- **Files:** `Alignment/CustomJoints.cs` restored from git; `Setup/Repo-Cleanup-Todo.md`; this log.
- **Before → after:** Custom Joints file deleted on disk → same commented-out source as before cleanup. Still not registered in Grasshopper (class remains commented).
- **Result / observation:** Hygiene can drop unused icons and junk files. Component `.cs` files stay, even if commented out.
- **Follow-ups:** Leave Custom Joints archived in-place unless it is uncommented on purpose.

### 2026-09-12 — setup: Repo hygiene, docs index, and fork identity

- **Motivation:** Build artifacts and leftover files were in git; README still described Dominik’s upstream repo. Needed a cleaner working copy without changing packing or joint C#.
- **Files:** `.gitignore`; untracked `bin/` `obj/` `.DS_Store`; `SpruceBeetle.csproj`; `SpruceBeetleInfo.cs`; `SpruceBeetle.sln`; `Properties/Resources.resx`; `Properties/Resources.Designer.cs`; unused `Resources/24x24_{BinPacking,BinPackingPy,ContainerPacking,DirectAlignment}.png` removed; deleted `Documentation/Examples/Insert file path here`; `Documentation/joint-placement.png` (moved from root); `Documentation/README.md`; `Documentation/Component-Reference.md`; `Documentation/Packing-Joints.md`; `Setup/Repo-Cleanup-Todo.md`; `README.md`; `LICENSE`; `Compiled/SpruceBeetle/manifest.yml`; `Compiled/SpruceBeetle/misc/README.md`; `Compiled/SpruceBeetle/misc/LICENSE`. `Alignment/CustomJoints.cs` was deleted then restored (see entry above).
- **Before → after:** Tracked Debug `.gha` / `obj/` and a ~4 MB misnamed JSON → ignored build output (local `bin\Debug\net48\SpruceBeetle.gha` kept on disk). csproj `0.1` vs Yak `1.0.1` → both **1.0.1** (`version: $version`). README/Yak pointed at DominikReisach/Spruce-Beetle → this fork, with original MIT credit and plugin `AuthorName` still Dominik Reisach. No Grasshopper component behavior change.
- **Result / observation:** Source folders left as Grasshopper tabs. Component-Reference packing tables still stale on purpose (see Packing-Joints). Compiled `.gha` remains a snapshot, not source of truth.
- **Follow-ups:** Sync Component-Reference after Contact Tenon ships; optional Excel COM / Git LFS still listed in `Setup/Repo-Cleanup-Todo.md`.

### 2026-09-10 — docs: Packing joints spec (Contact Tenon, two paths)

- **Motivation:** Packed Stacks, Packed Contacts, Select Contacts, and Contact Joints were added without a written contract. Need intended function vs as-built before renaming Contact Joints, adding depth/inset, or changing placement.
- **Files:** `Documentation/Packing-Joints.md`, `Documentation/Thesis-Change-Log.md`
- **Before → after:** No packing-joint spec → working spec: two parallel paths (Stacks → Alignment Tenon kept; Contacts → Contact Tenon); per-component intended / as-built / issues; Contact Joints proposed rename to **Contact Tenon** (`PackTenon`, GUID unchanged); proposed knobs `Dep`, `I`, `Place` (Center / Edge / Seam, default Seam per `joint placement.png`). No plugin code changed.
- **Result / observation:** Seams *filter* (Select Contacts, too loose: 88/88) is a separate bug from Seam *placement* (Contact Tenon). Component-Reference and Column-Fill were left stale on purpose until the Contact Tenon edit ships. Contact Spline named as later only.
- **Follow-ups:** Review the spec; then code pass: rename + `Dep`/`I`/`Place`; then tighten Seams to T-junctions; then sync Component-Reference.

### 2026-09-10 — docs: More varied sizes in column test stock

- **Motivation:** Column packing tests looked repetitive because the 100-row CSVs just cycled a handful of 3/6/12/24" blocks.
- **Files:** `Documentation/TestData/stock_column_in.csv`, `stock_column_ft.csv`, `stock_column_in.json`, `stock_column_ft.json`, `Documentation/Column-Fill-2x2x8.md`
- **Before → after:** Mostly duplicate 6×6, 12×6, 12×12 at 12/24/48/96" → 100 leftover-like pieces (97 unique triples). Sections 2–24", lengths 8–96", including three full-height sticks (4×4×96, 6×8×96, 3×5×96). All still fit a 24×24×96 box with rotation. JSON twins regenerated. Other TestData files unchanged.
- **Result / observation:** Mix is leftover-looking (odd pairs like 5×7, 9×12, 16×16) rather than a stud grid. `stock_column_ft.csv` stays a copy in inches (filename is not a unit converter).
- **Follow-ups:** Re-pack `stock_column_in.csv` / `.json` in Grasshopper; expect a more irregular fill and different contact counts.

### 2026-09-09 — docs: Add JSON twins of TestData stock CSVs

- **Motivation:** JSON to Offcut (`To Offcut`) needs a serialized Offcut array; packing tests should work without CSV to Offcut.
- **Files:** `Documentation/TestData/stock_*.json` (seven files, 100 Offcuts each), matching the CSVs expanded the same day.
- **Before → after:** Stock existed as `index;x;y;z` CSV only → each CSV now has a JSON array of `{ Index, X, Y, Z, Vol }` (inches). No geometry or planes (same as Construct / CSV to Offcut before alignment).
- **Result / observation:** Grasshopper path: Panel with full path → **JSON to Offcut**. `Documentation/Reproduce/offcuts.csv` was not converted.
- **Follow-ups:** Point `Initial_Tests.gh` at `stock_column_in.json` if testing that import path.

### 2026-09-09 — docs: Expand all TestData stock CSVs to 100 offcuts

- **Motivation:** Larger packing tests (column fill and contact joints) need more stock than the original 8–60 row files.
- **Files:** `Documentation/TestData/stock_small.csv`, `stock_uniform.csv`, `stock_varied_length.csv`, `stock_mixed_section.csv`, `stock_packing.csv`, `stock_column_in.csv`, `stock_column_ft.csv`
- **Before → after:** Each file had 8 / 12 / 20 / 12 / 24 / 60 / 60 rows → each now has 100 `index;x;y;z` rows. Extra rows cycle the original sizes; indices are 1–100. Format and units unchanged (inches). `Documentation/Reproduce/offcuts.csv` (Offcut Tales, metres) was not edited.
- **Result / observation:** `stock_column_in.csv` / `stock_column_ft.csv` still use the same lumber mix (3″–24″ sections, 12″–96″ lengths) that fits a 24×24×96 column. Uniform / varied-length / mixed-section / packing files keep their original cross-sections and length sets, repeated.
- **Follow-ups:** Re-run pack + Packed Contacts / Packed Stacks; leftover unused stock is expected if 100 pieces exceed column volume.

### 2026-09-08 — feature: Packed face contacts and tool-sized Contact Joints

- **Motivation:** Packed column needs joints that hold the structure together without a tenon on every face center. Joint shape should follow CNC bit size; placement should sit on sides/seams (see `joint placement.png`), with Packed Stacks kept as a separate Grasshopper option.
- **Files:** `Packing/PackedNeighbors.cs`, `Packing/PackedContact_GH.cs`, `Packing/PackedContacts_GH.cs`, `Packing/SelectContacts_GH.cs`, `Packing/ContactJoints_GH.cs`
- **Before → after:** Only Packed Stacks (Z-columns) feeding Tenon Joints (centered, independent JX/JY/JZ) → new parallel path: **Packed Contacts** (`PackContacts`) lists Z and XY face contacts (planes, overlap rectangles, axis); **Select Contacts** (`PickJoints`) filters All / Z / XY / Seams / Connected; **Contact Joints** (`PackJoints`) cuts matching pockets from tool diameter `D` (fillet `D/2`, width `W×D`, depth `min(D, ~1/3 thinner member)`, inset `D` toward a triple-seam edge). PackBin, Packed Stacks, and Tenon Joints GUIDs unchanged.
- **Result / observation:** Wired on `Initial_Tests.gh` beside the stack path. On `stock_column_in.csv` pack (~33 pieces): 88 contacts (28 Z, 60 XY). **Seams currently keeps all 88** (seam test too loose). Contact Joints: 23 pockets cut, 65 skipped (overlap too small for `D=0.25"` and/or boolean difference failed). Boolean failures are logged as skipped planes; pieces keep the last successful solid.
- **Follow-ups:** Tighten Seams so it matches the red-tick sketch; reduce boolean failures; try Connected vs Z-only; update `Documentation/Component-Reference.md` for the three new Packing components. Optional later: Tenon placement enum (Center / Edge) without replacing this path.

### 2026-09-08 — docs: Backfill thesis log from 2026 git history

- **Motivation:** Reconstruct research notes for work done before the logging rule existed.
- **Files:** `Documentation/Thesis-Change-Log.md`
- **Before → after:** Only the 2026-09-08 baseline entry → reverse-chronological entries for setup, docs, test stock, packing geometry fix, packed Offcut output, and Packed Stacks (2026-08-27 through 2026-09-02).
- **Result / observation:** Source of truth is `git log` on this fork (`Cfree1989/Spruce-Beetle-2.0`), plus existing guides. Original Reisach plugin history before 2026-08-27 is not itemized here. `Documentation/Component-Reference.md` still describes packing as Brep-only and does not document Packed Stacks.
- **Follow-ups:** Update Component-Reference for the new `Oc` packing output and Packed Stacks; decide whether packing should honor the input box pose/center (discussed 2026-09-02, not implemented).

### 2026-09-08 — docs: Start thesis change log and Cursor logging rule

- **Motivation:** Capture every plugin change as research notes for the master’s thesis; stop relying on chat history alone.
- **Files:** `.cursor/rules/thesis-change-log.mdc`, `Documentation/Thesis-Change-Log.md`
- **Before → after:** No structured change log → always-on agent rule requires an entry here after each repo change.
- **Result / observation:** Logging process in place. Prior 2026 work is listed in the entries below (backfilled the same day).
- **Follow-ups:** Keep appending after every subsequent change.

### 2026-09-02 — feature: Packed Offcuts as Offcut objects plus Packed Stacks

- **Motivation:** Column fill needs jointable stacks, not only preview solids. Tenon Joints expects ordered Offcuts with end planes; packing previously dropped that data.
- **Files:** `Packing/BinPackingCS_GH.cs`, `Packing/PackedStacks_GH.cs`, `Packing/PackedNeighbors.cs`
- **Before → after:** EB-AFIT output was Breps only → also outputs Offcuts (`Oc`) with rotated size, Brep, and Z-end planes. New **Packed Stacks** (`PackStacks`) groups face-to-face Z neighbors (tolerance default 0.01), one tree branch per stack of 2+ pieces (bottom to top), plus Isolated pieces and Contact Planes.
- **Result / observation:** Intended Grasshopper path: Bin Packing EB-AFIT → Packed Stacks → graft into Tenon Joints. Packed Stacks reuses the Find Intersections icon. Component-Reference was not updated in this commit.
- **Follow-ups:** Document Packed Stacks and the third packing output; test stacks on `stock_column_in.csv`; confirm Tenon Joints on packed (Z-up) planes vs curve-aligned pieces.

### 2026-09-02 — fix: Packing container size and Z-up coordinate mapping

- **Motivation:** A Rhino-modeled 24×24×96 column packed lying down / wrong size when using Domain Box or a box not sitting on 0–T1 domains.
- **Files:** `Packing/BinPackingCS_GH.cs`
- **Before → after:** Container used interval `T1` as size (wrong if the domain does not start at 0) and mapped EB-AFIT Length/Height/Width straight into Rhino XYZ → now uses axis **lengths** and remaps library Height (Y) ↔ Rhino Z so packing is Z-up.
- **Result / observation:** Packing still builds an origin-aligned World XY box; input box **position and orientation are ignored**. A column centered on the origin in Rhino will not appear at that pose in the packing output.
- **Follow-ups:** Optional later change: place packed solids in the input box frame / by center point (user preference recorded; not done).

### 2026-09-02 — setup: Work PC build loop (DESN-ART121-CF)

- **Motivation:** Same plugin must build on the lab machine, not only the home PC.
- **Files:** `Setup/Grasshopper-Plugin-Dev-Guide.md` (plus local `obj/` path noise in the same commit)
- **Before → after:** Guide had home-PC snapshot only → notes work PC steps 1–7 done, Debug build succeeded, Step 8 (Spruce Beetle tab) still needs a full Rhino restart to confirm.
- **Result / observation:** Two-machine F5/`/netfx` Rhino 8 loop is documented. Confirming the loaded `.gha` is this repo (not a leftover original install) remains a practical issue.
- **Follow-ups:** Confirm Step 8 on the work PC after restart; keep machine-specific paths out of source where possible.

### 2026-08-28 — docs: Inch-only test stock CSVs

- **Motivation:** Column workflow and Rhino files are in inches; mixed or foot-scale numbers in CSVs were easy to misread as plugin unit conversion.
- **Files:** `Documentation/TestData/*.csv`, `Documentation/Column-Fill-2x2x8.md`, `Documentation/Component-Reference.md`
- **Before → after:** Test CSVs mixed scales / earlier metric-like values → all listed test stock files use inches. `stock_column_ft.csv` remains a *named* variant but was rewritten in the same inch-consistency pass (do not treat the filename as a unit converter).
- **Result / observation:** Plugin still does not convert units. CSV, Box, and Rhino document units must match.
- **Follow-ups:** Prefer `stock_column_in.csv` for the 2×2×8 column; avoid typing 2, 2, 8 into Grasshopper.

### 2026-08-28 — docs: 2′ × 2′ × 8′ column-fill workflow

- **Motivation:** First thesis demonstrator path: fill a building column with leftover parts via packing, not curve alignment.
- **Files:** `Documentation/Column-Fill-2x2x8.md`, `Documentation/TestData/stock_column_in.csv`, `Documentation/TestData/stock_column_ft.csv`
- **Before → after:** No written packing recipe → step-by-step: inches, 24×24×96 Domain Box, CSV → CSV to Offcut → Bin Packing EB-AFIT.
- **Result / observation:** Clarified that packing is a volume fill of a box, distinct from Offcut Tales–style alignment along a curve.
- **Follow-ups:** Refresh this guide after Packed Stacks / Offcut packing outputs.

### 2026-08-28 — docs: Component reference and packing test CSVs

- **Motivation:** Need a readable map of every Grasshopper component (inputs/outputs) and stock files for packing tests.
- **Files:** `Documentation/Component-Reference.md`, `Documentation/TestData/stock_small.csv`, `stock_uniform.csv`, `stock_varied_length.csv`, `stock_mixed_section.csv`, `stock_packing.csv`
- **Before → after:** No in-repo component encyclopedia → Create / Alignment / Packing / Fabricate documented from source. Small CSVs added for packing experiments.
- **Result / observation:** Reference still reflects pre–Packed Stacks packing (Brep-only, origin box). That is now stale relative to the 2026-09-02 code.
- **Follow-ups:** Sync Packing section with current `BinPackingCS_GH` and add Packed Stacks.

### 2026-08-27 — setup: Rhino 8 debug host and NuGet packing library

- **Motivation:** Build and F5-debug on this machine without Dominik’s post-build copy path; packing DLL must restore like any other package.
- **Files:** `SpruceBeetle.csproj`, `Properties/launchSettings.json`, `Setup/Grasshopper-Plugin-Dev-Guide.md`
- **Before → after:** Start program pointed at Rhino 7 / Dominik’s `Libraries` copy; packing referenced via `HintPath` to `bin\` → Rhino 8 + `/netfx`, `CromulentBisgetti.ContainerPacking` 1.0.0 as PackageReference, post-build copy removed.
- **Result / observation:** Plugin still targets **.NET Framework 4.8** and Grasshopper NuGet 7.15; Rhino 8 is the host, not an SDK upgrade. `bin/` / `obj/` were committed in this era (cleanup still on the todo list).
- **Follow-ups:** Stop tracking build output (`Setup/Repo-Cleanup-Todo.md` Phase 1).

### 2026-08-27 — setup: Grasshopper plugin build-and-load guide

- **Motivation:** This copy is the thesis working tree; first job is a reliable edit → build `.gha` → Grasshopper tab loop on Windows.
- **Files:** `Setup/Grasshopper-Plugin-Dev-Guide.md`, later `Setup/Repo-Cleanup-Todo.md`
- **Before → after:** No local setup bible → ordered steps, home-PC snapshot (tab loads), git remote confirmed as `Cfree1989/Spruce-Beetle-2.0` (not Reisach’s repo), do-not-touch list (GUIDs, MIT headers, GH category leading spaces).
- **Result / observation:** Development started from a working original plugin, not a blank McNeel template. Cleanup todos are hygiene, not a rewrite.
- **Follow-ups:** Execute gitignore / untrack `bin/` `obj/` when ready for a dedicated cleanup commit.
