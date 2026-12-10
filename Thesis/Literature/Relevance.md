# Literature relevance

Ranking of the 54 PDFs against the proposal ([Timber Offcuts Final - Conrad Freeman.docx](../Proposal/Timber%20Offcuts%20Final%20-%20Conrad%20Freeman.docx)) and where the work landed in Fall 2026. Written 2026-12-09. Files live in `core/` (Tier 1–2), `background/` (Tier 3), and `archive/` (Tier 4).

The Fall 2026 work is three things:

- Packing rectangular offcuts into a **2′ × 2′ × 8′ compression column** (`Bond Column`, `Stagger Column`, and `Spine Column`, compared with Bin Packing EB-AFIT).
- Adhesive- and metal-free CNC wood-wood joinery (`Dowel Column` horizontal through-dowels, `Contact Tenon`, `Contact Spline`, `Outside Key`).
- Lightweight stock digitization (`Measure` with ArUco markers, and `Stock Bank`).

Citations for the files that came from the reference manager are in [Bibliography.md](Bibliography.md). The short-name PDFs are indexed in [README.md](README.md).

## Tier 1 — Direct core precedents

Read and cite these. They line up with the thesis as a whole.

### Reisach et al., 2023 and 2024

- [Reisach-2023-a-design-to-fabrication-workflow-for.pdf](core/Reisach-2023-a-design-to-fabrication-workflow-for.pdf)
- [Reisach-2024-digital-fabrication-for-circular-timber.pdf](core/Reisach-2024-digital-fabrication-for-circular-timber.pdf)

The direct baseline: the original Spruce Beetle plugin, offcut alignment with loose spline / floating tenons, and the open gaps this thesis extends (volumetric compression assemblies, joint comparison, fabrication speed, and cataloging unique offcuts).

### Zanetti, Witt, Fuentes, and Dörstelmann, ACADIA 2024

- [digital-upcycling.pdf](core/digital-upcycling.pdf)

Closest external parallel to the Fall 2026 workflow. Not yet cited in the proposal. Digitizes waste-wood offcuts and assigns unique IDs, sorts pieces into thickness groups, runs a bottom-up 3D aggregation inside a bounding volume (surface contact, no overhangs), and joins the stack into a mono-material element with wooden dowels or wood nails. Comparison point for `Bond Column`, `Dowel Column`, and `Stock Bank`.

### Augustynowicz and Aigner, 2023

- [Augustynowicz-2023-building-from-scrap-computational-design.pdf](core/Augustynowicz-2023-building-from-scrap-computational-design.pdf)

Not yet in the proposal. End-to-end "design based on availability" workflow for wooden production offcuts: measure and label unique scraps into a data file, generate a fastener-free interlocking structure from that inventory, CNC or robotic processing, and full-scale prototyping.

### Blum et al., ACADIA 2025

- [reclaimed-design.pdf](core/reclaimed-design.pdf)

Not yet in the proposal. Availability-oriented computational framework for irregular reclaimed lumber. Links the material inventory and its variability to structural design and fabrication-aware geometry.

## Tier 2 — Strongly applicable, by thesis pillar

### A. All-wood dowels, interlocking joinery, and 3-axis CNC constraints

Supports `Dowel Column`, `Contact Tenon`, `Contact Spline`, `Outside Key`, and the joint comparison matrix in the proposal.

