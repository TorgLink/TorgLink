# WinForms Legacy UI Simplification — Draft Technical Specification

| Field | Value |
|------|--------|
| Ticket | `TRL-106` |
| Title | WinForms legacy UI simplification for low-end Windows 7 machines |
| Responsible (YouTrack Assignee) | Igor (YouTrack: Evdokimov) |
| Status | Draft |
| Date | 2026-12-25 |

## 1. Preamble

This is a **draft** Technical Specification for simplifying the `TorgLink.WinForms`
desktop client so it stays usable on old hardware while keeping the same user
audience as the MAUI client (same messenger features that already exist in
`src/TorgLink.WinForms`).

Target devices:

- screen resolution **800×600 … 1920×1200**;
- **Windows 7 SP1** (net472 client, x86 by default, x64 also built);
- **1 GB RAM**, **1 CPU core**;
- possibly an **8-bit / 256-color palette** display.

Related material:

- client readme: [`src/TorgLink.WinForms/README.md`](../src/TorgLink.WinForms/README.md)
- previous legacy planning: [`plans/legacy-support-branch-plan.md`](legacy-support-branch-plan.md)

Decisions confirmed by the product owner (2026-12-25):

- the **full feature set is kept** — simplification changes presentation, not
  functionality;
- **single-window navigation** (chat list ↔ conversation) is accepted;
- ticket **TRL-106**; implementation commits go to the current branch
  `feature/TRL-105-maui-usability`.

Out of scope summary: no protocol/network changes, no MAUI changes, no port to
another UI framework, no dark theme / custom skinning for WinForms.

## 2. Problem statement

### Goal

Make every primary WinForms flow usable on 800×600 / 256-color / 1 GB / 1 CPU
Windows 7 without clipped controls, unreadable glyphs, or excessive idle load —
while preserving existing messenger functionality.

### Current behavior (measured from the code)

Layout and sizes at 96 DPI:

| Form | Current client size | Notes |
|------|--------------------|-------|
| `MainForm` | 640×480 | 7 toolbar buttons in one `FlowLayoutPanel` (add, groups, contacts, servers, my QR, settings, logout); row height 44 |
| `ChatForm` | **1011×702** | duplicated chat sidebar 380 px + right panel 627 px; composer min 636×240; 7 buttons in one row |
| `SettingsForm` | 780×520, min 640×460 | 3 tabs (Profile, Network, Routing), 6 buttons in the footer |
| `LanScanForm` | 744×421 | hint text max 720 px |
| `AddChatForm` | 520×388 fixed | non-resizable (`FixedDialog`) |
| `QrPreviewForm` | 440×520, min 420×500 | image box |
| `LoginForm`, `RegisterForm` | AutoSize fixed dialog | |

Other findings:

- `AppForm` applies **Segoe UI 12 pt** to every form; many designer controls
  override the font with 8–11 pt — the typography is inconsistent.
- No `AutoScaleMode` / `AutoScaleDimensions` are set on the forms (only one
  dialog sets `AutoScaleMode.Font`).
- Composer buttons use **emoji** (`🎤`, `🖼`, `📄`, `🚫`) with the
  `Segoe UI Emoji` font. That font exists on Windows 8+, **not on Windows 7**,
  so these glyphs can render as boxes.
- `MainForm` has a 4-second refresh timer that re-reads chats and groups from
  SQLite every tick (even when the window is inactive/minimized).
- `ChatForm.ReloadAsync` loads **all** messages of the chat
  (`_chats.ListMessagesAsync`) into an owner-drawn list, then re-measures every
  row on resize.
- Owner-drawn chat list allocates a new bold `Font` per paint for unread rows.
- 32bpp ARGB bitmaps are used for group avatar / avatar previews / QR PNG;
  design relies on coloured state and emoji, which is risky at 256 colors.

### Desired behavior

1. Primary flows fit 800×600 (no horizontal clipping, no controls past the
   right/bottom edge, no need to scroll the window itself horizontally).
2. Secondary actions are compacted into menus or icon buttons; the main toolbar
   stays one row of 7 icon buttons with tooltips.
3. Typography and control metrics are uniform and compact (9 pt base).
4. No emoji or font-dependent glyphs; icons are optional and system-safe.
5. UI reads correctly with 256 colors and Windows High Contrast, without
   conveying state by colour alone.
6. Idle CPU/RAM is capped (see acceptance criteria).
7. Windows 7 SP1 compatibility is preserved (`net472`, x86 default).

### Acceptance criteria

- [ ] At 800×600, 96 DPI, 256 colors: language select → login → chat list →
      open chat → send text → attachment → settings → save → logout complete
      without clipped labels/controls.
- [ ] At 800×600 no form starts larger than the working area; all dialogs are
      resizable or scrollable when their content exceeds the screen.
