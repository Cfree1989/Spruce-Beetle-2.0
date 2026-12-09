#Author-Spruce Beetle
#Description-Create a 30x20 in Measure calibration mat with four 2 in ArUco marker pockets (IDs 0-3).

"""Build the Measure mat as a Fusion design.

Creates a new document with:
  - 30 x 20 x 0.25 in plywood body
  - Four 2.00 in square pockets, 0.02 in deep, at the corners for printed markers
  - A board-zone guide sketch between the markers
  - User parameters so width / depth / marker size can be edited

Marker IDs (stick printed markers after cutting):
  0 = top-left, 1 = top-right, 2 = bottom-right, 3 = bottom-left

Print markers from Fabrication/MeasureMat/markers/marker_*_exact_2in.png
at 300 DPI (100%, no fit-to-page). Confirm each black square is 2.00 in.

Outer marker-corner span: 29.50 x 19.50 in.
Inner board zone: 25.50 x 15.50 in.

Run:
  Utilities -> Scripts and Add-Ins -> Scripts -> green + -> Script
  and point at this MeasureMat folder, then Run.
"""

import adsk.core
import adsk.fusion
import traceback

# Construction values in inches.
MAT_W = 30.0
MAT_H = 20.0
MAT_T = 0.25
MARKER = 2.0
INSET = 0.25
POCKET_DEPTH = 0.02


def in_to_cm(inches):
    return inches * 2.54


def run(context):
    ui = None
    try:
        app = adsk.core.Application.get()
        ui = app.userInterface
        summary = build_mat(app)
        ui.messageBox(summary, 'Measure mat')
    except:
        text = 'Measure mat failed:\n{}'.format(traceback.format_exc())
        if ui:
            ui.messageBox(text, 'Measure mat')


def build_mat(app):
    app.documents.add(adsk.core.DocumentTypes.FusionDesignDocumentType)
    design = adsk.fusion.Design.cast(app.activeProduct)
    design.designType = adsk.fusion.DesignTypes.ParametricDesignType
    root = design.rootComponent
    root.name = 'MeasureMat_30x20in'

    try:
        design.fusionUnitsManager.distanceDisplayUnits = adsk.fusion.DistanceUnits.InchDistanceUnits
    except:
        pass

    params = design.userParameters
    add_param(params, 'mat_w', MAT_W, 'Mat width')
    add_param(params, 'mat_h', MAT_H, 'Mat depth')
    add_param(params, 'mat_t', MAT_T, 'Mat thickness')
    add_param(params, 'marker', MARKER, 'ArUco marker square')
    add_param(params, 'inset', INSET, 'Edge inset to marker outer edge')
    add_param(params, 'pocket_d', POCKET_DEPTH, 'Marker pocket depth')

    sketches = root.sketches
    xy = root.xYConstructionPlane

    outline = sketches.add(xy)
    outline.name = 'MatOutline'
    add_rect(outline.sketchCurves.sketchLines, 0.0, 0.0, MAT_W, MAT_H)

    profile = outline.profiles.item(0)
    extrudes = root.features.extrudeFeatures
    ext_input = extrudes.createInput(profile, adsk.fusion.FeatureOperations.NewBodyFeatureOperation)
    ext_input.setDistanceExtent(False, adsk.core.ValueInput.createByReal(in_to_cm(MAT_T)))
    body_feat = extrudes.add(ext_input)
    body_feat.name = 'MatBody'
    body = body_feat.bodies.item(0)
    body.name = 'MeasureMat'

    top_face = find_top_face(body)
    if not top_face:
        return 'Mat body created, but the top face was not found for pockets.'

    # ID 0 TL, 1 TR, 2 BR, 3 BL — Y up, origin at mat bottom-left.
    pockets = [
        (0, INSET, MAT_H - INSET - MARKER),
        (1, MAT_W - INSET - MARKER, MAT_H - INSET - MARKER),
        (2, MAT_W - INSET - MARKER, INSET),
        (3, INSET, INSET),
    ]

    cut_count = 0
    for mid, x, y in pockets:
        sk = sketches.add(top_face)
        sk.name = 'Marker_{}'.format(mid)
        add_rect(sk.sketchCurves.sketchLines, x, y, MARKER, MARKER)
        if sk.profiles.count < 1:
            continue
        cut_input = extrudes.createInput(
            sk.profiles.item(0),
            adsk.fusion.FeatureOperations.CutFeatureOperation)
        cut_input.setDistanceExtent(False, adsk.core.ValueInput.createByReal(in_to_cm(POCKET_DEPTH)))
        cut_feat = extrudes.add(cut_input)
        cut_feat.name = 'Pocket_ID_{}'.format(mid)
        cut_count += 1

    guide = sketches.add(top_face)
    guide.name = 'BoardZone'
    gx0 = INSET + MARKER
    gy0 = INSET + MARKER
    gw = MAT_W - 2.0 * (INSET + MARKER)
    gh = MAT_H - 2.0 * (INSET + MARKER)
    add_rect(guide.sketchCurves.sketchLines, gx0, gy0, gw, gh)

    outer_w = MAT_W - 2.0 * INSET
    outer_h = MAT_H - 2.0 * INSET
    return (
        'Created MeasureMat_30x20in.\n\n'
        'Mat: {w:.2f} x {h:.2f} x {t:.2f} in\n'
        'Marker pockets cut: {n} (2.00 in squares, {d:.3f} in deep)\n'
        'Stick IDs: 0=TL, 1=TR, 2=BR, 3=BL\n'
        'Outer marker span: {ow:.2f} x {oh:.2f} in\n'
        'Board zone: {bw:.2f} x {bh:.2f} in\n\n'
        'Print Fabrication/MeasureMat/markers/marker_*_exact_2in.png\n'
        'at 300 DPI, verify 2.00 in with a ruler, stick into pockets.\n'
        'Paint or laminate the face white before sticking markers.\n'
        'Save this document as your .f3d.'
    ).format(
        w=MAT_W, h=MAT_H, t=MAT_T, n=cut_count, d=POCKET_DEPTH,
        ow=outer_w, oh=outer_h, bw=gw, bh=gh)


def add_param(params, name, inches, comment):
    if params.itemByName(name):
        return
    params.add(
        name,
        adsk.core.ValueInput.createByString('{0} in'.format(inches)),
        'in',
        comment)


def add_rect(lines, x_in, y_in, w_in, h_in):
    x = in_to_cm(x_in)
    y = in_to_cm(y_in)
    w = in_to_cm(w_in)
    h = in_to_cm(h_in)
    a = adsk.core.Point3D.create(x, y, 0)
    b = adsk.core.Point3D.create(x + w, y, 0)
    c = adsk.core.Point3D.create(x + w, y + h, 0)
    d = adsk.core.Point3D.create(x, y + h, 0)
    lines.addByTwoPoints(a, b)
    lines.addByTwoPoints(b, c)
    lines.addByTwoPoints(c, d)
    lines.addByTwoPoints(d, a)


def find_top_face(body):
    top = None
    top_z = -1e9
    for i in range(body.faces.count):
        face = body.faces.item(i)
        box = face.boundingBox
        z = 0.5 * (box.minPoint.z + box.maxPoint.z)
        if z >= top_z - 1e-6:
            if top is None or z > top_z + 1e-6 or face.area > top.area:
                top = face
                top_z = z
    return top
