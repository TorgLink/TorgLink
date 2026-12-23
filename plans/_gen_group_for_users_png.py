# -*- coding: utf-8 -*-
"""Simplified group-flow images for website / social — one PNG per language."""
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
ACCENT_SOFT = (210, 236, 230)
LINE = (180, 205, 200)

# Source language is Russian. Other locales carry an accuracy disclaimer.
LOCALES: dict[str, dict[str, object]] = {
    "ru": {
        "brand_sub": "Как устроена группа — просто",
        "footer": "Сервер только хранит запечатанные копии и не решает за вас. Решение — на вашем устройстве.",
        "cards": [
            ("1", "Вступили в группу", "Устройство запоминает, кто хозяин и кто свои. Это основа доверия."),
            ("2", "Хозяин что-то меняет", "Например, нового админа. Предложение уходит участникам."),
            ("3", "Большинство соглашается", "Если почти все «свои» подтвердили — изменение принимается у каждого у себя."),
            ("4", "Проверка «это правда он»", "Сообщение должно быть подписано ключом человека. Чужие поля скопировать мало."),
            ("5", "Обычный чат проще", "Сообщения в ленте не голосуют всей группой — достаточно, что автор известен и подпись верна."),
            ("6", "Слабый канал (радио)", "Тяжёлые файлы и аватары не гоняем. Приходит заметка: скачать можно через сервер."),
        ],
    },
    "en": {
        "brand_sub": "How a group works — simply",
        "footer": "The server only keeps sealed copies and does not decide for you. The decision is on your device.",
        "cards": [
            ("1", "You join the group", "Your device remembers who the owner is and who belongs. That is the basis of trust."),
            ("2", "The owner changes something", "For example, a new admin. The proposal is sent to members."),
            ("3", "Most members agree", "If almost everyone confirms, each device accepts the change locally."),
            ("4", "Check: is it really them?", "The message must be signed with that person’s key. Copying fields is not enough."),
            ("5", "Everyday chat is simpler", "Feed messages are not voted by the whole group — a known author and a valid signature are enough."),
            ("6", "Slow link (radio)", "We do not send heavy files or avatars. You get a note: download via the server when available."),
        ],
    },
    "es": {
        "brand_sub": "Cómo funciona un grupo — en simple",
        "footer": "El servidor solo guarda copias selladas y no decide por usted. La decisión es en su dispositivo.",
        "cards": [
            ("1", "Entra en el grupo", "El dispositivo recuerda quién es el dueño y quiénes son de confianza. Esa es la base."),
            ("2", "El dueño cambia algo", "Por ejemplo, un nuevo administrador. La propuesta se envía a los miembros."),
            ("3", "La mayoría acepta", "Si casi todos confirman, cada dispositivo acepta el cambio en local."),
            ("4", "Comprobar: ¿es de verdad?", "El mensaje debe firmarse con la clave de esa persona. Copiar campos no basta."),
            ("5", "El chat diario es más simple", "Los mensajes del feed no se votan en grupo: basta un autor conocido y una firma válida."),
            ("6", "Enlace lento (radio)", "No enviamos archivos pesados ni avatares. Llega una nota: descargar por el servidor."),
        ],
    },
    "fr": {
        "brand_sub": "Comment marche un groupe — simplement",
        "footer": "Le serveur ne fait que garder des copies scellées et ne décide pas à votre place. La décision est sur votre appareil.",
        "cards": [
            ("1", "Vous rejoignez le groupe", "L’appareil mémorise qui est le propriétaire et qui fait confiance. C’est la base."),
            ("2", "Le propriétaire change quelque chose", "Par exemple un nouvel admin. La proposition part aux membres."),
            ("3", "La majorité accepte", "Si presque tout le monde confirme, chaque appareil accepte le changement localement."),
            ("4", "Vérifier : est-ce bien lui ?", "Le message doit être signé avec la clé de cette personne. Copier des champs ne suffit pas."),
            ("5", "Le chat courant est plus simple", "Les messages du fil ne sont pas votés par le groupe : un auteur connu et une signature valide suffisent."),
            ("6", "Lien lent (radio)", "Pas de gros fichiers ni d’avatars. Une note arrive : télécharger via le serveur."),
        ],
    },
    "de": {
        "brand_sub": "So funktioniert eine Gruppe — einfach",
        "footer": "Der Server speichert nur versiegelte Kopien und entscheidet nicht für Sie. Die Entscheidung liegt auf Ihrem Gerät.",
        "cards": [
            ("1", "Sie treten der Gruppe bei", "Das Gerät merkt sich, wer Eigentümer ist und wer dazugehört. Das ist die Vertrauensbasis."),
            ("2", "Der Eigentümer ändert etwas", "Zum Beispiel einen neuen Admin. Der Vorschlag geht an die Mitglieder."),
            ("3", "Die Mehrheit stimmt zu", "Wenn fast alle bestätigen, übernimmt jedes Gerät die Änderung lokal."),
            ("4", "Prüfung: ist es wirklich die Person?", "Die Nachricht muss mit dem Schlüssel dieser Person signiert sein. Felder kopieren reicht nicht."),
            ("5", "Der Alltagschat ist einfacher", "Beiträge im Feed werden nicht von der ganzen Gruppe abgestimmt — bekannter Absender und gültige Signatur genügen."),
            ("6", "Langsamer Kanal (Funk)", "Keine schweren Dateien und keine Avatare. Es kommt ein Hinweis: Download über den Server."),
        ],
    },
    "zh": {
        "brand_sub": "群组如何运作 — 简单说明",
        "footer": "服务器只保存密封副本，不会替您做决定。决定在您的设备上完成。",
        "cards": [
            ("1", "加入群组", "设备会记住谁是群主、谁是可信成员。这是信任的基础。"),
            ("2", "群主发起变更", "例如新增管理员。提议会发给成员。"),
            ("3", "多数人同意", "如果几乎所有人都确认，每个设备在本地接受该变更。"),
            ("4", "核验：真的是本人吗？", "消息必须用该人的密钥签名。仅复制字段不够。"),
            ("5", "日常聊天更简单", "动态消息不需要全员投票——认识作者且签名有效即可。"),
            ("6", "慢速链路（无线电）", "不传输大文件和头像。只会收到提示：可通过服务器下载。"),
        ],
    },
}


