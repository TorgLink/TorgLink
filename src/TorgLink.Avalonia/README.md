# TorgLink.Avalonia (TRL-53)

Linux-capable desktop prototype host for TorgLink on **Avalonia / net10.0**.

Uses the modern ShortP2P client stack (same family as Web/MAUI), not WinForms Fx48.

## Scope v0

- Login / register (+ session restore)
- Chat list + add chat by network id
- Text chat
- Messenger servers (add / toggle / recheck / delete)
- Max **3** concurrent chat P2P sessions
- App data directory mode **0700** on Unix

Out of scope: BLE, LoRa, camera, voice/video, attachments, full routing UI.

## Run

```bash
dotnet run --project src/TorgLink.Avalonia/TorgLink.Avalonia.csproj
```

Optional data directory override:

```bash
export TORGLINK_AVALONIA_DATA_DIR=/path/to/data
```

Default data path: `LocalApplicationData/TorgLink/Avalonia` (`~/.local/share/TorgLink/Avalonia` on Linux).

## Linux notes

- Needs a desktop session with Avalonia native dependencies (Skia / X11 or Wayland as provided by Avalonia.Desktop).
- BLE is a no-op; messaging is expected via messenger-server HTTPS (and LAN UDP when available).
- Session/DB files are owner-only (`0700` on the data directories). This does not encrypt at rest and does not protect against root.
