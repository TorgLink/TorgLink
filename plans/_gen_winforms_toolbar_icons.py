"""Generate colored 24x24 PNG toolbar icons for TorgLink.WinForms.

Run with the bundled Python (Pillow required):
    python plans/_gen_winforms_toolbar_icons.py
Outputs into src/TorgLink.WinForms/Resources/.
"""
from pathlib import Path
from math import cos, sin, radians

from PIL import Image, ImageDraw

S = 96          # draw at 4x for smooth downscale
OUT = 24
ROOT = Path(__file__).resolve().parent.parent
DEST = ROOT / "src" / "TorgLink.WinForms" / "Resources"

ORANGE = (255, 106, 0, 255)
ORANGE_DARK = (229, 94, 0, 255)
BLUE = (43, 125, 233, 255)
TEAL = (22, 166, 166, 255)
TEAL_DARK = (14, 154, 167, 255)
NAVY = (37, 50, 74, 255)
SLATE = (91, 107, 123, 255)
RED = (214, 69, 69, 255)
GREEN = (52, 199, 89, 255)
WHITE = (255, 255, 255, 255)


def canvas():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def save(img, name):
    img = img.resize((OUT, OUT), Image.LANCZOS)
    img.save(DEST / name, "PNG")


def add_chat():
    img = canvas()
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((10, 14, 86, 66), radius=16, fill=ORANGE)
    d.polygon([(28, 62), (28, 88), (50, 62)], fill=ORANGE)
    d.rounded_rectangle((35, 35, 61, 45), radius=5, fill=WHITE)
    d.rounded_rectangle((43, 27, 53, 53), radius=5, fill=WHITE)
    save(img, "tb_addchat.png")


def groups():
    img = canvas()
    d = ImageDraw.Draw(img)
    # back person (teal)
    d.ellipse((50, 16, 82, 48), fill=TEAL)
    d.rounded_rectangle((42, 48, 88, 86), radius=16, fill=TEAL)
    # front person (blue)
    d.ellipse((14, 12, 50, 48), fill=BLUE)
    d.rounded_rectangle((6, 50, 58, 86), radius=18, fill=BLUE)
    save(img, "tb_groups.png")


def contacts():
    img = canvas()
    d = ImageDraw.Draw(img)
    d.ellipse((30, 10, 66, 46), fill=BLUE)
    d.rounded_rectangle((14, 48, 82, 88), radius=22, fill=BLUE)
    save(img, "tb_contacts.png")


def servers():
    img = canvas()
    d = ImageDraw.Draw(img)
    for i, color in enumerate((TEAL_DARK, TEAL, TEAL_DARK)):
        top = 12 + i * 26
        d.rounded_rectangle((10, top, 86, top + 18), radius=5, fill=color)
        d.ellipse((70, top + 5, 80, top + 15), fill=GREEN if i == 0 else WHITE)
    save(img, "tb_servers.png")


def my_qr():
    # Black-and-white only, as the QR code itself.
    img = canvas()
    d = ImageDraw.Draw(img)
    black = (0, 0, 0, 255)
    for x, y in ((10, 10), (52, 10), (10, 52)):
        d.rectangle((x, y, x + 32, y + 32), fill=black)
        d.rectangle((x + 7, y + 7, x + 25, y + 25), fill=WHITE)
        d.rectangle((x + 12, y + 12, x + 20, y + 20), fill=black)
    # QR modules
    d.rectangle((52, 52, 62, 62), fill=black)
    d.rectangle((68, 52, 78, 62), fill=black)
    d.rectangle((82, 52, 86, 62), fill=black)
    d.rectangle((52, 68, 62, 78), fill=black)
    d.rectangle((68, 68, 78, 78), fill=black)
    d.rectangle((82, 68, 86, 78), fill=black)
    d.rectangle((52, 82, 62, 86), fill=black)
    d.rectangle((68, 82, 78, 86), fill=black)
    save(img, "tb_myqr.png")


def gear_points(cx, cy, r_out, r_in, teeth, tooth_w):
    pts = []
    step = 360.0 / teeth
    for i in range(teeth):
        a = radians(i * step)
        half = radians(tooth_w / 2)
        for ang, r in ((a - half, r_out), (a + half, r_out), (a + half + radians(4), r_in),
                       (a + step - half - radians(4), r_in)):
            pts.append((cx + r * cos(ang), cy + r * sin(ang)))
    return pts


def settings():
    img = canvas()
    d = ImageDraw.Draw(img)
    d.polygon(gear_points(48, 48, 44, 32, 8, 13), fill=SLATE)
    d.ellipse((30, 30, 66, 66), fill=WHITE)
    d.ellipse((39, 39, 57, 57), fill=ORANGE)
    save(img, "tb_settings.png")


def logout():
    img = canvas()
    d = ImageDraw.Draw(img)
    # door (left, open frame)
    d.rounded_rectangle((10, 12, 46, 84), radius=6, fill=RED)
    d.rounded_rectangle((22, 22, 46, 74), radius=4, fill=WHITE)
    # arrow to the right
    d.rounded_rectangle((40, 42, 74, 54), radius=5, fill=RED)
    d.polygon([(68, 30), (90, 48), (68, 66)], fill=RED)
    save(img, "tb_logout.png")


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    add_chat()
    groups()
    contacts()
    servers()
    my_qr()
    settings()
    logout()
    print("generated 7 toolbar icons into", DEST)


if __name__ == "__main__":
    main()
