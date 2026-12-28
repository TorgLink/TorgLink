# -*- coding: utf-8 -*-
"""Render group-support relationship diagram to plans/group-support-schema.png."""
from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent / "group-support-schema.png"
W, H = 1600, 1240
BG = (252, 252, 250)
INK = (30, 40, 55)
MUTED = (70, 85, 105)


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    candidates = [
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
        "C:/Windows/Fonts/calibrib.ttf" if bold else "C:/Windows/Fonts/calibri.ttf",
    ]
    for path in candidates:
        try:
            return ImageFont.truetype(path, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def box(
    draw: ImageDraw.ImageDraw,
    xy: tuple[int, int, int, int],
    fill: tuple[int, int, int],
    outline: tuple[int, int, int],
    title: str,
    lines: list[str],
    title_font: ImageFont.ImageFont,
    body_font: ImageFont.ImageFont,
    note_font: ImageFont.ImageFont | None = None,
) -> None:
    x0, y0, x1, y1 = xy
    draw.rounded_rectangle(xy, radius=10, fill=fill, outline=outline, width=2)
    y = y0 + 12
    draw.text((x0 + 14, y), title, font=title_font, fill=outline)
    y += 28
    draw.line((x0 + 12, y, x1 - 12, y), fill=outline, width=1)
    y += 10
    for line in lines:
        is_note = line.startswith("  ") or line.startswith("(")
        f = note_font or body_font if is_note else body_font
        color = MUTED if is_note else INK
        draw.text((x0 + 14, y), line, font=f, fill=color)
        y += 22 if not is_note else 20


def arrow(draw: ImageDraw.ImageDraw, x1: int, y1: int, x2: int, y2: int, color: tuple[int, int, int], label: str = "") -> None:
    draw.line((x1, y1, x2, y2), fill=color, width=3)
    # simple arrow head
    if abs(x2 - x1) >= abs(y2 - y1):
        # horizontal
        direction = 1 if x2 > x1 else -1
        draw.polygon(
            [(x2, y2), (x2 - 12 * direction, y2 - 7), (x2 - 12 * direction, y2 + 7)],
            fill=color,
        )
    else:
        direction = 1 if y2 > y1 else -1
        draw.polygon(
            [(x2, y2), (x2 - 7, y2 - 12 * direction), (x2 + 7, y2 - 12 * direction)],
            fill=color,
        )
    if label:
        mx, my = (x1 + x2) // 2 + 8, (y1 + y2) // 2 - 18
        draw.rectangle((mx - 4, my - 2, mx + 28, my + 20), fill=(255, 242, 204), outline=(191, 143, 0))
        draw.text((mx, my), label, font=font(14, bold=True), fill=(120, 70, 0))


def main() -> Path:
    img = Image.new("RGB", (W, H), BG)
    draw = ImageDraw.Draw(img)
    title_f = font(18, bold=True)
    body_f = font(15)
    note_f = font(13)
    head_f = font(26, bold=True)

    draw.text((40, 24), "Поддержка групп — схема связей", font=head_f, fill=INK)
    draw.text(
        (40, 62),
        "Change Request / Группа / Актуальное состояние / Члены · FK · хозяин · Role+Status · BanReason",
        font=note_f,
        fill=MUTED,
    )

    # Left column
    box(
        draw,
        (40, 100, 420, 310),
        (214, 227, 240),
        (47, 84, 150),
        "Админ группы · Change Request",
        [
            "ChangeRequestId  (не используется)",
            "ChangeType",
            "ChangeData: byte[]",
            "Fingerprint",
        ],
        title_f,
        body_f,
        note_f,
    )
    box(
        draw,
        (40, 330, 420, 640),
        (226, 239, 218),
        (84, 130, 53),
        "Типы изменений (ChangeType)",
        [
            "ChangeOwner  AddAdmin  RemoveAdmin",
            "SetName  SetAvatar  SetAttachmentPolicy",
            "ApproveMember  AddMember  (Leave = TECH, не CR)",
            "ExcludeMember  BanMember  UnbanMember",
        ],
        title_f,
        body_f,
    )
    box(
        draw,
        (40, 660, 420, 800),
        (255, 242, 204),
        (191, 143, 0),
        "Только хозяин группы",
        ["ChangeOwner  AddAdmin  RemoveAdmin", "SetName  SetAvatar  SetAttachmentPolicy"],
        title_f,
        body_f,
    )

    # Group + members
    box(
        draw,
        (480, 100, 900, 360),
        (214, 227, 240),
        (47, 84, 150),
        "Группа",
        [
            "Id  (GUID)",
            "Name",
            "Status → Active / Non-Active",
            "Description",
            "Avatar",
            "OwnerNetworkId",
        ],
        title_f,
        body_f,
    )
    box(
        draw,
        (960, 100, 1400, 360),
        (214, 227, 240),
        (47, 84, 150),
        "Члены группы",
        [
            "NetworkId",
            "NickName",
            "Avatar",
            "isBot  (не в кворуме)",
            "Role  Owner | Admin | Member",
            "Status  Active | Banned | …",
            "GroupId",
        ],
        title_f,
        body_f,
    )

    # Actual state
    box(
        draw,
        (480, 420, 1060, 780),
        (214, 227, 240),
        (47, 84, 150),
        "Актуальное состояние",
        [
            "GroupId",
            "NetworkId  (автор сообщения / источник)",
            "  ServerId — пока вычеркнут из логики сообщений",
            "TimestampUTC  (±5 мин окно перекоса)",
            "Fingerprint  (с NetworkId)",
            "Avatar  (ID; по mesh LoRa не передаётся)",
        ],
        title_f,
        body_f,
        note_f,
    )

    # Runtime
    box(
        draw,
        (1120, 420, 1400, 620),
        (252, 228, 214),
        (198, 89, 17),
        "Исполняемая среда",
        [".NET Core", "JS Core", "→ проверено"],
        title_f,
        body_f,
        note_f,
    )

    # Arrows
    arrow(draw, 230, 310, 230, 330, (84, 130, 53))  # CR -> types
    arrow(draw, 690, 360, 690, 420, (192, 0, 0), "FK")  # Group -> Actual
    arrow(draw, 900, 230, 960, 230, (192, 0, 0), "FK")  # Group -> Members

    draw.text(
        (40, 815),
        "Красные стрелки — FK (Group.Id → Actual.GroupId, Group ↔ Members.GroupId).",
        font=note_f,
        fill=MUTED,
    )
    draw.text(
        (40, 838),
        "Серверы пассивны (шифрокопии, без состава). Кворум и применение — на клиенте. Сообщения — без кворума, только локальная сверка.",
        font=note_f,
        fill=MUTED,
    )
    draw.text(
        (40, 861),
        "Файл: plans/group-support-schema.png",
        font=note_f,
        fill=MUTED,
    )

    # Legend strip
    draw.rounded_rectangle((40, 890, 1560, 1200), radius=10, fill=(245, 247, 250), outline=(180, 190, 205), width=1)
    draw.text((60, 905), "Краткая легенда (согласовано)", font=title_f, fill=INK)
    legend = [
        "• Кворум CR: N — NetworkId людей с ≥1 принятым пингом за 24 ч (боты вне) без инициатора — 0 авто; 1–2 → 100%; ≥3 → floor(N×0.75).",
        "• Любой запрос: NetworkId + fingerprint + подпись; без подписи — отказ. Антиповтор: id, UTC ±5 мин.",
        "• Banned админ: нет MSG, нет голоса, нет админских CR до Unban. BanReasonCode 0–15; причину видят члены Role=Member+.",
        "• Догон Actual State: сервер → UDP → Bluetooth → LoRa. TTL сервера: State ≤ 6 мес.; лента Add/Edit/Delete ≤ 1 суток.",
        "• Mesh LoRa: без аватаров и бинарных тел; stub + скачать через сервер. Sender keys (chain key на отправителя) на клиентах, не на сервере.",
        "• Mesh: только unicast. Sender keys на клиентах. Опрос §16 закрыт — см. закрытые вопросы в ODT / план §2.",
    ]
    y = 940
    for line in legend:
        draw.text((60, y), line, font=note_f, fill=MUTED)
        y += 28

    img.save(OUT, format="PNG", optimize=True)
    return OUT


if __name__ == "__main__":
    print(main())