- [Han-2023-adhesive-and-metal-free-assembly.pdf](core/Han-2023-adhesive-and-metal-free-assembly.pdf) — Han et al., 2023. Essential now that the primary column is doweled. Reviews adhesive- and metal-free multi-layer timber assemblies (dowel-laminated timber, wooden nails, dowel welding, dovetail joining). Covers dowel diameter, spacing, species, and stiffness / ductility tradeoffs.
- [Tian-2026-research-progress-on-dowel-type.pdf](core/Tian-2026-research-progress-on-dowel-type.pdf) — Tian, 2026. Review of dowel-type timber connections, Johansen yield theory, all-wood dowel-laminated connections, and fracture / finite-element modeling. Frames structural analysis of `Dowel Column`.
- [welded-wood-nail-laminated-timber.pdf](core/welded-wood-nail-laminated-timber.pdf) — VanderGoot, Hussien, and Crotty, *TAD* 2025. All-wood, mechanically fastened mass timber (welded-wood nail-laminated timber and dowel-laminated timber). Accessible, local North American shop fabrication without adhesives or steel.
- [Ganeshan-2025-migumi-making-tightly-coupled-integral.pdf](core/Ganeshan-2025-migumi-making-tightly-coupled-integral.pdf) — Ganeshan et al., 2025. The nonzero CNC tool-radius problem for tightly coupled integral wood joints. Matches the tool-diameter floor and fillet rules on `Contact Tenon`, `Contact Spline`, and `Outside Key`.
- [Braun-2023-experimental-investigations-on-timber-step.pdf](core/Braun-2023-experimental-investigations-on-timber-step.pdf) — Braun and Kromoser, World Conference on Timber Engineering 2023. How fabrication inaccuracies and gaps change stiffness and capacity in wood-wood joints. Backs the clearance input and the fit-tolerance discussion.
- [Gamerro-2020-a-calculation-method-for-interconnected.pdf](core/Gamerro-2020-a-calculation-method-for-interconnected.pdf) — Gamerro, Bocquet, and Weinand, 2020. Semi-rigid calculation method for digitally fabricated wood-wood through-tenon connections.
- [Ottenhaus-2023-design-for-adaptability-disassembly-and.pdf](core/Ottenhaus-2023-design-for-adaptability-disassembly-and.pdf) — Ottenhaus et al., 2023. Review of reversible timber connection systems.
- [Dissanayake-2025-adaptation-of-connection-systems-for.pdf](core/Dissanayake-2025-adaptation-of-connection-systems-for.pdf) — Dissanayake, Gunawardena, and Mendis, 2025. Review of connection systems for engineered wood products, including the lack of design standards.
- [Rebstock-2015-makerjoint-a-new-concept-for.pdf](core/Rebstock-2015-makerjoint-a-new-concept-for.pdf) — Rebstock, Bomark, and Sandberg, 2015. Strength tests and failure modes of a 3-axis CNC timber joint with no metal fasteners or adhesives.
- [Tannert-2016-improved-performance-of-reinforced-rounded.pdf](core/Tannert-2016-improved-performance-of-reinforced-rounded.pdf) — Tannert, 2016. Capacity and stiffness of rounded dovetail joints, hand-cut and machine-routed.
- [Ilgn-2021-preliminary-design-proposals-for-dovetail.pdf](core/Ilgn-2021-preliminary-design-proposals-for-dovetail.pdf) — Ilgın and Karjalainen, 2021. Dovetail wood board elements for multi-story construction.
- [Ilgn-2022-review-of-the-current-state.pdf](core/Ilgn-2022-review-of-the-current-state.pdf) — Ilgın, Karjalainen, and Koponen, 2022. Review of dovetail massive wood elements, including adhesive-free assembly.

### B. Stock digitization and vision-based measurement

Supports `Measure`, the ArUco markers, and `Stock Bank`.

- [computational-robotic-upcycling.pdf](core/computational-robotic-upcycling.pdf) — Pedersen, Sieder-Semlitsch, Aagaard, and Hudert. Closest match to `Measure`. Uses 2D computer vision to isolate flat unknown wooden offcuts and extract boundary geometry and grain.
- [tangential-timber.pdf](core/tangential-timber.pdf) — Schumann, MacDonald, and Hassell. Lightweight 2D image tracing turns irregular wood pieces into lean digital models for parametric sorting into interlocking masonry.
- [cockroach.pdf](core/cockroach.pdf) — Settimi, Vestartas, Gamerro, and Weinand. Open-source point-cloud processing in CAD.
- [laser-scanning-raw-wood.pdf](core/laser-scanning-raw-wood.pdf) — Vestartas and Weinand, ISARC 2020. Laser scanning with an industrial robot arm for raw-wood fabrication.

`cockroach.pdf` and `laser-scanning-raw-wood.pdf` are the methodological contrast: high-cost 3D scanning of raw logs, against a single camera and ArUco markers for rectangular offcuts. That is the proposal's question about what level of digitization is actually necessary.

### C. Structural design with reclaimed wood, and computational timber toolchains

Supports the software architecture and the testing method.

- [Bergsagel-2023-structural-design-using-reclaimed-wood.pdf](core/Bergsagel-2023-structural-design-using-reclaimed-wood.pdf) — Bergsagel and Heisel, 2023. Not yet in the proposal. A structural design procedure for dimensional and mechanical variability in reclaimed wood. Supports the certification and redundancy argument.
- [Vestartas-2021-design-to-fabrication-workflow-for.pdf](core/Vestartas-2021-design-to-fabrication-workflow-for.pdf) — Vestartas, EPFL thesis, 2021. Design-to-fabrication workflow for raw-sawn timber using a joinery solver.
- [Rogeau-2021-an-integrated-design-tool-for.pdf](core/Rogeau-2021-an-integrated-design-tool-for.pdf) — Rogeau, Latteur, and Weinand, 2021. Integrated tool that generates joint geometry, fabrication toolpaths, and robot trajectories for timber plate structures.
- [Ross-2010-wood-handbook-wood-as-an.pdf](core/Ross-2010-wood-handbook-wood-as-an.pdf) — Ross, Forest Products Laboratory, 2010. *Wood Handbook: Wood as an Engineering Material.*
- [Senalik-2021-chapter-5-mechanical-properties-of.pdf](core/Senalik-2021-chapter-5-mechanical-properties-of.pdf) — Senalik and Farber, 2021. Mechanical properties of wood (Chapter 5 of the Wood Handbook revision).

