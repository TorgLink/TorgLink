# TorgLink.Avalonia (TRL-53)

Linux-capable desktop prototype host for TorgLink on **Avalonia / net10.0**.

Uses the modern ShortP2P client stack (same family as Web/MAUI), not WinForms Fx48.

Requires ShortP2P with messenger payload **v2** (session cipher). Older submodule tips that only know payload v1 fail with `Unsupported server payload version: 2` against current servers.

## Scope v0

- Login / register (+ session restore)
- Chat list + add chat by network id
- Server contact search (GetClients) + open chat
- Text chat
- Binary attachments: image/file send + download/open (no compression)
- Messenger servers (add / toggle / recheck / delete)
- App data directory mode **0700** on Unix

Out of scope: BLE, LoRa, camera, voice capture, attachment compression, full routing UI.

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
- BLE is a no-op.
- **Server-only transport** (`AppPaths.ServerOnlyTransport`): UDP/LAN invite/presence, Bluetooth, and gossip route updates are off; chats are pinned to messenger-server delivery.
- Session/DB files are owner-only (`0700` on the data directories). This does not encrypt at rest and does not protect against root.
