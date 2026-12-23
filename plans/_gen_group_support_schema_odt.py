# -*- coding: utf-8 -*-
"""Generate plans/group-support-schema.odt from the hand-drawn group-support sketch."""
from __future__ import annotations

from pathlib import Path

from odf.opendocument import OpenDocumentText
from odf import draw, table, text, style
from odf.style import (
    Style,
    TextProperties,
    ParagraphProperties,
    TableProperties,
    TableColumnProperties,
    TableCellProperties,
    GraphicProperties,
)


OUT = Path(__file__).resolve().parent / "group-support-schema.odt"
PNG = Path(__file__).resolve().parent / "group-support-schema.png"


def add_styles(doc: OpenDocumentText) -> dict[str, Style]:
    styles: dict[str, Style] = {}

    h1 = Style(name="Heading_20_1", family="paragraph", displayname="Heading 1")
    h1.addElement(TextProperties(fontsize="18pt", fontweight="bold", fontfamily="Liberation Sans"))
    h1.addElement(ParagraphProperties(marginbottom="0.3cm", margintop="0.2cm"))
    doc.styles.addElement(h1)

    h1_new_page = Style(name="Heading1NewPage", family="paragraph", displayname="Heading 1 New Page")
    h1_new_page.addElement(TextProperties(fontsize="18pt", fontweight="bold", fontfamily="Liberation Sans"))
    h1_new_page.addElement(ParagraphProperties(marginbottom="0.3cm", margintop="0.2cm", breakbefore="page"))
    doc.styles.addElement(h1_new_page)

    h2 = Style(name="Heading_20_2", family="paragraph", displayname="Heading 2")
    h2.addElement(TextProperties(fontsize="14pt", fontweight="bold", fontfamily="Liberation Sans"))
    h2.addElement(ParagraphProperties(marginbottom="0.2cm", margintop="0.4cm"))
    doc.styles.addElement(h2)

    body = Style(name="BodyText", family="paragraph")
    body.addElement(TextProperties(fontsize="11pt", fontfamily="Liberation Sans"))
    body.addElement(ParagraphProperties(marginbottom="0.15cm"))
    doc.styles.addElement(body)

    note = Style(name="NoteText", family="paragraph")
    note.addElement(TextProperties(fontsize="10pt", fontstyle="italic", fontfamily="Liberation Sans"))
    note.addElement(ParagraphProperties(marginbottom="0.15cm"))
    doc.styles.addElement(note)

    mono = Style(name="MonoCell", family="paragraph")
    mono.addElement(TextProperties(fontsize="10pt", fontfamily="Liberation Mono"))
    doc.styles.addElement(mono)

    th = Style(name="TableHeader", family="paragraph")
    th.addElement(TextProperties(fontsize="10pt", fontweight="bold", fontfamily="Liberation Sans", color="#FFFFFF"))
    doc.styles.addElement(th)

    cell_header = Style(name="CellHeader", family="table-cell")
    cell_header.addElement(
        TableCellProperties(backgroundcolor="#2F5496", padding="0.12cm", border="0.5pt solid #1F3864")
    )
    doc.automaticstyles.addElement(cell_header)

    cell_normal = Style(name="CellNormal", family="table-cell")
    cell_normal.addElement(TableCellProperties(padding="0.1cm", border="0.5pt solid #8FAADC", verticalalign="top"))
    doc.automaticstyles.addElement(cell_normal)

    cell_strike = Style(name="CellStrike", family="table-cell")
    cell_strike.addElement(
        TableCellProperties(padding="0.1cm", border="0.5pt solid #8FAADC", backgroundcolor="#F2F2F2")
    )
    doc.automaticstyles.addElement(cell_strike)

    strike_p = Style(name="StrikeText", family="paragraph")
    strike_p.addElement(
        TextProperties(fontsize="10pt", fontfamily="Liberation Mono", textlinethroughstyle="solid")
    )
    doc.styles.addElement(strike_p)

    tbl = Style(name="EntityTable", family="table")
    tbl.addElement(TableProperties(width="17cm", align="margins"))
    doc.automaticstyles.addElement(tbl)

    for name, width in (("ColField", "4.5cm"), ("ColType", "4cm"), ("ColNote", "8.5cm"), ("ColSingle", "17cm")):
        col = Style(name=name, family="table-column")
        col.addElement(TableColumnProperties(columnwidth=width))
        doc.automaticstyles.addElement(col)

    def graphic(name: str, **props) -> Style:
        st = Style(name=name, family="graphic")
        st.addElement(GraphicProperties(**props))
        doc.automaticstyles.addElement(st)
        styles[name] = st
        return st

    graphic(
        "EntityBox",
        fill="solid",
        fillcolor="#D6E3F0",
        stroke="solid",
        strokecolor="#2F5496",
        strokewidth="0.05cm",
        paddingtop="0.1cm",
        paddingbottom="0.1cm",
        paddingleft="0.15cm",
        paddingright="0.15cm",
        textareaverticalalign="top",
    )
    graphic(
        "OwnerBox",
        fill="solid",
        fillcolor="#FFF2CC",
        stroke="solid",
        strokecolor="#BF8F00",
        strokewidth="0.05cm",
        paddingtop="0.1cm",
        paddingbottom="0.1cm",
        paddingleft="0.15cm",
        paddingright="0.15cm",
        textareaverticalalign="middle",
    )
    graphic(
        "ActionsBox",
        fill="solid",
        fillcolor="#E2EFDA",
        stroke="solid",
        strokecolor="#548235",
        strokewidth="0.05cm",
        paddingtop="0.1cm",
        paddingbottom="0.1cm",
        paddingleft="0.15cm",
        paddingright="0.15cm",
        textareaverticalalign="top",
    )
    graphic(
        "RuntimeBox",
        fill="solid",
        fillcolor="#FCE4D6",
        stroke="solid",
        strokecolor="#C65911",
        strokewidth="0.05cm",
        paddingtop="0.1cm",
        paddingbottom="0.1cm",
        paddingleft="0.15cm",
        paddingright="0.15cm",
        textareaverticalalign="middle",
    )
    graphic(
        "FkArrow",
        fill="none",
        stroke="solid",
        strokecolor="#C00000",
        strokewidth="0.04cm",
        markerend="Arrow",
        markerendwidth="0.25cm",
        markerendcenter="true",
    )
    graphic(
        "LinkLine",
        fill="none",
        stroke="solid",
        strokecolor="#2F5496",
        strokewidth="0.03cm",
        markerend="Arrow",
        markerendwidth="0.2cm",
        markerendcenter="true",
    )

    shape_title = Style(name="ShapeTitle", family="paragraph")
    shape_title.addElement(TextProperties(fontsize="9pt", fontweight="bold", fontfamily="Liberation Sans"))
    doc.styles.addElement(shape_title)

    shape_body = Style(name="ShapeBody", family="paragraph")
    shape_body.addElement(TextProperties(fontsize="8pt", fontfamily="Liberation Mono"))
    doc.styles.addElement(shape_body)

    shape_note = Style(name="ShapeNote", family="paragraph")
    shape_note.addElement(TextProperties(fontsize="8pt", fontfamily="Liberation Sans"))
    doc.styles.addElement(shape_note)

    return styles