The Wood Handbook and Chapter 5 are the baselines for compression parallel and perpendicular to grain, knots, moisture, and orthotropic behavior when the columns are tested.

## Tier 3 — Background and framing

Useful for the introduction. Not core to the method.

### Circular economy, carbon, and wood cascading

- [Hoglmeier-2015-lca-based-optimization-of-wood.pdf](background/Hoglmeier-2015-lca-based-optimization-of-wood.pdf) — Höglmeier, Steubing, Weber-Blaschke, and Richter, 2015. Life-cycle optimization of wood use, with cascading.
- [Jahan-2022-circular-economy-of-construction-and.pdf](background/Jahan-2022-circular-economy-of-construction-and.pdf) — Jahan, Zhang, Bhuiyan, and Navaratnam, 2022. A framework for the circular economy of construction and demolition wood waste.
- [Churkina-2020-buildings-as-a-global-carbon.pdf](background/Churkina-2020-buildings-as-a-global-carbon.pdf) — Churkina et al., 2020. Buildings as a global carbon sink.
- [VanBuren-2016-towards-a-circular-economy-the.pdf](background/VanBuren-2016-towards-a-circular-economy-the.pdf) — Van Buren, Demmers, van der Heijden, and Witlox, 2016. Circular economy and the role of logistics industries and governments.
- [Skene-2017-circles-spirals-pyramids-and-cubes.pdf](background/Skene-2017-circles-spirals-pyramids-and-cubes.pdf) — Skene, 2017. A critical counterweight on the limits of the circular economy.

### Mass timber sustainability and regional context

- [Abed-2022-a-review-of-the-performance.pdf](background/Abed-2022-a-review-of-the-performance.pdf) — Abed, Rayburg, Rodwell, and Neave, 2022. Performance and benefits of mass timber against concrete and steel.
- [env-impact-of-clt.pdf](background/env-impact-of-clt.pdf) — Kwok, Zalusky, Rivera, Rasmussen, and McKay, *TAD* 2020. Environmental impacts of cross-laminated timber.
- [mass-haptic.pdf](background/mass-haptic.pdf) — Meyer, University of Miami. Southeastern U.S. softwood forestry and the pull of mass timber on that timberland. Regional tie-in for LSU.

### Broad mass-timber and modular-timber reviews

- [Lehmann-2023-filling-the-knowledge-gaps-in.pdf](background/Lehmann-2023-filling-the-knowledge-gaps-in.pdf) — Lehmann and Kremer, 2023. Research needs in mass timber construction.
- [Gutierrez-2024-bibliometric-review-of-prefabricated-and.pdf](background/Gutierrez-2024-bibliometric-review-of-prefabricated-and.pdf) — Gutiérrez, Negrão, Dias, and Guindos, 2024. Bibliometric review of prefabricated and modular timber construction, 1990–2023.
- [Li-2024-reusable-timber-modular-buildings-material.pdf](background/Li-2024-reusable-timber-modular-buildings-material.pdf) — Li, Tsavdaridis, and Katenbayeva, 2024. Reusable timber modular buildings, material circularity, and interlocking connections.

### General digital joinery and wood mechanics

- [Kanasaki-2013-traditional-wood-joint-system-in.pdf](background/Kanasaki-2013-traditional-wood-joint-system-in.pdf) — Kanasaki and Tanaka, 2013. Traditional Japanese wood joints in digital fabrication.
- [Brandao-2018-towards-a-digitally-fabricated-disassemble.pdf](background/Brandao-2018-towards-a-digitally-fabricated-disassemble.pdf) — Brandão, Paio, and Antunes, 2018. A CNC-fabricated T-slot joint for a disassemble-able building system.
- [robotic-traditional-timber-joints.pdf](background/robotic-traditional-timber-joints.pdf) — González Böhme, Quitral Zapata, and Maino Ansaldo. Robotic reproduction of traditional timber joints.
- [Stehling-2020-large-scale-free-form-timber.pdf](background/Stehling-2020-large-scale-free-form-timber.pdf) — Stehling, Scheurer, and Usai, 2020. Digital planning of a large free-form timber grid shell.
- [Schneewei-2013-review-on-the-bending-strength.pdf](background/Schneewei-2013-review-on-the-bending-strength.pdf) — Schneeweiß and Felber, 2013. Review of the bending strength of wood and what changes it.

