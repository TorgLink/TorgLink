# -*- coding: utf-8 -*-
"""Detailed group interaction diagram for professionals — one PNG per language."""
from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

OUT_DIR = Path(__file__).resolve().parent
LOGO = Path(__file__).resolve().parents[1] / "logo" / "logo_128.png"

W, H = 1400, 1000
BG = (246, 249, 248)
HDR = (18, 72, 68)
INK = (22, 36, 40)
MUTED = (70, 95, 98)
LINE = (170, 190, 185)
ACCENT = (16, 140, 120)
BLUE = (40, 110, 150)
AMBER = (160, 110, 40)
CARD = (255, 255, 255)
SOFT = (230, 242, 238)
SOFTB = (228, 236, 244)
SOFTA = (248, 238, 220)

LOCALES: dict[str, dict[str, object]] = {
    "ru": {
        "title": "Группы ShortP2P / TorgLink — взаимодействия (подробно)",
        "col_headers": ["Роли и каналы", "Change Request + кворум", "Сообщения и Actual State"],
        "left": [
            "Роли: Owner, Admin, Member, Bot (isBot)",
            "Боты могут быть в группе и получать isAdmin",
            "Эталон при join: NetworkId + fingerprint открытого ключа",
            "Каналы опроса (приоритет):",
            "  1) Server  2) UDP  3) Bluetooth  4) LoRa/mesh",
            "Меш без серверов — отдельный контур доставки",
            "Сервер с рейтингом доверия 0.8–1.0:",
            "  пассивный склад шифротекста,",
            "  без ключей, без голоса; выдача сжатых копий",
            "Ключи только у клиентов; расшифровка на клиенте",
        ],
        "mid": [
            "CR: ChangeType + ChangeData + Fingerprint + Signature",
            "ChangeOwner / AddAdmin / RemoveAdmin — только Owner",
            "На узле при приёме CR:",
            "  1) NetworkId ∈ эталон",
            "  2) fingerprint ∈ эталон",
            "  3) verify(Signature, pubkey) — иначе REJECT",
            "Антиповтор: requestId, UTC ∈ ±5 мин, id уникален",
            "Кворум локально, N = голосующие без инициатора:",
            "  N=0 → auto; N∈{1,2} → 100%; N≥3 → floor(N×0.75)",
            "Апрувы копятся локально (+опц. копии на сервере)",
            "После кворума ChangeOwner: новый эталон Owner локально",
        ],
        "right": [
            "Add / Delete / Edit MessageRequest",
            "  MessageId = GUID; без кворума 75%",
            "Рассылка активным + Actual State:",
            "  GroupId, NetworkId=автор, TimestampUTC,",
            "  Fingerprint; ServerId — пока out of scope",
            "Приём: NetworkId+fingerprint+Signature vs база",
            "Лента: max UTC; tie → MessageId (детерм.);",
            "  UTC вне ±5 мин → не в ленту",
            "Mesh LoRa: аватары не шлём; binary body REJECT;",
            "  stub: тип вложения + download via server mode",
            "Алерт компрометации: инициатор=user;",
            "  slow=короткий алерт; thick=txt journal by request",
        ],
        "seq_title": "Потоки (упрощённо)",
        "seq": [
            "Owner──sign(CR)──► Members / Devices ──verify+vote──► local quorum ──apply──► new Actual State / Owner etalon",
            "Member──sign(AddMessage+ActualState)──► peers ──verify──► local timeline (no quorum)",
            "Device ⇢ Server (trust rating ≥0.8): put/get sealed ciphertext only (optional)",
            "LoRa/mesh : control/short notes only; no avatar/binary blobs",
        ],
        "footer": "Планирование / аналитика. Не спецификация wire-формата. См. group-support-schema.odt · TLP-1",
    },
    "en": {
        "title": "ShortP2P / TorgLink groups — interactions (detailed)",
        "col_headers": ["Roles & channels", "Change Request + quorum", "Messages & Actual State"],
        "left": [
            "Roles: Owner, Admin, Member, Bot (isBot)",
            "Bots may join the group and receive isAdmin",
            "Join etalon: NetworkId + public-key fingerprint",
            "Poll channel priority:",
            "  1) Server  2) UDP  3) Bluetooth  4) LoRa/mesh",
            "Mesh without servers is a separate delivery plane",
            "Server with trust rating 0.8–1.0:",
            "  passive ciphertext store,",
            "  no keys, no vote; compressed copy delivery",
            "Keys only on clients; decrypt on client",
        ],
        "mid": [
            "CR: ChangeType + ChangeData + Fingerprint + Signature",
            "ChangeOwner / AddAdmin / RemoveAdmin — Owner only",
            "On CR receive at a node:",
            "  1) NetworkId ∈ etalon",
            "  2) fingerprint ∈ etalon",
            "  3) verify(Signature, pubkey) — else REJECT",
            "Anti-replay: requestId, UTC ∈ ±5 min, unique id",
            "Quorum local, N = voters excluding initiator:",
            "  N=0 → auto; N∈{1,2} → 100%; N≥3 → floor(N×0.75)",
            "Approvals accumulate locally (+opt. server copies)",
            "After ChangeOwner quorum: write new Owner etalon locally",
        ],
        "right": [
            "Add / Delete / Edit MessageRequest",
            "  MessageId = GUID; no 75% quorum",
            "Fan-out to actives + Actual State:",
            "  GroupId, NetworkId=author, TimestampUTC,",
            "  Fingerprint; ServerId deferred",
            "Accept: NetworkId+fingerprint+Signature vs DB",
            "Timeline: max UTC; tie → MessageId (deterministic);",
            "  UTC outside ±5 min → drop from feed",
            "Mesh LoRa: no avatars; binary body REJECT;",
            "  stub: attachment kind + download via server mode",
            "Compromise alert: initiator=user;",
            "  slow=short alert; thick=txt journal on request",
        ],
        "seq_title": "Flows (compact)",
        "seq": [
            "Owner──sign(CR)──► Members / Devices ──verify+vote──► local quorum ──apply──► new Actual State / Owner etalon",
            "Member──sign(AddMessage+ActualState)──► peers ──verify──► local timeline (no quorum)",
            "Device ⇢ Server (trust rating ≥0.8): put/get sealed ciphertext only (optional)",
            "LoRa/mesh : control/short notes only; no avatar/binary blobs",
        ],
        "footer": "Planning / analytics. Not a wire-format spec. See group-support-schema.odt · TLP-1",
    },
    "es": {
        "title": "Grupos ShortP2P / TorgLink — interacciones (detalle)",
        "col_headers": ["Roles y canales", "Change Request + quórum", "Mensajes y Actual State"],
        "left": [
            "Roles: Owner, Admin, Member, Bot (isBot)",
            "Los bots pueden estar en el grupo y recibir isAdmin",
            "Etalón en join: NetworkId + fingerprint de clave pública",
            "Prioridad de canales de sondeo:",
            "  1) Server  2) UDP  3) Bluetooth  4) LoRa/mesh",
            "Mesh sin servidores = plano de entrega aparte",
            "Servidor con rating de confianza 0.8–1.0:",
            "  almacén pasivo de cifrado,",
            "  sin claves, sin voto; copias comprimidas",
            "Claves solo en clientes; descifrado en cliente",
        ],
        "mid": [
            "CR: ChangeType + ChangeData + Fingerprint + Signature",
            "ChangeOwner / AddAdmin / RemoveAdmin — solo Owner",
            "Al recibir CR en un nodo:",
            "  1) NetworkId ∈ etalón",
            "  2) fingerprint ∈ etalón",
            "  3) verify(Signature, pubkey) — si no REJECT",
            "Anti-replay: requestId, UTC ∈ ±5 min, id único",
            "Quórum local, N = votantes sin iniciador:",
            "  N=0 → auto; N∈{1,2} → 100%; N≥3 → floor(N×0.75)",
            "Aprobaciones locales (+opc. copias en servidor)",
            "Tras quórum ChangeOwner: nuevo etalón Owner local",
        ],
        "right": [
            "Add / Delete / Edit MessageRequest",
            "  MessageId = GUID; sin quórum 75%",
            "Difusión a activos + Actual State:",
            "  GroupId, NetworkId=autor, TimestampUTC,",
            "  Fingerprint; ServerId diferido",
            "Aceptar: NetworkId+fingerprint+Signature vs DB",
            "Timeline: max UTC; empate → MessageId;",
            "  UTC fuera de ±5 min → fuera del feed",
            "Mesh LoRa: sin avatares; cuerpo binario REJECT;",
            "  stub: tipo + descarga vía modo servidor",
            "Alerta compromiso: iniciador=user;",
            "  lento=alerta corta; grueso=txt journal a pedido",
        ],
        "seq_title": "Flujos (compacto)",
        "seq": [
            "Owner──sign(CR)──► Members / Devices ──verify+vote──► local quorum ──apply──► new Actual State / Owner etalon",
            "Member──sign(AddMessage+ActualState)──► peers ──verify──► local timeline (no quorum)",
            "Device ⇢ Server (trust rating ≥0.8): put/get sealed ciphertext only (optional)",
            "LoRa/mesh : control/short notes only; no avatar/binary blobs",
        ],
        "footer": "Planificación / analítica. No es especificación wire. Ver group-support-schema.odt · TLP-1",
    },
    "fr": {
        "title": "Groupes ShortP2P / TorgLink — interactions (détail)",
        "col_headers": ["Rôles et canaux", "Change Request + quorum", "Messages et Actual State"],
        "left": [
            "Rôles: Owner, Admin, Member, Bot (isBot)",
            "Les bots peuvent rejoindre le groupe et recevoir isAdmin",
            "Étalon au join: NetworkId + fingerprint clé publique",
            "Priorité des canaux de sondage:",
            "  1) Server  2) UDP  3) Bluetooth  4) LoRa/mesh",
            "Mesh sans serveurs = plan de livraison séparé",
            "Serveur avec rating de confiance 0.8–1.0:",
            "  dépôt passif de chiffrement,",
            "  sans clés, sans vote; copies compressées",
            "Clés côté clients seulement; déchiffrement client",
        ],
        "mid": [
            "CR: ChangeType + ChangeData + Fingerprint + Signature",
            "ChangeOwner / AddAdmin / RemoveAdmin — Owner seul",
            "À la réception d’un CR:",
            "  1) NetworkId ∈ étalon",
            "  2) fingerprint ∈ étalon",
            "  3) verify(Signature, pubkey) — sinon REJECT",
            "Anti-rejeu: requestId, UTC ∈ ±5 min, id unique",
            "Quorum local, N = votants hors initiateur:",
            "  N=0 → auto; N∈{1,2} → 100%; N≥3 → floor(N×0.75)",
            "Approbations locales (+opt. copies serveur)",
            "Après quorum ChangeOwner: nouvel étalon Owner local",
        ],
        "right": [
            "Add / Delete / Edit MessageRequest",
            "  MessageId = GUID; pas de quorum 75%",
            "Diffusion aux actifs + Actual State:",
            "  GroupId, NetworkId=auteur, TimestampUTC,",
            "  Fingerprint; ServerId reporté",
            "Acceptation: NetworkId+fingerprint+Signature vs DB",
            "Fil: max UTC; égalité → MessageId;",
            "  UTC hors ±5 min → hors fil",
            "Mesh LoRa: pas d’avatars; corps binaire REJECT;",
            "  stub: type + téléchargement via mode serveur",
            "Alerte compromission: initiateur=user;",
            "  lent=alerte courte; dense=txt journal sur demande",
        ],
        "seq_title": "Flux (compact)",
        "seq": [
            "Owner──sign(CR)──► Members / Devices ──verify+vote──► local quorum ──apply──► new Actual State / Owner etalon",
            "Member──sign(AddMessage+ActualState)──► peers ──verify──► local timeline (no quorum)",
            "Device ⇢ Server (trust rating ≥0.8): put/get sealed ciphertext only (optional)",
            "LoRa/mesh : control/short notes only; no avatar/binary blobs",
        ],
        "footer": "Planification / analytique. Pas une spec wire. Voir group-support-schema.odt · TLP-1",
    },
    "de": {
        "title": "ShortP2P / TorgLink-Gruppen — Interaktionen (detail)",
        "col_headers": ["Rollen & Kanäle", "Change Request + Quorum", "Nachrichten & Actual State"],
        "left": [
            "Rollen: Owner, Admin, Member, Bot (isBot)",
            "Bots können in der Gruppe sein und isAdmin erhalten",
            "Etalon beim Join: NetworkId + Fingerprint des Public Keys",
            "Kanalpriorität beim Abfragen:",
            "  1) Server  2) UDP  3) Bluetooth  4) LoRa/mesh",
            "Mesh ohne Server = eigene Delivery-Ebene",
            "Server mit Trust-Rating 0.8–1.0:",
            "  passiver Ciphertext-Speicher,",
            "  keine Keys, keine Stimme; komprimierte Kopien",
            "Keys nur auf Clients; Entschlüsselung lokal",
        ],
        "mid": [
            "CR: ChangeType + ChangeData + Fingerprint + Signature",
            "ChangeOwner / AddAdmin / RemoveAdmin — nur Owner",
            "Beim Empfang eines CR:",
            "  1) NetworkId ∈ Etalon",
            "  2) fingerprint ∈ Etalon",
            "  3) verify(Signature, pubkey) — sonst REJECT",
            "Anti-Replay: requestId, UTC ∈ ±5 min, eindeutige id",
            "Quorum lokal, N = Stimmberechtigte ohne Initiator:",
            "  N=0 → auto; N∈{1,2} → 100%; N≥3 → floor(N×0.75)",
            "Freigaben lokal (+opt. Serverkopien)",
            "Nach ChangeOwner-Quorum: neuer Owner-Etalon lokal",
        ],
        "right": [
            "Add / Delete / Edit MessageRequest",
            "  MessageId = GUID; kein 75%-Quorum",
            "Fan-out an Aktive + Actual State:",
            "  GroupId, NetworkId=Autor, TimestampUTC,",
            "  Fingerprint; ServerId zurückgestellt",
            "Annahme: NetworkId+fingerprint+Signature vs DB",
            "Timeline: max UTC; Gleichstand → MessageId;",
            "  UTC außerhalb ±5 min → nicht in den Feed",
            "Mesh LoRa: keine Avatare; Binary-Body REJECT;",
            "  Stub: Typ + Download im Servermodus",
            "Kompromittierungs-Alert: Initiator=user;",
            "  langsam=kurzer Alert; dick=txt-Journal auf Anfrage",
        ],
        "seq_title": "Flüsse (kompakt)",
        "seq": [
            "Owner──sign(CR)──► Members / Devices ──verify+vote──► local quorum ──apply──► new Actual State / Owner etalon",
            "Member──sign(AddMessage+ActualState)──► peers ──verify──► local timeline (no quorum)",
            "Device ⇢ Server (trust rating ≥0.8): put/get sealed ciphertext only (optional)",
            "LoRa/mesh : control/short notes only; no avatar/binary blobs",
        ],
        "footer": "Planung / Analytik. Keine Wire-Spec. Siehe group-support-schema.odt · TLP-1",
    },
    "zh": {
        "title": "ShortP2P / TorgLink 群组 — 交互（详细）",
        "col_headers": ["角色与通道", "Change Request + 法定人数", "消息与 Actual State"],
        "left": [
            "角色: Owner, Admin, Member, Bot (isBot)",
            "机器人可加入群组并获得 isAdmin",
            "加入时基准: NetworkId + 公钥 fingerprint",
            "轮询通道优先级:",
            "  1) Server  2) UDP  3) Bluetooth  4) LoRa/mesh",
            "无服务器 mesh = 独立投递平面",
            "信任评级 0.8–1.0 的服务器:",
            "  被动密文仓库,",
            "  无密钥、无投票；压缩副本下发",
            "密钥仅在客户端；客户端解密",
        ],
        "mid": [
            "CR: ChangeType + ChangeData + Fingerprint + Signature",
            "ChangeOwner / AddAdmin / RemoveAdmin — 仅 Owner",
            "节点收到 CR 时:",
            "  1) NetworkId ∈ 基准",
            "  2) fingerprint ∈ 基准",
            "  3) verify(Signature, pubkey) — 否则 REJECT",
            "防重放: requestId, UTC ∈ ±5 分钟, id 唯一",
            "法定人数本地, N = 不含发起者的投票方:",
            "  N=0 → 自动; N∈{1,2} → 100%; N≥3 → floor(N×0.75)",
            "批准本地累计（+可选服务器副本）",
            "ChangeOwner 达法定人数后: 本地写入新 Owner 基准",
        ],
        "right": [
            "Add / Delete / Edit MessageRequest",
            "  MessageId = GUID; 无 75% 法定人数",
            "向在线成员扩散 + Actual State:",
            "  GroupId, NetworkId=作者, TimestampUTC,",
            "  Fingerprint; ServerId 暂缓",
            "接受: NetworkId+fingerprint+Signature 对库核验",
            "时间线: 最大 UTC; 平局 → MessageId;",
            "  UTC 超出 ±5 分钟 → 不进动态",
            "Mesh LoRa: 无头像; 二进制正文 REJECT;",
            "  占位: 附件类型 + 经服务器模式下载",
            "泄露告警: 发起者=用户;",
            "  慢链路=短告警; 厚链路=按需 txt 日志摘录",
        ],
        "seq_title": "流程（精简）",
        "seq": [
            "Owner──sign(CR)──► Members / Devices ──verify+vote──► local quorum ──apply──► new Actual State / Owner etalon",
            "Member──sign(AddMessage+ActualState)──► peers ──verify──► local timeline (no quorum)",
            "Device ⇢ Server (trust rating ≥0.8): put/get sealed ciphertext only (optional)",
            "LoRa/mesh : control/short notes only; no avatar/binary blobs",
        ],
        "footer": "规划 / 分析。非线格式规范。见 group-support-schema.odt · TLP-1",
    },
}


