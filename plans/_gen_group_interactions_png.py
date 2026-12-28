# -*- coding: utf-8 -*-
"""Simplified group interaction diagram for website / social — one PNG per language."""
from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

OUT_DIR = Path(__file__).resolve().parent
LOGO = Path(__file__).resolve().parents[1] / "logo" / "logo_128.png"

W, H = 1200, 630
BG_TOP = (18, 72, 68)
BG_BOT = (232, 244, 241)
CARD = (255, 255, 255)
INK = (22, 36, 40)
MUTED = (70, 95, 98)
ACCENT = (16, 140, 120)
ACCENT2 = (40, 110, 150)
SOFT = (210, 236, 230)
SOFT2 = (220, 232, 242)
LINE = (180, 205, 200)
ARROW = (16, 120, 105)

LOCALES: dict[str, dict[str, object]] = {
    "ru": {
        "brand_sub": "Диаграмма взаимодействий в группе",
        "actors": [
            ("Хозяин /\nадмин", ACCENT),
            ("Участники\nгруппы", ACCENT2),
            ("Ваше\nустройство", (90, 120, 90)),
            ("Сервер\n(склад)", (120, 110, 80)),
        ],
        "flows": [
            ("A", "Подписанное предложение об изменении прав или состава"),
            ("B", "Участники проверяют подпись и подтверждают (большинство)"),
            ("C", "Каждое устройство само принимает изменение у себя"),
            ("D", "Обычные сообщения в чат — только проверка автора и подписи"),
            ("E", "Сервер по желанию хранит запечатанные копии, не голосует"),
            ("F", "По слабому радио — без тяжёлых файлов, только короткие заметки"),
        ],
        "legend": "Стрелки = обмен. Решение всегда на устройстве участника.",
    },
    "en": {
        "brand_sub": "Group interaction diagram",
        "actors": [
            ("Owner /\nadmin", ACCENT),
            ("Group\nmembers", ACCENT2),
            ("Your\ndevice", (90, 120, 90)),
            ("Server\n(store)", (120, 110, 80)),
        ],
        "flows": [
            ("A", "Signed proposal to change rights or membership"),
            ("B", "Members verify the signature and confirm (majority)"),
            ("C", "Each device accepts the change locally on its own"),
            ("D", "Everyday chat messages — only author + signature check"),
            ("E", "Server may keep sealed copies; it does not vote"),
            ("F", "On slow radio — no heavy files, only short notes"),
        ],
        "legend": "Arrows = exchange. The decision is always on the member’s device.",
    },
    "es": {
        "brand_sub": "Diagrama de interacciones del grupo",
        "actors": [
            ("Dueño /\nadmin", ACCENT),
            ("Miembros\ndel grupo", ACCENT2),
            ("Su\ndispositivo", (90, 120, 90)),
            ("Servidor\n(almacén)", (120, 110, 80)),
        ],
        "flows": [
            ("A", "Propuesta firmada para cambiar derechos o miembros"),
            ("B", "Los miembros verifican la firma y confirman (mayoría)"),
            ("C", "Cada dispositivo acepta el cambio en local"),
            ("D", "Mensajes del chat — solo comprobar autor y firma"),
            ("E", "El servidor puede guardar copias selladas; no vota"),
            ("F", "En radio lenta — sin archivos pesados, solo notas cortas"),
        ],
        "legend": "Flechas = intercambio. La decisión siempre está en el dispositivo.",
    },
    "fr": {
        "brand_sub": "Diagramme d’interactions du groupe",
        "actors": [
            ("Propriétaire\n/ admin", ACCENT),
            ("Membres\ndu groupe", ACCENT2),
            ("Votre\nappareil", (90, 120, 90)),
            ("Serveur\n(dépôt)", (120, 110, 80)),
        ],
        "flows": [
            ("A", "Proposition signée pour changer droits ou composition"),
            ("B", "Les membres vérifient la signature et confirment (majorité)"),
            ("C", "Chaque appareil accepte le changement localement"),
            ("D", "Messages du chat — seulement auteur + signature"),
            ("E", "Le serveur peut garder des copies scellées ; il ne vote pas"),
            ("F", "Sur radio lente — pas de gros fichiers, seulement de courtes notes"),
        ],
        "legend": "Flèches = échanges. La décision est toujours sur l’appareil.",
    },
    "de": {
        "brand_sub": "Interaktionsdiagramm der Gruppe",
        "actors": [
            ("Eigentümer\n/ Admin", ACCENT),
            ("Gruppen-\nmitglieder", ACCENT2),
            ("Ihr\nGerät", (90, 120, 90)),
            ("Server\n(Lager)", (120, 110, 80)),
        ],
        "flows": [
            ("A", "Signierter Vorschlag zu Rechten oder Mitgliedschaft"),
            ("B", "Mitglieder prüfen die Signatur und bestätigen (Mehrheit)"),
            ("C", "Jedes Gerät übernimmt die Änderung lokal selbst"),
            ("D", "Alltags-Chat — nur Absender und Signatur prüfen"),
            ("E", "Server kann versiegelte Kopien speichern; er stimmt nicht ab"),
            ("F", "Bei langsamem Funk — keine schweren Dateien, nur kurze Hinweise"),
        ],
        "legend": "Pfeile = Austausch. Die Entscheidung liegt immer auf dem Gerät.",
    },
    "zh": {
        "brand_sub": "群组交互示意",
        "actors": [
            ("群主 /\n管理员", ACCENT),
            ("群成员", ACCENT2),
            ("您的\n设备", (90, 120, 90)),
            ("服务器\n（仓库）", (120, 110, 80)),
        ],
        "flows": [
            ("A", "带签名的权限或成员变更提议"),
            ("B", "成员核验签名并确认（多数）"),
            ("C", "每台设备在本地自行接受变更"),
            ("D", "日常聊天消息 — 只核验作者与签名"),
            ("E", "服务器可保存密封副本，但不参与表决"),
            ("F", "慢速无线电 — 不大文件，只有短提示"),
        ],
        "legend": "箭头 = 交互。决定始终在成员设备上完成。",
    },
}