## Tier 4 — Tangential

These diverge from rectangular offcuts, timber-only CNC joints, and compression columns. Safe to skip for now.

### Snap-fit joints

Plastics, LVL panels, and agricultural-residue panels.

- [BASFCorporation-2007-snap-fit-design-manual.pdf](archive/BASFCorporation-2007-snap-fit-design-manual.pdf) — BASF Corporation, 2007. Snap-fit design manual.
- [Robeller-2014-snap-fit-joints-cnc-fabricated.pdf](archive/Robeller-2014-snap-fit-joints-cnc-fabricated.pdf) — Robeller, Mayencourt, and Weinand, 2014. CNC-fabricated snap-fit joints for structural wood panels.
- [Elsayed-2017-low-cost-housing-testing-snap.pdf](archive/Elsayed-2017-low-cost-housing-testing-snap.pdf) — Elsayed, Fioravanti, and Squasi, 2017. Snap-fit joints in agricultural-residue panels.
- [Samboro-2020-snap-fit-joinery-system-using.pdf](archive/Samboro-2020-snap-fit-joinery-system-using.pdf) — Samboro and Kuswanto, 2020. Snap-fit joinery using pine elasticity.

### Wood and polymer 3D printing, and hybrid 3D-printed connectors

- [3dp-wood-formwork.pdf](archive/3dp-wood-formwork.pdf) — Khan, Varadharajan, Keller, and Meibodi, ACADIA 2023. Robotic 3D-printed biodegradable wood-based formwork for cast-in-place concrete.
- [liquid-deposition-modeling-of-wood.pdf](archive/liquid-deposition-modeling-of-wood.pdf) — Rosenthal, Henneberger, Gutkes, and Bues, 2018. Liquid deposition modeling for 3D printing of wood.
- [wood-based-3d-printing.pdf](archive/wood-based-3d-printing.pdf) — Bierach, Coelho, Turrin, Asut, and Knaack, 2023. 3D printing building elements with cellulose and lignin.
- [3dp-lattices-for-nonstandard-wood.pdf](archive/3dp-lattices-for-nonstandard-wood.pdf) — Montejano Hernandez and Mostafavi. 3D-printed lattices on 3D-scanned non-standard wood.
- [Li-2022-limited-damage-3d-printed-interlocking.pdf](archive/Li-2022-limited-damage-3d-printed-interlocking.pdf) — Li and Tsavdaridis, 2022. A limited-damage interlocking connection for timber volumetric structures. The connector is 3D-printed, not a timber-only joint.

### Roundwood, curved logs, kerf bending, and studio briefs

- [sylvan-scrapple.pdf](archive/sylvan-scrapple.pdf) — Macdonald and Schumann. CNC sawmilling of curved logs into a post-tensioned wall. The file name does not match the printed title.
- [kerf-bending.pdf](archive/kerf-bending.pdf) — Tomura, Kiuchi, Muramoto, Mizutani, and Matsushima, ACADIA 2025. Structurally informed kerf bending for timber.
- [tree-to-timber.pdf](archive/tree-to-timber.pdf) — Schumann, ACSA 2024 Timber Education Prize. Studio brief on non-planar timber.

## What to read first

Outside Reisach 2023 and 2024, read these five before the rest:

1. [digital-upcycling.pdf](core/digital-upcycling.pdf) — Zanetti et al., 2024. Closest match to the thickness-grouped, 3D-packed, wood-doweled offcut workflow.
2. [Han-2023-adhesive-and-metal-free-assembly.pdf](core/Han-2023-adhesive-and-metal-free-assembly.pdf) — Han et al., 2023. Mechanics of `Dowel Column` and of wood-only connectors.
3. [Augustynowicz-2023-building-from-scrap-computational-design.pdf](core/Augustynowicz-2023-building-from-scrap-computational-design.pdf) — Augustynowicz and Aigner, 2023. Availability-driven offcut cataloging and fastener-free assembly.
4. [computational-robotic-upcycling.pdf](core/computational-robotic-upcycling.pdf) — Pedersen et al. Grounds the 2D camera measurement.
5. [Bergsagel-2023-structural-design-using-reclaimed-wood.pdf](core/Bergsagel-2023-structural-design-using-reclaimed-wood.pdf) — Bergsagel and Heisel, 2023. Bridges reclaimed-timber variability to structural design and testing.