def p(style_name: str, *parts: str) -> text.P:
    el = text.P(stylename=style_name)
    for part in parts:
        el.addText(part)
    return el


def add_heading(doc: OpenDocumentText, level: int, content: str) -> None:
    style_name = "Heading_20_1" if level == 1 else "Heading_20_2"
    doc.text.addElement(p(style_name, content))


def make_table(doc: OpenDocumentText, title: str, rows: list[tuple[str, str, str]], struck: set[str] | None = None) -> None:
    struck = struck or set()
    add_heading(doc, 2, title)
    tbl = table.Table(name=title, stylename="EntityTable")
    tbl.addElement(table.TableColumn(stylename="ColField"))
    tbl.addElement(table.TableColumn(stylename="ColType"))
    tbl.addElement(table.TableColumn(stylename="ColNote"))

    header = table.TableRow()
    for label in ("Поле", "Тип / значение", "Примечание"):
        cell = table.TableCell(stylename="CellHeader", valuetype="string")
        cell.addElement(p("TableHeader", label))
        header.addElement(cell)
    tbl.addElement(header)

    for field, typ, note in rows:
        row = table.TableRow()
        is_struck = field in struck
        cell_style = "CellStrike" if is_struck else "CellNormal"
        field_style = "StrikeText" if is_struck else "MonoCell"

        c1 = table.TableCell(stylename=cell_style, valuetype="string")
        c1.addElement(p(field_style, field))
        row.addElement(c1)

        c2 = table.TableCell(stylename=cell_style, valuetype="string")
        c2.addElement(p("MonoCell" if not is_struck else "StrikeText", typ))
        row.addElement(c2)

        c3 = table.TableCell(stylename=cell_style, valuetype="string")
        note_style = "NoteText" if not is_struck else "StrikeText"
        c3.addElement(p(note_style, note))
        row.addElement(c3)
        tbl.addElement(row)

    doc.text.addElement(tbl)