- [ ] No button/label text is cut off in any of the 6 UI languages at 800×600.
- [ ] Main toolbar shows all 7 actions in one row at 800 px as icon buttons with
      localized tooltips; each button has an accessible name.
- [ ] No `Segoe UI Emoji` glyph is required; nothing renders as a missing-glyph
      box on a clean Windows 7 SP1 install.
- [ ] All informative text meets ≥ 4.5:1 contrast on its background at
      256 colors; state is also conveyed by text or shape (not colour only).
- [ ] Idle CPU on the reference VM (1 core) ≤ 2 % on average over 10 minutes
      with the chat list open and no traffic; working set ≤ 150 MB after
      10 minutes idle.
- [ ] Opened chat loads last page quickly (≤ 50 messages first; "show earlier"
      loads more); no full-history load at chat open.
- [ ] Every mapped flow is covered by the QA matrix (section 4).

### Non-goals

- changing network protocols, cryptography, or storage;
- MAUI client;
- dark/light custom themes or custom-drawn skins in WinForms;
- new messenger features;
- supporting Windows versions below Windows 7 SP1.

## 3. Technologies and solutions

### Constraints

- `net472`, `UseWindowsForms`, `Platforms=x86;x64`, x86 default
  ([csproj](../src/TorgLink.WinForms/TorgLink.WinForms.csproj)).
- Windows 7 SP1 + KB4054530, TLS 1.2 (README).
- GDI/GDI+ rendering; classic Win32 controls; `.NET Framework` WinForms.
- 1 CPU core → no extra background threads where avoidable, no busy timers.
- 256-colour palette → avoid gradients, alpha/transparency, colour-dependent
  information; prefer `SystemColors` and `TextRenderer` (GDI).
- 800×600 → compact metrics, flexible layout; icon buttons with tooltips and
  menus instead of wide text-button rows.
- Localization: shared `TorgLink.Localization` (6 languages, RU/EN/ES/DE/FR/ZH).

### Solution variants

| Option | Summary | Pros | Cons |
|--------|---------|------|------|
| A. Cosmetic compacting | Shrink font 12→9 pt, reduce paddings/row heights, convert the toolbar to icon buttons with tooltips. Keep windows & sidebar. | Small diff, low risk, fast. | 800×600 still cramped; duplicated sidebar in ChatForm; 1011×702 window still too big unless shrunk. |
| B. Single-window navigation + icon toolbar (recommended) | MainForm becomes a two-page shell: chat list ↔ conversation page ("Назад"). Main toolbar keeps all 7 actions as one row of icon buttons with tooltips. Drop the ChatForm sidebar. Composer reduced to text + Send + Attach menu + More menu. | Fits 800×600; one chat list; less memory and repaint; predictable. | Bigger refactor of `MainForm`/`ChatForm`; navigation state changes; needs QA of chat switching. |
| C. Separate chat window without sidebar | Keep two windows, drop ChatForm sidebar, default 760×560, compact layout. | Medium effort; keeps current window model. | Two taskbar windows; still needs a chat picker for switching; less space for the conversation. |

### Chosen solution (confirmed)

Option **B**, delivered in phases:

- **B1**: MainForm becomes a single window with two pages:
  `ChatListView` ↔ `ConversationView`. The existing `ChatForm` window can be
  kept temporarily as the conversation implementation, then embedded/rewritten
  as a `UserControl` (avoid two lists in memory at once).
- **B2**: the main toolbar keeps all **7 buttons in one row** — Новый чат,
  Группы, Контакты, Серверы, Мой QR, Настройки, Выйти — as compact icon-only
  buttons (16–20 px pictograms, ~36–40 px square) with localized tooltips;
  no text captions in the row and no "more" menu.
- **B3**: Chat list rows show nickname + short id; unread by bold only;
  the status line loses the developer "черновик …" suffix.
- Keep `LanScanForm`, `AddChatForm`, `SettingsForm`, group dialogs but make them
  resizable, scrollable, compact.

All existing features remain reachable (full feature set); nothing is dropped
from the app, only the entry points are compacted into icon buttons/menus/pages.

### Technical approach

#### 3.1 Base metrics (all forms)

- `AppForm`: font `Segoe UI 9pt` (fallback `Tahoma 9pt`), buttons default font.
- Every form: `AutoScaleMode = AutoScaleMode.Font`,
  `AutoScaleDimensions = new SizeF(96F, 96F)`; verify at 96 DPI.
- Replace default button height 31/45 with compact heights (min 28–30),
  margins 4–6.
- Default form sizes must fit the working area: use a helper that takes
  `Screen.FromControl(this).WorkingArea`, clamps `Size`, and chooses
  `WindowState = Maximized` on screens < ~1000×700. Apply on first show.
- Dialogs: `FormBorderStyle.Sizable`, `AutoScroll = true` on content,
  `MinimumSize` ≤ 640×480 where possible.
