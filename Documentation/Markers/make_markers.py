import cv2, numpy as np
from PIL import Image, ImageDraw, ImageFont

DPI = 300
W, H = int(8.5 * DPI), int(11 * DPI)
MARK = 2 * DPI          # 2.00 in black square, border included
page = Image.new("L", (W, H), 255)
d = ImageDraw.Draw(page)
try:
    font = ImageFont.truetype("arial.ttf", 48)
    small = ImageFont.truetype("arial.ttf", 36)
except OSError:
    font = small = ImageFont.load_default()

aruco = cv2.aruco
dic = aruco.getPredefinedDictionary(aruco.DICT_4X4_50)

# 2 x 2 grid, centred, 1.5 in white gap between markers
gap = int(1.5 * DPI)
x0 = (W - (2 * MARK + gap)) // 2
y0 = int(1.4 * DPI)
for i in range(4):
    img = aruco.generateImageMarker(dic, i, MARK, borderBits=1)
    col, row = i % 2, i // 2
    x = x0 + col * (MARK + gap)
    y = y0 + row * (MARK + gap)
    page.paste(Image.fromarray(img), (x, y))
    d.text((x, y + MARK + 12), f"ID {i}", fill=0, font=font)

d.text((x0, int(0.5 * DPI)), "ArUco 4x4 markers, IDs 0-3. Print at 100% / Actual size.", fill=0, font=font)
d.text((x0, int(0.5 * DPI) + 60), "Each black square must measure 2.00 in. Do not scale to fit.", fill=0, font=small)

# 6 in check bar with ticks every 1 in
by = y0 + 2 * MARK + gap + int(1.0 * DPI)
bx = (W - 6 * DPI) // 2
d.line([(bx, by), (bx + 6 * DPI, by)], fill=0, width=6)
for k in range(7):
    d.line([(bx + k * DPI, by - 20), (bx + k * DPI, by + 20)], fill=0, width=6)
    d.text((bx + k * DPI - 10, by + 28), str(k), fill=0, font=small)
d.text((bx, by + 80), "Check bar: this line must measure 6.00 in.", fill=0, font=small)

page.save("Documentation/Markers/aruco_markers_letter.png", dpi=(DPI, DPI))
page.convert("RGB").save("Documentation/Markers/aruco_markers_letter.pdf", resolution=DPI)
print("saved", W, H)