def font(size: int, bold: bool = False, *, cjk: bool = False) -> ImageFont.ImageFont:
    if cjk:
        for p in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf"):
            try:
                return ImageFont.truetype(p, size=size)
            except OSError:
                continue
    for p in (
        "C:/Windows/Fonts/consola.ttf",
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
    ):
        try:
            # prefer segoe for UI titles; consola for mono body when bold=False and size small
            if "consola" in p and bold:
                continue
            return ImageFont.truetype(p, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def ui_font(size: int, bold: bool = False, *, cjk: bool = False) -> ImageFont.ImageFont:
    if cjk:
        return font(size, bold, cjk=True)
    for p in (
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
    ):
        try:
            return ImageFont.truetype(p, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def mono_font(size: int, *, cjk: bool = False) -> ImageFont.ImageFont:
    if cjk:
        return font(size, cjk=True)
    for p in ("C:/Windows/Fonts/consola.ttf", "C:/Windows/Fonts/cour.ttf", "C:/Windows/Fonts/segoeui.ttf"):
        try:
            return ImageFont.truetype(p, size=size)
        except OSError:
            continue
    return ImageFont.load_default()


def draw_column(draw, box, header, lines, header_f, body_f, fill):
    x0, y0, x1, y1 = box
    draw.rounded_rectangle(box, radius=14, fill=fill, outline=LINE, width=2)
    draw.rounded_rectangle((x0, y0, x1, y0 + 40), radius=14, fill=HDR)
    # cover bottom radius of header band
    draw.rectangle((x0, y0 + 20, x1, y0 + 40), fill=HDR)
    tw = draw.textlength(header, font=header_f)
    draw.text((x0 + (x1 - x0 - tw) / 2, y0 + 10), header, font=header_f, fill=(255, 255, 255))
    y = y0 + 52
    for line in lines:
        draw.text((x0 + 14, y), line, font=body_f, fill=INK)
        y += 22
        if y > y1 - 16:
            break


def render_locale(lang: str, data: dict[str, object]) -> Path:
    cjk = lang == "zh"
    img = Image.new("RGB", (W, H), BG)
    draw = ImageDraw.Draw(img)

    # header
    draw.rectangle((0, 0, W, 88), fill=HDR)
    logo_x = 28
    if LOGO.is_file():
        logo = Image.open(LOGO).convert("RGBA")
        logo.thumbnail((48, 48), Image.Resampling.LANCZOS)
        img.paste(logo, (28, 20), logo)
        logo_x = 28 + logo.width + 12

    title_f = ui_font(22, bold=True, cjk=cjk)
    disc_f = ui_font(11, cjk=cjk)
    head_f = ui_font(14, bold=True, cjk=cjk)
    body_f = mono_font(13, cjk=cjk)
    seq_f = mono_font(12, cjk=cjk)
    foot_f = ui_font(11, cjk=cjk)

    draw.text((logo_x, 18), "TorgLink", font=ui_font(26, bold=True, cjk=cjk), fill=(255, 255, 255))
    draw.text((logo_x, 52), str(data["title"]), font=ui_font(14, cjk=cjk), fill=(220, 240, 236))

    if lang == "zh":
        label = "Translation may be imperfect."
        tw = draw.textlength(label, font=disc_f)
        bx1 = W - 24
        bx0 = int(bx1 - tw - 20)
        draw.rounded_rectangle((bx0, 18, bx1, 44), radius=8, fill=(236, 248, 245), outline=(160, 190, 180))
        draw.text((bx0 + 10, 24), label, font=disc_f, fill=(90, 110, 108))

    headers = data["col_headers"]  # type: ignore[assignment]
    left = data["left"]  # type: ignore[assignment]
    mid = data["mid"]  # type: ignore[assignment]
    right = data["right"]  # type: ignore[assignment]
    assert isinstance(headers, list) and isinstance(left, list)

    margin, gap = 24, 16
    col_w = (W - margin * 2 - gap * 2) // 3
    top, bottom = 108, 620
    fills = [SOFT, SOFTB, SOFTA]
    cols = [left, mid, right]
    for i in range(3):
        x0 = margin + i * (col_w + gap)
        draw_column(
            draw,
            (x0, top, x0 + col_w, bottom),
            str(headers[i]),
            list(cols[i]),
            head_f,
            body_f,
            fills[i],
        )

    # sequence panel
    sy0 = bottom + 18
    draw.rounded_rectangle((margin, sy0, W - margin, H - 48), radius=14, fill=CARD, outline=LINE, width=2)
    draw.text((margin + 16, sy0 + 12), str(data["seq_title"]), font=head_f, fill=ACCENT)
    y = sy0 + 42
    for line in data["seq"]:  # type: ignore[union-attr]
        # label color bar
        draw.rectangle((margin + 16, y + 2, margin + 20, y + 16), fill=BLUE if y == sy0 + 42 else ACCENT)
        draw.text((margin + 28, y), str(line), font=seq_f, fill=INK)
        y += 28

    draw.text((margin, H - 32), str(data["footer"]), font=foot_f, fill=MUTED)
    draw.text((W - 56, H - 30), lang.upper(), font=ui_font(11, bold=True), fill=(140, 165, 160))

    out = OUT_DIR / f"group-interactions-pro-{lang}.png"
    img.save(out, format="PNG", optimize=True)
    return out


def main() -> list[Path]:
    paths = [render_locale(lang, data) for lang, data in LOCALES.items()]
    ru = OUT_DIR / "group-interactions-pro-ru.png"
    legacy = OUT_DIR / "group-interactions-pro.png"
    if ru.is_file():
        legacy.write_bytes(ru.read_bytes())
        paths.append(legacy)
    return paths


if __name__ == "__main__":
    for p in main():
        print(p, p.stat().st_size)