def make_simple_table(doc: OpenDocumentText, title: str, headers: list[str], rows: list[list[str]]) -> None:
    add_heading(doc, 2, title)
    tbl = table.Table(name=title, stylename="EntityTable")
    for _ in headers:
        tbl.addElement(table.TableColumn(stylename="ColField"))

    header = table.TableRow()
    for label in headers:
        cell = table.TableCell(stylename="CellHeader", valuetype="string")
        cell.addElement(p("TableHeader", label))
        header.addElement(cell)
    tbl.addElement(header)

    for values in rows:
        row = table.TableRow()
        for value in values:
            cell = table.TableCell(stylename="CellNormal", valuetype="string")
            cell.addElement(p("MonoCell", value))
            row.addElement(cell)
        tbl.addElement(row)
    doc.text.addElement(tbl)


def add_diagram(doc: OpenDocumentText, gstyles: dict[str, Style]) -> None:
    _ = gstyles  # graphic styles kept for possible future Draw use
    add_heading(doc, 2, "Схема связей")
    doc.text.addElement(
        p(
            "BodyText",
            "Рисунок сохранён отдельно: plans/group-support-schema.png. "
            "Блоки сущностей, типы Change Request и связи FK.",
        )
    )
    if not PNG.is_file():
        doc.text.addElement(
            p("NoteText", f"Файл схемы не найден: {PNG.name}. Сначала запустите _gen_group_support_schema_png.py.")
        )
        return

    href = doc.addPicture(str(PNG))
    frame = draw.Frame(
        name="GroupSupportSchemaPng",
        anchortype="paragraph",
        width="17cm",
        height="13.2cm",
    )
    frame.addElement(draw.Image(href=href))
    doc.text.addElement(frame)
    doc.text.addElement(p("NoteText", "Исходник рисунка: group-support-schema.png (рядом с этим документом)."))