- Remove `FixedDialog` from `AddChatForm` (keep a reasonable max width).

#### 3.2 Main window

- Toolbar: all 7 actions stay in **one row** — Новый чат, Группы, Контакты,
  Серверы, Мой QR, Настройки, Выйти — as icon-only buttons with tooltips:
  16–20 px pictograms, ~36–40 px square buttons, localized tooltip text and
  `AccessibleName`. The row must fit 800 px (7 × ~40 px).
- Icons: small embedded monochrome icon set (16/20 px, palette-safe, no alpha);
  no emoji. If the OS is in High Contrast, fall back to captions (or add a
  visible border) so the meaning is not lost.
- Chat list: row height ~32–36, no separate 56 px status block;
  status line becomes a single 9 pt line `nick · id · чатов: N`
  (no "черновик net472, UDP LAN…").
- Search box as now.
- Unread: bold text only (no custom colour).
- Chat list already exists in MainForm; after B1 the conversation page replaces
  the list content, so no second sidebar.

#### 3.3 Conversation page / ChatForm

- Remove the duplicated sidebar (`_sidebar`, 380 px) from the conversation UI.
- Messages list: load **last N (proposed 50)** via paged query; add
  "Показать ещё" button at the top (uses existing
  `ListMessagesPageDescAsync` pattern; verify query direction).
- Composer: multiline TextBox (2 lines) + **Отправить** +
  **Вложение ▾** («Голос», «Фото», «Файл») + **Ещё ▾** («Путь доставки»,
  «Заблокировать», «Команды бота»).
- Remove emoji buttons; all labels are localized strings.
- Cache bold font (one instance), no per-paint allocation.
- Debounce resize re-measure (e.g., 120–150 ms timer); measure only when
  width actually changes.
- Keep delivery path / block / bot commands functionality but in menu.

#### 3.4 Settings

- Tabs → 2: **Основные** (profile; language; economy; UDP/LAN; ML-KEM) and
  **Дополнительно** (routing params; power-user options). Profile fields may
  stay on the first tab; scroll within tab.
- Footer: **Сохранить**, **Закрыть**; export/import keys, share profile,
  about → "…" menu button.
- Dialog size ~640×480, min 600×420, AutoScroll.

#### 3.5 Secondary dialogs

- `GroupsHubForm`: list + Создать/Войти (double-click to open); remove long
  delivery note.
- `GroupChatForm`: same composer simplification; info/invite in a menu.
- `LanScanForm`: list + Сканировать + Написать; details in tooltip; hint
  text wraps at form width.
- `AddChatForm`: fold public-key/host/port into "Дополнительно" expander;
  keep QR-from-file; size 480×380, resizable.
- `QrPreviewForm`: 400×480; QR drawn nearest-neighbor 1:1 (crisp, cheap);
  no image interpolation.
- `PasswordPromptForm`, `ProfileForm`, `ProfileShareForm`: `MaximumSize` 360–420,
  AutoScroll, same 9 pt font.

#### 3.6 256 colours / Win7

- Use `SystemColors` / system control colours; no custom dark palette, no
  `Opacity`, no alpha blending; no gradients.
- Replace emoji with text labels (mandatory on Win7 regardless of colours).
- Detect a compatibility mode when `Screen.PrimaryScreen.BitsPerPixel <= 8`
  or `SystemInformation.HighContrast`:
  - language flags → plain text language names;
  - photo avatars → monogram initials (no bitmap);
  - group avatar PNG → simple monochrome glyph / initials;
  - keep QR (pure black/white) — it is essential and colour-safe.
- State indicators: dot + label text (e.g. `● Server on`), so meaning does not
  depend on the dot colour.
- Custom-drawn list colours: replace `#009999` peer message colour with
  `SystemColors.WindowText` / bold; `#666666` preview → `SystemColors.GrayText`.
- Verify with Windows 7 High Contrast white/black schemes.

#### 3.7 Performance

- `MainForm` refresh timer 4000 ms → 10 000–15 000 ms; stop while minimized;
  one reload on activation; skip DB reload when no list-changed event occurred.
- Chat list uses existing object list; avoid `Items.Clear()` on every timer tick
  if the item set is unchanged (compare hash) — reduces flicker/LB churn.
- Conversation: paging (50) + incremental append; no full history reload.
- Images: downscale avatars once (e.g., 64×64), dispose `Bitmap`s; no cache of
  large decoded images.
- Release logging already `Error+` (nlog.config); keep it.
- Avoid `Thread.Sleep`; avoid new font allocations per item.
- Startup: leave synchronous service init as is; measure and defer only if
  baseline exceeds budget.

#### 3.8 Localization

- All new labels reuse existing keys; add keys only if new labels are needed
  (`header.*`, `chat.attach`, etc.), in all 6 catalogs.