def font(size: int, bold: bool = False, *, cjk: bool = False) -> ImageFont.ImageFont:
    if cjk:
        cjk_paths = [
            "C:/Windows/Fonts/msyh.ttc",
            "C:/Windows/Fonts/msyhbd.ttc" if bold else "C:/Windows/Fonts/msyh.ttc",
            "C:/Windows/Fonts/simhei.ttf",
            "C:/Windows/Fonts/simsun.ttc",
        ]
        for p in cjk_paths:
            try:
                return ImageFont.truetype(p, size=size)
            except OSError:
                continue
    paths = [
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
    ]
    for p in paths:
        try:
            return ImageFont.truetype(p, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def wrap(draw: ImageDraw.ImageDraw, text: str, fnt: ImageFont.ImageFont, max_width: int) -> list[str]:
    # CJK often has no spaces — wrap by characters when needed.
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


def draw_card(
    draw: ImageDraw.ImageDraw,
    xy: tuple[int, int, int, int],
    num: str,
    title: str,
    body: str,
    title_f: ImageFont.ImageFont,
    body_f: ImageFont.ImageFont,
    num_f: ImageFont.ImageFont,
) -> None:
    x0, y0, x1, y1 = xy
    draw.rounded_rectangle(xy, radius=18, fill=CARD, outline=LINE, width=2)
    bx0, by0 = x0 + 16, y0 + 16
    draw.ellipse((bx0, by0, bx0 + 36, by0 + 36), fill=ACCENT)
    tw = draw.textlength(num, font=num_f)
    draw.text((bx0 + (36 - tw) / 2, by0 + 4), num, font=num_f, fill=(255, 255, 255))
    # title may wrap once
    title_lines = wrap(draw, title, title_f, x1 - x0 - 72)
    ty = y0 + 18
    for line in title_lines[:2]:
        draw.text((x0 + 64, ty), line, font=title_f, fill=INK)
        ty += 22
    y = max(y0 + 58, ty + 6)
    for line in wrap(draw, body, body_f, x1 - x0 - 32):
        if y > y1 - 24:
            break
        draw.text((x0 + 18, y), line, font=body_f, fill=MUTED)
        y += 20


def render_locale(lang: str, data: dict[str, object]) -> Path:
    cjk = lang == "zh"
    img = Image.new("RGB", (W, H), BG_BOT)
    draw = ImageDraw.Draw(img)

    for y in range(0, 150):
        t = y / 150
        r = int(BG_TOP[0] * (1 - t) + BG_BOT[0] * t)
        g = int(BG_TOP[1] * (1 - t) + BG_BOT[1] * t)
        b = int(BG_TOP[2] * (1 - t) + BG_BOT[2] * t)
        draw.line((0, y, W, y), fill=(r, g, b))

    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    od.ellipse((-80, -60, 220, 200), fill=(255, 255, 255, 28))
    od.ellipse((980, -40, 1280, 220), fill=(255, 255, 255, 20))
    img = Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")
    draw = ImageDraw.Draw(img)

    title_f = font(34, bold=True, cjk=cjk)
    sub_f = font(16, cjk=cjk)
    card_title = font(16, bold=True, cjk=cjk)
    card_body = font(13, cjk=cjk)
    num_f = font(16, bold=True)
    foot_f = font(12, cjk=cjk)
    disc_f = font(11, cjk=cjk)

    logo_x = 36
    if LOGO.is_file():
        logo = Image.open(LOGO).convert("RGBA")
        logo.thumbnail((56, 56), Image.Resampling.LANCZOS)
        img.paste(logo, (36, 28), logo)
        logo_x = 36 + logo.width + 14

    draw.text((logo_x, 28), "TorgLink", font=title_f, fill=(255, 255, 255))
    draw.text((logo_x, 72), str(data["brand_sub"]), font=sub_f, fill=(220, 240, 236))

    # Translation note only for Chinese, always in English.
    if lang == "zh":
        label = "Translation may be imperfect."
        pad_x, pad_y = 10, 6
        tw = draw.textlength(label, font=disc_f)
        bx1 = W - 28
        bx0, by0 = int(bx1 - tw - pad_x * 2), 22
        draw.rounded_rectangle((bx0, by0, bx1, by0 + 28), radius=8, fill=(236, 248, 245), outline=(160, 190, 180))
        draw.text((bx0 + pad_x, by0 + pad_y), label, font=disc_f, fill=(90, 110, 108))

    gap = 18
    margin = 28
    card_w = (W - margin * 2 - gap * 2) // 3
    card_h = 168
    top1 = 120
    top2 = top1 + card_h + gap

    cards = data["cards"]  # type: ignore[assignment]
    assert isinstance(cards, list)
    positions = []
    for i in range(3):
        x0 = margin + i * (card_w + gap)
        positions.append((x0, top1, x0 + card_w, top1 + card_h))
    for i in range(3):
        x0 = margin + i * (card_w + gap)
        positions.append((x0, top2, x0 + card_w, top2 + card_h))

    for pos, (num, title, body) in zip(positions, cards):
        draw_card(draw, pos, num, title, body, card_title, card_body, num_f)

    fy = H - 58
    draw.rounded_rectangle((margin, fy, W - margin, H - 18), radius=12, fill=ACCENT_SOFT, outline=LINE, width=1)
    foot = str(data["footer"])
    # shrink footer if needed
    lines = wrap(draw, foot, foot_f, W - margin * 2 - 40)
    y = fy + (10 if len(lines) == 1 else 6)
    for line in lines[:2]:
        draw.text((margin + 16, y), line, font=foot_f, fill=MUTED)
        y += 18

    # language code watermark
    draw.text((W - 52, H - 16), lang.upper(), font=font(10, bold=True), fill=(140, 165, 160))

    out = OUT_DIR / f"group-for-users-{lang}.png"
    img.save(out, format="PNG", optimize=True)
    return out


def main() -> list[Path]:
    paths: list[Path] = []
    for lang, data in LOCALES.items():
        paths.append(render_locale(lang, data))
    # keep legacy filename as Russian copy for convenience
    ru = OUT_DIR / "group-for-users-ru.png"
    legacy = OUT_DIR / "group-for-users.png"
    if ru.is_file():
        legacy.write_bytes(ru.read_bytes())
        paths.append(legacy)
    return paths


if __name__ == "__main__":
    for p in main():
        print(p, p.stat().st_size)