def build() -> Path:
    # Ensure PNG exists before packing into ODT.
    import runpy

    runpy.run_path(str(Path(__file__).resolve().parent / "_gen_group_support_schema_png.py"), run_name="__main__")

    doc = OpenDocumentText()
    gstyles = add_styles(doc)

    add_heading(doc, 1, "Поддержка групп")
    doc.text.addElement(p("BodyText", "TorgLink / ShortP2P"))
    doc.text.addElement(
        p(
            "NoteText",
            "Модель групп TorgLink / ShortP2P (ветка experimental/TLP-1). "
            "Согласовано с plans/TLP-1-groups-architecture.md. Без реализации в коде.",
        )
    )

    add_diagram(doc, gstyles)

    make_table(
        doc,
        "Change Request — изменение данных группы (админ группы)",
        [
            ("ChangeRequestId", "—", "На черновике зачёркнут; не используется"),
            ("ChangeType", "enum / код операции", "См. таблицу типов изменений"),
            ("ChangeData", "byte[]", "Полезная нагрузка изменения"),
            ("Fingerprint", "подпись / отпечаток", "Контроль целостности / авторства"),
        ],
        struck={"ChangeRequestId"},
    )

    make_simple_table(
        doc,
        "Типы изменений (ChangeType)",
        ["ChangeType", "Кто может"],
        [
            ["ChangeOwner", "Только хозяин; кворум"],
            ["AddAdmin", "Только хозяин"],
            ["RemoveAdmin", "Только хозяин"],
            ["SetName", "Только хозяин"],
            ["SetAvatar", "Только хозяин (не админ)"],
            ["SetAttachmentPolicy", "Только хозяин; один CR на всю политику (переключатели + max sizes)"],
            ["ApproveMember", "Хозяин или Active-админ (RejectMember нет — заявка истекает / не одобрена)"],
            ["AddMember", "Хозяин или Active-админ (приглашение)"],
            ["ExcludeMember", "Хозяин или Active-админ; админ не на Owner/Admin"],
            ["BanMember / UnbanMember", "Хозяин или Active-админ; админ не на Owner/Admin"],
        ],
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Leave здесь нет: выход — не Change Request, а локальное действие + подписанное TECH-уведомление "
            "LeaveNotice без кворума (зафиксировано). По приёму все узлы удаляют ушедшего из состава; "
            "хозяин не выходит без ChangeOwner; липкий бан сохраняется.",
        )
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Забаненный админ (Role=Admin и Status=Banned) до Unban не пишет MSG, не голосует и не инициирует админские CR.",
        )
    )

    make_table(
        doc,
        "Группа",
        [
            ("Id", "идентификатор", "Первичный ключ; FK на Актуальное состояние.GroupId и Члены.GroupId"),
            ("Name", "строка", "Имя группы"),
            ("Status", "Active / Non-Active", "Статус группы"),
            ("Description", "строка / текст", "Описание"),
            ("Avatar", "ссылка / ID", "Аватар группы; по LoRa тело не гоняется"),
            ("OwnerNetworkId", "NetworkId", "Хозяин группы; ровно один"),
            ("AttachmentPolicy", "переключатели + max bytes", "Фото 100 KiB; видео 1 MiB; голос 90 KiB (вкл); прочие 5 MiB"),
        ],
    )

    make_table(
        doc,
        "Актуальное состояние",
        [
            ("GroupId", "FK → Группа.Id", "Идентификатор группы"),
            ("NetworkId", "автор / источник состояния", "Для сообщений — автор сообщения (согласовано)"),
            ("ServerId", "nullable — пока вычеркнут из логики сообщений", "На черновике был; в аналитике сообщений не используем"),
            ("TimestampUTC", "UTC timestamp", "Штамп; окно перекоса часов ±5 минут"),
            ("Fingerprint", "отпечаток ключа / подпись", "Сверяется в связке с NetworkId"),
            ("Avatar", "ID", "Аватар группы (ID); по mesh LoRa аватары не передаются"),
        ],
    )

    make_table(
        doc,
        "Члены группы",
        [
            ("NetworkId", "идентификатор участника", "Участник сети"),
            ("NickName", "строка", "Отображаемое имя"),
            ("Avatar", "ссылка / ID", "Аватар участника"),
            ("isBot", "bool", "Бот; в кворум не входит; Owner/Admin в v1 — предложение «нет»"),
            ("Role", "Owner | Admin | Member", "Поле Membership; не отдельная таблица; не мнение сервера"),
            ("Status", "Active | Banned | PendingJoin | Left", "Left — предложение; Banned админ без админских действий"),
            ("GroupId", "FK → Группа.Id", "Принадлежность к группе"),
        ],
    )

    add_heading(doc, 2, "Заметки с черновика: исполняемая среда")
    doc.text.addElement(
        p(
            "BodyText",
            "На листе отмечены .NET Core и JS Core со стрелкой к проверке («проверено») и пометкой "
            "«исполняемая среда». Детали контракта проверки на черновике не раскрыты — зафиксировано как есть.",
        )
    )

    # --- Analytics (agreed decisions) — separate pages ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: система доверия и кворум"))
    doc.text.addElement(
        p(
            "NoteText",
            "Раздел фиксирует согласованные решения по планированию групп (TorgLink / ShortP2P). "
            "Это аналитика, не спецификация реализации. Концептуальный уровень: так будут выглядеть группы.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Боты могут быть членами группы (isBot). В кворум не входят и не голосуют. "
            "Единица кворума — NetworkId людей со статусом Active; в знаменатель N входят только люди, "
            "от которых локальный узел принял хотя бы один пинг за последние 24 часа (зафиксировано). "
            "Члены без свежего пинга не блокируют кворум и не теряют членства: их голос в срок учитывается, "
            "отсутствие порогу не мешает. Боты как Owner/Admin в v1 — нет (зафиксировано).",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Изменения состава и прав группы идут через Change Request. Кворум считается и записывается "
            "сугубо локально на каждом вовлечённом устройстве каждого участника (владелец, админ, обычный член). "
            "Принятие изменения выполняет клиент. Серверы в подтверждениях не участвуют.",
        )
    )

    add_heading(doc, 2, "Правила кворума (согласовано)")
    make_simple_table(
        doc,
        "Порог (база — активные за 24 ч без инициатора)",
        ["Активных за 24 ч без инициатора (N)", "Правило"],
        [
            ["0", "Автоподтверждение"],
            ["1 или 2", "Нужно 100% этих узлов"],
            ["3 и более", "Нужно ≥ floor(N×0.75); пример N=3 → достаточно 2"],
        ],
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Активность за 24 часа: локальный узел принял хотя бы один пинг от данного NetworkId. "
            "MSG/голос/TECH пинг не заменяют. Это снимает тупик группы, где большинство членов давно офлайн.",
        )
    )

    add_heading(doc, 2, "Эталон доверия NetworkId + fingerprint + подпись")
    doc.text.addElement(
        p(
            "BodyText",
            "Эталон владельца/админа запоминается при подаче заявки на вступление в группу: NetworkId и fingerprint "
            "открытого ключа (и сам открытый ключ / материал для проверки подписи). "
            "Одной сверки NetworkId + fingerprint в теле запроса недостаточно: их может подставить посторонний, "
            "кто однажды их увидел.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "На каждом узле при приходе Change Request (и любого сообщения / Add|Delete|Edit) обязательны три шага:",
        )
    )
    doc.text.addElement(p("BodyText", "1. NetworkId совпал с эталоном в локальной базе."))
    doc.text.addElement(p("BodyText", "2. Fingerprint совпал с эталоном (отпечаток открытого ключа)."))
    doc.text.addElement(
        p(
            "BodyText",
            "3. Криптографическая подпись тела запроса проверена открытым ключом этого NetworkId. "
            "Подпись может создать только владелец закрытого ключа. Без успешной проверки подписи запрос "
            "не подтверждается и не выполняется, даже если поля NetworkId и fingerprint «как в базе».",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Антиповтор: в подпись входят GroupId, тип запроса, идентификатор запроса/MessageId, TimestampUTC и хеш данных; "
            "отклонять слишком старые и «из будущего» за пределами окна ±5 минут; один и тот же id запроса не принимать дважды.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "ChangeOwner может слать только текущий владелец (и только с валидной подписью его ключа). "
            "После набора кворума каждый узел сам узнаёт о апрувах по своим каналам; при срабатывании правил кворума "
            "локально записывает NetworkId и fingerprint (открытый ключ) нового владельца. "
            "Повторно вступать в группу для обновления эталона не нужно.",
        )
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Если украден закрытый ключ (устройство), подпись будет валидной — тогда помогают алерты, кворум на "
            "ChangeOwner / exclude / ban и смена эталона на узлах. Подпись закрывает подделку «по чужим публичным полям», "
            "но не кражу секрета с устройства.",
        )
    )

    add_heading(doc, 2, "Приоритет каналов при опросе Actual State (зафиксировано)")
    doc.text.addElement(p("BodyText", "1. Сервер (шифротекст; не арбитр прав)"))
    doc.text.addElement(p("BodyText", "2. Известные узлы по UDP"))
    doc.text.addElement(p("BodyText", "3. Bluetooth"))
    doc.text.addElement(p("BodyText", "4. LoRa / Meshtastic (только компактные кадры / hint)"))
    doc.text.addElement(
        p(
            "NoteText",
            "Нижестоящий канал — только если верхний не дал нужных State-кадров. "
            "При ручном Mesh входящий догон состава и ленты (если сервер доступен) всё равно начинается с сервера.",
        )
    )

    add_heading(doc, 2, "Пассивные серверы и шифротекст")
    doc.text.addElement(
        p(
            "BodyText",
            "Серверы с рейтингом доверия 0.8–1.0 только хранят копии Change Request и подтверждений "
            "в зашифрованном виде и отдают их клиенту в сжатом виде для экономии трафика. Ключей у сервера нет; "
            "расшифровывают клиенты группы. Сервер не участвует в кворуме и не принимает решение за клиента.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Сервер не хранит состав группы. TTL сервера (зафиксировано): класс State (догон состава / CR / "
            "Sender Key Distribution) не более 6 месяцев; класс Ephemeral (MSG Add/Edit/Delete и короткие TECH ленты) "
            "не более 1 суток. Тег RetentionClass ставит клиент при put (State=0, Ephemeral=1); "
            "если тег отсутствует — на сервере по умолчанию State (обратная совместимость). Сервер тела не читает.",
        )
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Групповое шифрование v1 (зафиксировано): sender keys — у каждого члена свой chain key на группу; "
            "получатель хранит ключи всех остальных отправителей. Компрометация устройства читает только ленту "
            "его владельца; уход/бан не требует ротации всей группы (удалить его chain state; re-share своего ключа — "
            "опционально). Distribution — адресный, предпочтительно Server/UDP. Подпись по-прежнему личная (эталон NetworkId).",
        )
    )

    # --- Page: mesh LoRa ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: mesh LoRa и бинарники"))
    doc.text.addElement(
        p(
            "BodyText",
            "В режиме mesh LoRa (в том числе без серверов) действует жёсткая экономия эфира. "
            "Аватары — личные и групповые — по mesh LoRa не передаются.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Если участник передаёт бинарные данные (изображение, голос, документ), по mesh LoRa тело "
            "не принимается. Получатель видит служебное сообщение: кто отправил и какой тип вложения, "
            "с предложением скачать в режиме сервера (когда серверный путь доступен).",
        )
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Связь с текущим кодом ShortP2P: на активном Meshtastic-пути чата бинарные вложения уже запрещены "
            "(EnsureMeshtasticAllowsBinary); текст ограничен 250 символами. Политика групп для аватаров/заглушек "
            "бинарников согласуется с этой экономией и расширяет UX заглушкой «скачать через сервер».",
        )
    )

    # --- Page: messages ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: сообщения группы"))
    doc.text.addElement(
        p(
            "BodyText",
            "AddMessageRequest / DeleteMessageRequest / EditMessageRequest (правка — на перспективу) "
            "одобряются и выполняются только локально: сверка NetworkId + fingerprint с локальной базой "
            "и обязательная проверка криптоподписи тела запроса открытым ключом автора. "
            "Кворум 75% для сообщений не собирается. Кворум остаётся для прочих Change Request "
            "(владелец, админы, состав, аватар группы и т.п.).",
        )
    )

    add_heading(doc, 2, "Рассылка и актуальное состояние")
    doc.text.addElement(
        p(
            "BodyText",
            "Новое сообщение рассылается активным сейчас членам группы вместе с актуальным состоянием: "
            "GroupId (GUID), NetworkId автора сообщения, TimestampUTC, Fingerprint; сообщение привязано "
            "к этому состоянию. ServerId в логике сообщений пока не используем (вычеркнут).",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "AddMessageRequest и DeleteMessageRequest содержат MessageId (GUID). Delete дополнительно "
            "указывает удаляемый MessageId. EditMessageRequest — тот же каркас + новые данные.",
        )
    )

    add_heading(doc, 2, "Сборка ленты и конфликты")
    doc.text.addElement(
        p(
            "BodyText",
            "1. Обязательно (приоритет №1): NetworkId + fingerprint по локальной базе и проверка подписи "
            "открытым ключом автора. Без валидной подписи сообщение в ленту не берём.",
        )
    )
    doc.text.addElement(p("BodyText", "2. Среди принятых — более новый TimestampUTC побеждает."))
    doc.text.addElement(
        p(
            "BodyText",
            "3. При равном UTC — детерминированное сравнение MessageId (GUID) в фиксированном порядке на всех клиентах "
            "(например лексикографически по канонической записи). Порядок должен быть одинаковым везде.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "4. Перекос часов: состояние с UTC дальше чем на 5 минут от локальных часов в «будущее» "
            "(и аналогичная политика на прошлое при необходимости) в ленту не берём, пока не уложится в окно ±5 минут.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "5. Неактивным членам при появлении в сети — догрузка цепочки/снапшота с тем же правилом новизны, "
            "чтобы лента не разъехалась из‑за разного порядка прихода пакетов.",
        )
    )

    add_heading(doc, 2, "Риск компрометации ключа члена (пример)")
    doc.text.addElement(
        p(
            "BodyText",
            "Подделка только NetworkId+fingerprint без закрытого ключа — не проходит (нет валидной подписи). "
            "Украден закрытый ключ обычного члена → злоумышленник может слать и удалять сообщения от его имени: "
            "подпись валидна, кворума на сообщения нет. ChangeOwner он слать не может (только владелец). "
            "Украден закрытый ключ владельца → может инициировать ChangeOwner, но смена владельца всё равно "
            "требует локального кворума на узлах. Отзыв скомпрометированного члена — через CR с кворумом "
            "(exclude/ban) и обновление эталонов.",
        )
    )

    # --- Page: alerts ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: алерты о подозрении на компрометацию"))
    doc.text.addElement(
        p(
            "BodyText",
            "Инициатор алерта — сам пользователь (вручную). Алерт рассылается членам группы и может "
            "сопровождаться выпиской из локального журнала состояния группы инициатора.",
        )
    )
    make_simple_table(
        doc,
        "Содержимое и доставка алерта",
        ["Условие", "Что уходит"],
        [
            ["Низкоскоростной канал (в т.ч. LoRa)", "Только короткий алерт"],
            ["Толстый / серверный канал", "Алерт; выписка txt последних записей журнала — по запросу"],
            ["Кто запрашивает выписку", "Получатель алерта"],
            ["Кто отвечает выпиской", "Тот, кто поднял алерт (свой локальный журнал)"],
        ],
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Минимум короткого алерта: тип события; время UTC; GroupId. NetworkId подозреваемого — необязателен.",
        )
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Выписки с разных узлов могут различаться (у каждого свой локальный журнал). "
            "В ответе имеет смысл указывать, с какого узла/момента выписка.",
        )
    )

    # --- Page: BanReason ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: причины бана"))
    doc.text.addElement(
        p(
            "BodyText",
            "Закрытый BanReasonCode (enum, wire uint8) в CR BanMember. Сервер код не разбирает. "
            "Неизвестный код на старом клиенте: показать «Другое», бан применить. Код не меняет sticky/Unban.",
        )
    )
    doc.text.addElement(
        p(
            "BodyText",
            "Причину (код + строка каталога) видят: забаненный, хозяин, Active-админы и остальные члены с Role=Member. "
            "Заявитель в Pending полный состав и чужие причины не видит.",
        )
    )
    make_simple_table(
        doc,
        "BanReasonCode",
        ["Wire", "Enum", "Экран (RU)"],
        [
            ["0", "Unspecified", "Причина не указана"],
            ["1", "Misconduct", "Некорректное поведение"],
            ["2", "Insult", "Оскорбления"],
            ["3", "Profanity", "Мат"],
            ["4", "Scam", "Мошенничество (в т.ч. фишинг / вредоносные ссылки)"],
            ["5", "Pornography", "Порнография"],
            ["6", "Violence", "Насилие"],
            ["7", "Spam", "Спам"],
            ["8", "Ads", "Реклама"],
            ["9", "Harassment", "Преследование"],
            ["10", "Impersonation", "Выдача себя за другого"],
            ["11", "Privacy", "Чужие личные данные"],
            ["12", "Illegal", "Запрещённое законом содержимое"],
            ["13", "Compromised", "Скомпрометированный доступ"],
            ["14", "MeshAbuse", "Засорение эфира"],
            ["15", "Other", "Другое"],
        ],
    )
    doc.text.addElement(
        p(
            "NoteText",
            "Ключи UI: groups.ban.reason.*. Значения 16…255 зарезервированы. "
            "Новый бан: выбор кода 1–15 обязателен; Unspecified=0 только для старых кадров / отсутствия поля. "
            "Опциональный комментарий ≤ 30 символов на всех каналах.",
        )
    )

    # --- Page: formerly open, now closed ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: закрытые вопросы (больше не открыты)"))
    doc.text.addElement(
        p(
            "NoteText",
            "Раньше этот лист держал черновые вопросы (боты в кворуме, единица кворума, SetAvatar у админа). "
            "Ниже — текущее зафиксированное состояние. Источник: TLP-1-groups-architecture.md §2.",
        )
    )
    make_simple_table(
        doc,
        "Закрыто",
        ["Было открыто в ODT", "Решение"],
        [
            ["Голосуют ли боты в кворуме?", "Нет. Боты не голосуют и не в знаменателе."],
            ["Узел кворума: устройство / NetworkId / люди?", "NetworkId людей (isBot=false, Status=Active)."],
            ["SetAvatar у админа?", "Нет. Имя и аватар группы — только хозяин."],
            ["Эталон только хозяина или все админы?", "Эталон на каждом члене: NetworkId + fingerprint + pubkey."],
            ["Границы частей (клиент / CR / MSG / сервер / каналы)?", "Подтверждены §4.1."],
            ["TTL сервера?", "State ≤ 6 месяцев; Ephemeral (лента Add/Edit/Delete) ≤ 1 суток."],
            ["Догон Actual State?", "Сервер → UDP → Bluetooth → LoRa."],
            ["Сервер знает состав?", "Нет. Только непрозрачные тела и маршрутизация Src/Tgt."],
            ["Голос в группе?", "По умолчанию разрешён; MaxVoiceBytes = 90 KiB."],
            ["Забаненный админ?", "Нет MSG, нет голоса, нет админских действий до Unban."],
            ["Причины бана?", "Enum 0–15; видят забаненный, хозяин, админы, Role=Member."],
            ["Липкий бан / rejoin?", "Leave не снимает бан; заявка принимается; бан остаётся до Unban."],
            ["Таймаут незакрытого CR?", "24 часа от CreateUtc; потом Expired, голоса сброшены."],
            ["Leave — отдельный тип CR?", "Нет. Не CR: локальное действие + подписанный TECH LeaveNotice без кворума; узлы удаляют ушедшего из состава."],
            ["Banned видит хозяина/админов?", "Да. Может открыть 1:1 для эскалации; MSG в группу и голос запрещены."],
            ["Pending видит состав?", "Нет. Максимум имя группы и статус «Ожидаем одобрения»."],
            ["Размер группы v1?", "До ~50 человеческих NetworkId при наличии сервера; больше — отдельная фаза."],
            ["Модель шифрования v1?", "Sender keys: chain key на каждого отправителя; не общий GCK; компрометация читает только ленту владельца ключа."],
            ["Формат снапшота Actual State?", "Полный дамп: члены + эталоны + isBot, Role/Status каждого, политика группы (имя, аватар-ID, AttachmentPolicy)."],
            ["Кто подписывает снапшот?", "Каждый голосовавший: коллекция подписей кворума на хэш снапшота; новичок проверяет порог кворума."],
            ["База кворума N?", "Только люди, от которых локальный узел принял ≥1 пинг за 24 ч; без пинга не в N, членство и роль сохраняются."],
            ["Rate limit сервера / приоритет CR?", "≤10 запросов/мин с одного NetworkId, иначе HTTP 429; CR/апрувы раньше MSG/вложений > 10 KiB."],
            ["RejectMember?", "Нет. Отдельного отклонения заявки нет; Approve либо истечение/отмена."],
            ["Окно правки своего?", "В v1 без лимита времени; конечный срок — следующая фаза."],
            ["SetAttachmentPolicy упаковка?", "Один CR на все переключатели и размеры (экономия трафика)."],
            ["Fan-out сервера v1?", "Один put + multi-target / expand list целей; не N× put с клиента. Сервер без roster группы."],
            ["Receipts CR в группе?", "Ровно один: первый узел, принявший CR, или put на любой доступный сервер; не N-of-N."],
            ["Догон ленты при ручном Mesh?", "Если сервер доступен — он в приоритете (как для Actual State); исходящие Mesh — с ограничениями Mesh."],
            ["UI доставки в группе?", "В v1 только общий статус; «доставлено 12/30» и per-recipient UI нет."],
            ["SHO-31 до кода групп?", "Да, обязательно влить в tip ShortP2P до реализации групп."],
            ["Blob вложений ленты?", "Ephemeral ≤ 1 сутки (как MSG Add/Edit/Delete)."],
            ["Re-share sender key?", "Автоматически у каждого оставшегося после Exclude/Ban/LeaveNotice; чужой ключ через CR не крутить."],
            ["TTL 1:1 на том же сервере?", "Оставить 30 дней; двухклассовый State/Ephemeral — только для групп."],
            ["Стирание у исключённого?", "Стереть локальную ленту и keyring группы; новых distribution не получать."],
            ["Тег RetentionClass?", "State=0, Ephemeral=1; при отсутствии тега на сервере по умолчанию State; тело не читает."],
            ["После ChangeOwner прежний хозяин?", "Становится Member (не Admin)."],
            ["Role при Leave / rejoin?", "При Leave Role оставляем для истории; новое вступление → Member автоматически."],
            ["Боты Owner/Admin в v1?", "Нет. isBot не Owner и не Admin; вне кворума."],
            ["Причина бана обязательна?", "Да: выбор 1–15. Unspecified=0 только для старых кадров."],
            ["Комментарий к причине бана?", "Опционально ≤ 30 символов на всех каналах; не заменяет обязательный enum."],
            ["Mesh доставка?", "Только unicast к известным MeshId; radio-broadcast в v1 нет."],
        ],
    )

    # --- Page: still open ---
    doc.text.addElement(p("Heading1NewPage", "Аналитика: открытые вопросы"))
    doc.text.addElement(
        p(
            "BodyText",
            "Срез TLP-1-groups-architecture.md §16: основные пункты опроса закрыты. "
            "Мелочи вроде пересчёта N кворума при Ban/Exclude во время открытого CR — см. предложение в плане §7.",
        )
    )

    OUT.parent.mkdir(parents=True, exist_ok=True)
    doc.save(str(OUT))
    return OUT


if __name__ == "__main__":
    path = build()
    print(path)