- Menu texts and short labels must be short in every language at 800×600.

## 4. Infrastructure

Work branch: `feature/TRL-105-maui-usability` (per product owner; ticket TRL-106).

| Environment | Required | Existing / gap | Owner / notes |
|-------------|----------|----------------|---------------|
| dev | Windows + .NET Framework 4.7.2 reference assemblies; build x86/x64 | exists | `dotnet build … -p:Platform=x86` |
| test VM | Windows 7 SP1 x86, 1 vCPU, 1 GB RAM, 800×600 display, 8-bit colour; second VM x64 1920×1200 32-bit | **to create** | needs a Win7 SP1 image + KB4054530; test High Contrast too |
| prod | same legacy devices | n/a | no server-side changes |

QA matrix: resolutions 800×600, 1024×768, 1366×768, 1920×1200; 8-bit and
32-bit colour; Windows 7 SP1 x86 (1 CPU / 1 GB) and Windows 7 x64; 96 DPI;
High Contrast theme.

Measurements to take on the VM: idle CPU over 10 min, working set, time to open
chat list, time to open chat, memory after 20 min.

## 5. Responsible

- **Assignee (YouTrack):** Igor (Evdokimov).
- **Reviewers / QA contact:** TBD.
- **Approval:** pending (draft only).

## 6. Open questions (need answers before the spec is final)

1. **256 colours:** is this a hard requirement, or should the app merely not
   break in 8-bit mode?
2. **Compatibility mode trigger:** automatic (bits-per-pixel / High Contrast) or
   a user setting "Компактный режим"?
3. **Typography:** is 9 pt acceptable as the base for all WinForms screens
   (for comparison MAUI uses phone-sized fonts)?
4. **Supported locales:** still all 6 including Chinese on Windows 7 fonts?
5. **Targets:** confirm the proposed CPU/RAM budgets and the reference VM spec.

## 7. Implementation status (TRL-106, in progress)

Implemented in the first pass:

- `AppForm`: 9 pt Segoe UI base font, `AutoScaleMode.Font`; `UiMetrics.FitToScreen`
  clamps forms to the working area and maximizes when the preferred size does not
  fit (used by MainForm, ChatForm, AddChatForm, QrPreviewForm, LanScanForm).
- Main toolbar: all 7 buttons in one row as colored 24×24 PNG pictograms
  (`Resources/tb_*.png`, generated by `plans/_gen_winforms_toolbar_icons.py`,
  shown via `button.Image` in the designer) with localized tooltips /
  accessible names; low-color / High Contrast falls back to text captions.
  Chat list rows 32 px, status line shortened.
- Single-window navigation: MainForm hides while the chat window is shown in the
  same screen rectangle; closing the chat (or the new "← Back" button) returns to
  the list. ChatForm's sidebar is collapsed; sidebar queries are skipped.
- Composer: `Вложение ▾` (voice / photo / file) + `Ещё ▾` (delivery path / block /
  bot commands) + `Отправить`; emoji buttons are gone; hidden legacy buttons keep
  the existing handlers.
- Messages: page size 50 via `ListMessagesPageDescAsync`, "Показать ещё" loads
  earlier messages; refresh reloads the loaded extent only.
- Performance: MainForm refresh timer 10 s, stopped while hidden/minimized;
  resize re-measure debounced (150 ms); bold list font cached.
- Crash on opening a chat fixed: MainForm is run with `Application.Run`, not
  `ShowDialog` (a modal ShowDialog loop ends when the form is hidden, and the
  single-window navigation hides MainForm while a chat is open). Logout now
  returns to login via a `RetryLoginRequested` flag; unhandled exceptions go to
  the NLog file.
- 256 colors / Win7: language flags replaced by names and group avatar by a
  monochrome glyph when `UiMetrics.IsLowColor`; message/preview custom colours
  replaced with `SystemColors`.
- Settings: compact 640×480 dialog; footer is Сохранить / Ещё / Закрыть; export
  keys/profile, share profile and About moved into the "Ещё" menu.
- New localization keys `chat.attach`, `chat.show_earlier` in all 6 languages.
- Chat composer input keeps the designer `MinimumSize` (height 35) and
  `ApplyListRowMetrics` includes it in the computed bottom-panel height.

Build unblock (pre-existing breakage): Fx48 project now links the two messenger
cache entities, uses net472-compatible null checks / Math.Min-Max; the MAUI-only
`GroupInviteIngressHost` is no longer linked into WinForms.

Not done yet (next pass):

- merge Settings tabs into 2 (currently Profile / Network / Routing / Language);
- avatar photo → initials fallback on low-color displays;
- QR preview: nearest-neighbour scaling;
- remaining secondary dialogs: AutoScroll/resize audit;
- QA matrix on the Win7 SP1 VM (800×600, 256 colors, 1 CPU / 1 GB).