def font(size: int, bold: bool = False, *, cjk: bool = False) -> ImageFont.ImageFont:
    if cjk:
        for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf", "C:/Windows/Fonts/simsun.ttc"):
            try:
                return ImageFont.truetype(p, size=size)
            except OSError:
                continue
    for p in (
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
    ):
        try:
            return ImageFont.truetype(p, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def wrap(draw: ImageDraw.ImageDraw, text: str, fnt: ImageFont.ImageFont, max_width: int) -> list[str]:
    if " " not in text and any("\u4e00" <= ch <= "\u9fff" for ch in text):
        lines: list[str] = []
        cur = ""
        for ch in text:
            trial = cur + ch
            if draw.textlength(trial, font=fnt) <= max_width:
                cur = trial
            else:
                if cur:
                    lines.append(cur)
                cur = ch
        if cur:
            lines.append(cur)
        return lines or [text]
    words = text.split()
    lines = []
    cur = ""
    for w in words:
        trial = w if not cur else f"{cur} {w}"
        if draw.textlength(trial, font=fnt) <= max_width:
            cur = trial
        else:
            if cur:
                lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    return lines or [text]


def actor_box(draw, cx, cy, w, h, label: str, color, fnt):
    x0, y0 = cx - w // 2, cy - h // 2
    draw.rounded_rectangle((x0, y0, x0 + w, y0 + h), radius=14, fill=CARD, outline=color, width=3)
    draw.ellipse((x0 + 12, y0 + h // 2 - 10, x0 + 32, y0 + h // 2 + 10), fill=color)
    lines = label.split("\n")
    ty = y0 + h // 2 - (len(lines) * 16) // 2
    for line in lines:
        tw = draw.textlength(line, font=fnt)
        draw.text((x0 + (w - tw) / 2 + 8, ty), line, font=fnt, fill=INK)
        ty += 18
    return x0, y0, x0 + w, y0 + h


def arrow_h(draw, x1, y, x2, color=ARROW):
    draw.line((x1, y, x2, y), fill=color, width=3)
    d = 1 if x2 > x1 else -1
    draw.polygon([(x2, y), (x2 - 10 * d, y - 6), (x2 - 10 * d, y + 6)], fill=color)


def arrow_v(draw, x, y1, y2, color=ARROW):
    draw.line((x, y1, x, y2), fill=color, width=3)
    d = 1 if y2 > y1 else -1
    draw.polygon([(x, y2), (x - 6, y2 - 10 * d), (x + 6, y2 - 10 * d)], fill=color)


def render_locale(lang: str, data: dict[str, object]) -> Path:
    cjk = lang == "zh"
    img = Image.new("RGB", (W, H), BG_BOT)
    draw = ImageDraw.Draw(img)
    for y in range(0, 130):
        t = y / 130
        r = int(BG_TOP[0] * (1 - t) + BG_BOT[0] * t)
        g = int(BG_TOP[1] * (1 - t) + BG_BOT[1] * t)
        b = int(BG_TOP[2] * (1 - t) + BG_BOT[2] * t)
        draw.line((0, y, W, y), fill=(r, g, b))

    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    od.ellipse((-60, -40, 200, 180), fill=(255, 255, 255, 24))
    img = Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(img)

    title_f = font(30, bold=True, cjk=cjk)
    sub_f = font(15, cjk=cjk)
    actor_f = font(13, bold=True, cjk=cjk)
    flow_f = font(13, cjk=cjk)
    letter_f = font(14, bold=True)
    foot_f = font(12, cjk=cjk)
    disc_f = font(11, cjk=cjk)

    logo_x = 36
    if LOGO.is_file():
        logo = Image.open(LOGO).convert("RGBA")
        logo.thumbnail((52, 52), Image.Resampling.LANCZOS)
        img.paste(logo, (36, 24), logo)
        logo_x = 36 + logo.width + 12

    draw.text((logo_x, 24), "TorgLink", font=title_f, fill=(255, 255, 255))
    draw.text((logo_x, 64), str(data["brand_sub"]), font=sub_f, fill=(220, 240, 236))

    if lang == "zh":
        label = "Translation may be imperfect."
        tw = draw.textlength(label, font=disc_f)
        bx1 = W - 28
        bx0 = int(bx1 - tw - 20)
        draw.rounded_rectangle((bx0, 20, bx1, 48), radius=8, fill=(236, 248, 245), outline=(160, 190, 180))
        draw.text((bx0 + 10, 26), label, font=disc_f, fill=(90, 110, 108))

    # Actors row
    actors = data["actors"]  # type: ignore[assignment]
    assert isinstance(actors, list)
    xs = [150, 420, 720, 1020]
    cy = 175
    boxes = []
    for cx, (label, color) in zip(xs, actors):
        boxes.append(actor_box(draw, cx, cy, 170, 70, label, color, actor_f))

    # Connecting path under actors
    arrow_h(draw, boxes[0][2] + 4, cy, boxes[1][0] - 4)
    arrow_h(draw, boxes[1][2] + 4, cy, boxes[2][0] - 4)
    # dashed-like to server (passive)
    for x in range(boxes[2][2] + 8, boxes[3][0] - 8, 14):
        draw.line((x, cy, min(x + 8, boxes[3][0] - 8), cy), fill=(150, 140, 100), width=3)
    arrow_h(draw, boxes[3][0] - 18, cy, boxes[3][0] - 4, color=(150, 140, 100))

    # Flow cards 2×3
    flows = data["flows"]  # type: ignore[assignment]
    assert isinstance(flows, list)
    margin, gap = 28, 14
    card_w = (W - margin * 2 - gap * 2) // 3
    card_h = 92
    top = 250
    for i, (letter, text) in enumerate(flows):
        col, row = i % 3, i // 3
        x0 = margin + col * (card_w + gap)
        y0 = top + row * (card_h + gap)
        fill = SOFT if i < 3 else SOFT2
        draw.rounded_rectangle((x0, y0, x0 + card_w, y0 + card_h), radius=14, fill=fill, outline=LINE, width=2)
        draw.ellipse((x0 + 12, y0 + 12, x0 + 40, y0 + 40), fill=ACCENT if i < 3 else ACCENT2)
        lw = draw.textlength(letter, font=letter_f)
        draw.text((x0 + 12 + (28 - lw) / 2, y0 + 16), letter, font=letter_f, fill=(255, 255, 255))
        ty = y0 + 14
        for line in wrap(draw, text, flow_f, card_w - 60):
            draw.text((x0 + 50, ty), line, font=flow_f, fill=INK)
            ty += 18
            if ty > y0 + card_h - 16:
                break

    # footer
    fy = H - 52
    draw.rounded_rectangle((margin, fy, W - margin, H - 16), radius=12, fill=SOFT, outline=LINE, width=1)
    legend = str(data["legend"])
    for i, line in enumerate(wrap(draw, legend, foot_f, W - margin * 2 - 40)[:2]):
        draw.text((margin + 16, fy + 10 + i * 16), line, font=foot_f, fill=MUTED)
    draw.text((W - 52, H - 14), lang.upper(), font=font(10, bold=True), fill=(140, 165, 160))

    out = OUT_DIR / f"group-interactions-{lang}.png"
    img.save(out, format="PNG", optimize=True)
    return out


def main() -> list[Path]:
    paths = [render_locale(lang, data) for lang, data in LOCALES.items()]
    ru = OUT_DIR / "group-interactions-ru.png"
    legacy = OUT_DIR / "group-interactions.png"
    if ru.is_file():
        legacy.write_bytes(ru.read_bytes())
        paths.append(legacy)
    return paths


if __name__ == "__main__":
    for p in main():
        print(p, p.stat().st_size)
