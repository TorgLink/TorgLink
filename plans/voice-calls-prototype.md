# Voice-call experimental prototype

Status: **experimental first slice, not merge-ready**.

- Worktree: `E:\AISandbox\TorgLink-voice-calls`
- TorgLink branch: `experimental/voice-calls` from `dev/0.3`
- ShortP2P branch: `experimental/voice-calls` from the `dev/0.3` submodule commit `893edf16`
- Spec draft: [`voice-calls-spec-draft.md`](./voice-calls-spec-draft.md)

## What is in this slice

The first slice implements the **server-relayed** path end to end:

- in-memory call signaling and relay reservation on the messenger server;
- a UDP media relay that forwards opaque Opus frames and stores no media;
- a relay-capacity endpoint using the agreed formula;
- a MAUI call screen with outgoing/incoming invite, accept/reject, hang-up, and manual symmetric rate changes;
- a phone button in the TorgLink.Maui chat composer (next to the attachment icons) that opens the same call screen;
- app-level incoming-call watcher that opens the call screen with Accept/Reject from any page;
- on-device capture/playback, Opus encode/decode, AEC and NS for Windows MAUI (SoundFlow + WebRTC APM);
- on-device capture/playback and AEC/NS for Android (AudioRecord/AudioTrack, platform AEC/NS, Concentus);
- runtime AEC and noise-suppression switches on the TorgLink call screen, with a live NS level picker (Low/Moderate/High/VeryHigh);
- a looped caller ringback (`zoomer_loop`) while the invite is waiting for an answer, with a cosine fade-in and fade-out at every repeat;
- per-call recording on either participant's side: local + far-end PCM is mixed and saved as low-bitrate M4A/AAC under `Documents/torgLink` (Linux: `~/torgLink`);
- recording state in call signaling (`RecordingByMe` / `RecordingByPeer`), plus a text notice and localized female-voice notices “The call is being recorded.” / “Call recording has stopped.” for the remote party;
- a voice-call noise-suppression setting in the P2P routing settings page (ShortP2P.MauiApp and TorgLink.Maui).

The P2P one-hop path, automatic QoS feedback, DTLS-SRTP/E2E media encryption, and push notifications for a closed/background app are **not** in this slice.

## Server API added

All call routes are under `/api/v1` and, except server-tech capacity, require the normal client JWT:

| Method | Route | Purpose |
|---|---|---|
| POST | `/calls/invite` | Create an in-memory invite and target an online subscriber |
| GET | `/calls/pending` | List pending invites for the callee |
| POST | `/calls/accept` | Accept and atomically reserve one relay |
| POST | `/calls/reject` | Reject the invite |
| GET | `/calls/state?callId=...` | Poll state, relay token/slot, generation, bitrate |
| POST | `/calls/end` | End the call and release the relay |
| POST | `/calls/rate` | Change the symmetric target bitrate with generation check |
| POST | `/calls/recording` | Start or stop recording for the current participant; exposed in call state as `RecordingByMe`/`RecordingByPeer` |
| GET | `/server-tech/relay-capacity` | Anonymous aggregate capacity snapshot |

The relay uses UDP, default port `17600`. A media datagram is:

```text
[8-byte call relay token][1-byte slot 0/1][Opus payload]
```

The server strips the header, registers the sender endpoint for the slot, and forwards the payload to the other slot. It does not decode or buffer audio. The first datagram from a slot is dropped until the other slot has sent at least once; call audio starts with a few lost frames and then flows.

## Server configuration

`src/Server/ShortP2P.MessengerServer.Api/appsettings.json` has a `Calls` section:

```json
"Calls": {
  "Enabled": true,
  "AdvertisedHost": "192.168.0.102",
  "RelayUdpPort": 17600,
  "MaxRelaysInSettings": 10,
  "MaxIngressKbps": 100000,
  "MaxEgressKbps": 100000,
  "MaxIngressPps": 20000,
  "MaxEgressPps": 20000,
  "PerRelayIngressKbps": 46,
  "PerRelayEgressKbps": 46,
  "PerRelayIngressPps": 50,
  "PerRelayEgressPps": 50
}
```

For two devices, set `AdvertisedHost` to the server's LAN address that both devices can reach. The client uses `AdvertisedHost` and `RelayUdpPort` from the call state. This worktree currently advertises `192.168.0.102` (the dev workstation Wi-Fi address); change it when the server network changes. A loopback value such as `127.0.0.1` makes a remote phone send UDP to itself, so the server sees no media; the relay logs a warning at startup and reports `peer-not-seen-yet` for local datagrams.

Capacity is:

```text
MaxRelaysByThroughput = min(
  floor(MaxIngressKbps / PerRelayIngressKbps),
  floor(MaxEgressKbps / PerRelayEgressKbps),
  floor(MaxIngressPps / PerRelayIngressPps),
  floor(MaxEgressPps / PerRelayEgressPps)
)
MaxRelays = max(0, min(MaxRelaysInSettings, floor(0.8 * MaxRelaysByThroughput)))
FreeRelays = max(0, MaxRelays - ReservedRelays)
```

`PerRelay*` is the worst-case 12 kbit/s per direction, 40 ms frame, full server cost (ingress+egress, headers, QoS reserve, relay header). Calls in this slice use 60 ms frames, so the reservation is conservative.

## Running the prototype

1. Start the server:

   ```powershell
   dotnet run --project src\Server\ShortP2P.MessengerServer.Api --launch-profile https
   ```

2. Start two MAUI clients on Windows (same build), register/login two accounts, add each other as a chat contact.
3. On the caller device open the chat and press the phone icon in the composer, then press **Call**. On the callee device the app-level watcher opens the call screen automatically with **Accept/Reject** (the app must be running and logged in).
4. Press **Accept** on the callee. The caller selects a server where the peer is online and `FreeRelays` is highest; the callee accepts on the same server.
5. Audio starts on Windows (SoundFlow + WebRTC APM) or Android (AudioRecord/AudioTrack + platform AEC/NS); both use Concentus Opus 48 kHz mono, 60 ms frames. Use **Lower/Raise 2 kbit/s** to change the symmetric target; the server tracks the generation and both clients poll and apply it. **Hang up** ends the call and releases the relay.

On the call screen, **Echo cancellation (AEC)** and **Noise suppression (NS)** can be toggled at any time, including during an active call; NS also has a level picker. Changes are applied immediately to the local audio engine. The initial NS level comes from the P2P routing setting; AEC starts enabled. If the platform reports AEC or NS as unavailable (some Android devices), that switch is disabled after audio starts. AEC cancels echo from the device's own speaker; two devices in the same room can still feed back at high volume because of nonlinear echo and the other device's speaker — keep the volume moderate and expect partial, not complete, echo reduction.

While an outgoing call is in the `Invited` state, the caller hears the packaged `zoomer_loop` sound. It stops on accept, reject, end, hang-up, page close, or a call-state polling error. The loop assets are generated from `assets/sounds/zoomer.ogg` by `scripts/prepare-call-ringtone.py`: a 300 ms cosine fade-in at the start and a 500 ms cosine fade-out at the end remove the abrupt repeat boundary. Windows plays `zoomer_loop.wav`; Android plays `zoomer_loop.ogg`.

The noise-suppression level is in the P2P routing settings screen (`Voice-call noise suppression`, Off/Low/Moderate/High/VeryHigh, default High). AEC is always enabled for call audio.

TorgLink.Maui uses the same call screen from the phone icon in the chat composer; its noise-suppression setting is under Settings → P2P routing → Voice-call noise suppression.

## Call diagnostics

The prototype writes call diagnostics to files so a failed call can be diagnosed without a debugger:

- **Server:** `ShortP2P/src/Server/ShortP2P.MessengerServer.Api/bin/Debug/net10.0/logs/server-yyyy-MM-dd.log`
  next to the server binaries. The file logger keeps `ShortP2P.MessengerServer.Api.Calls.*` at Information and
  all other categories at Warning, so request traffic from other subsystems does not flood it.
- **Windows client:** `src/TorgLink.Maui/bin/Debug/net10.0-windows10.0.19041.0/win-x64/logs/dd.MM.yyyy.log`.
- **Android client:** `Android/data/com.torglink.maui/files/logs/dd.MM.yyyy.log` in shared storage (or the app
  files directory fallback), and the same file is shown in the app under **Settings → Logs**.

Look for these lines in order:

| Stage | Server log | Client log |
|---|---|---|
| Relay advertised | `Voice relay listening on UDP 17600; advertised relay host=...` | `Call media starting: ... relay=<host>:<port> slot=...` |
| Invite/accept | `Call invite ...`, `Call accepted ... relay=...` | `Call invite sent`, `Call accept clicked`, `Call accept result` |
| UDP both ways | `Voice relay first datagram from ...`, `Voice relay first forward from ... to ...`, periodic `forwarded` | `Voice media transport starting`, `Voice media TX`, `Voice media RX` |
| Android audio | — | `Android audio start requested`, `Android AEC`, `Android NS`, `Android audio capture encoded`, `Android audio RX queued`, `Android audio playback` |

A missing `Voice relay first datagram from <phone-ip>` while the phone shows `Voice media TX` means the phone is not reaching the server's UDP port (wrong `AdvertisedHost`, wrong network, or a firewall). A server line ending in `reason=peer-not-seen-yet` means only one side has reached the relay. Relay tokens are not written to logs.

## Verification done

- `dotnet build` for the server API: passes.
- `dotnet build src\ShortP2P.MauiApp -f net10.0-windows10.0.19041.0`: passes, 0 errors (pre-existing warnings only).
- `dotnet build src\TorgLink.Maui -f net10.0-android -p:IncludeAndroid=true -p:RuntimeIdentifier=android-arm64`: passes, 0 errors.
- Signed `android-arm64` APK published; installable with the CI debug keystore.
- `dotnet build src\Fx48\ShortP2P.Client.Fx48.csproj`: passes, 0 errors (shared settings compile for the net472 client).
- Full server test suite: 293 passed, 0 failed.
- 8 new server tests in `src/Server/ShortP2P.MessengerServer.Tests/Calls/CallServiceTests.cs`: capacity formula, settings cap, reserved/release, relay exhaustion, rate generation/limit, UltraEconomy fixed 6, relay hub slot forwarding.
- Recording signal test added: caller arming recording at invite, callee seeing `RecordingByPeer`, both sides setting/clearing their own flag, and flags clearing on call end (9 call tests total, 9/9 pass).
- Live HTTP signaling test: register two users → invite → pending → accept (slot 0/1, free relays 10→9) → rate 8→10 → end (free relays 10). 
- Live UDP relay test: one direction forwarded after both slots registered. Both-slot media flow follows the same code path; the first packet from a slot is dropped before the peer is known.
- Windows audio engine smoke (run by the audio-engine task against real default Windows audio devices): 28 checks passed — 40/60 ms Opus frames, AEC wired to the playback reference, NS Off/High/VeryHigh reaching APM, mute/silence, invalid-frame error handling, stop/restart/dispose. AEC echo-cancellation quality was not acoustically measured with a loopback rig.
- Android audio path builds for `android-arm64`; it uses `AudioSource.VoiceCommunication` and platform `AcousticEchoCanceler`/`NoiseSuppressor` where available. It has not yet been exercised on a physical Android device.
- Runtime audio-processing controls build for Windows and Android: Windows toggles `WebRtcApmModifier.EchoCancellation.Enabled` and applies NS levels to the APM; Android calls `AcousticEchoCanceler.SetEnabled` and `NoiseSuppressor.SetEnabled`. Live AEC/NS quality was not acoustically measured.
- Ringback assets build for Windows and Android; the signed APK contains `assets/zoomer_loop.ogg` and `assets/zoomer_loop.wav`. The repeat boundary was checked to be near zero on both sides; live playback on hardware is still to be confirmed.
- Call recording builds for Windows and Android. Windows Media Foundation AAC encoding at 16 kHz mono was verified at 8 and 12 kbit/s; the APK contains 12 localized Ogg Opus notice assets.
- Live Windows-side recording was verified in a real two-device call (2027-01-02 13:46–13:47): recording started/stopped from the call screen, the server logged both recording changes, and `C:\Users\Igor\Documents\torgLink\call_20270102-134702_AlexRenner_avg8kbps.m4a` was created (11.97 s, 13.7 KB). `ffmpeg` identifies M4A/MP4 AAC-LC 16 kHz mono 8 kbit/s, decodes it cleanly, and reports mean −20.5 dB / max −2.5 dB (not silent). Android-side MediaCodec recording and audible remote-voice notices still need a physical-device check.

Two-device calls have been exercised in the lab (signaling, relay, AEC/NS toggles, media flow and Windows-side recording).

## Known limitations of this slice

- **No P2P path yet.** The call screen always uses the server relay. P2P one-hop signaling/media is the next slice.
- **No E2E media encryption.** Opus frames currently travel as plaintext payloads between client and UDP relay. The signaling uses the existing JWT/pinned TLS HTTPS connection, but media is not SRTP/DTLS-SRTP. Do not use outside the lab.
- **QoS is manual.** The call screen changes the rate by button; RTCP/receiver reports, automatic decrease/increase, FEC, and jitter-buffer adaptation from the Spec are not implemented yet.
- **Call control is polling/HTTP, not the final real-time transport.** The server API is an experimental in-memory coordinator; no call data is persisted.
- **In-app incoming calls only.** The watcher polls pending invites and opens the call screen; there is no push notification when the app is suspended or closed.
- **Android audio is device-dependent.** Platform AEC/NS availability and tuning vary by phone; explicit effects can be unavailable and the audio path still falls back to the platform `VoiceCommunication` source. Physical-device testing is still required.
- **AEC is not a feedback eliminator.** It cancels the local speaker-to-mic echo path and depends on the device, volume, and echo path. When two devices are close together, moderate volume or a headset is still needed; disabling AEC/NS is useful for comparison only.
- **Recording is a prototype.** It mixes both directions to 16 kHz mono; the M4A/AAC encoder target is rounded to a supported low bitrate (8 or 12 kbit/s) derived from the average call bitrate in the 6–12 kbit/s range, and the average is recorded in the filename/log. The recording lives on the recording participant's device; there is no upload, transcription or playback UI yet.
- **Android recording uses MediaCodec/MediaMuxer.** It is compile-verified only; the public `Documents/torgLink` directory may be unavailable under scoped storage, in which case the file falls back to app-private storage. Platform behaviour still needs a physical-device check.
- **Remote recording notice depends on state polling (~0.6 s).** If the remote call screen is closed before recording starts/stops, no text or voice notice can be shown/played. The notice voice prompts are bundled female neural-voice Ogg Opus clips (~12 kbit/s) in all six UI languages; they are generated by `scripts/generate-recording-notices.py`.
- **No call history**, no offline calls, and no multi-party calls.
- **Single server selection is caller-driven.** The callee accepts on the same server; independent candidate exchange/reservation negotiation is simplified.

## Next steps

1. Add the direct one-hop P2P signaling/media path and device-side mode selection.
2. Add per-call DTLS-SRTP (or equivalent AEAD) with identity-bound fingerprints; the relay should only see ciphertext.
3. Implement RTCP/receiver feedback and the symmetric rate-change acknowledgment state machine; remove manual-only control.
4. Add push/background incoming-call notifications outside the running app.
5. Add a real-time signaling transport and server load/admission tests.

## Call recording and recorded-call notice

- The call screen has a **Record call** switch. Recording can be armed before the invite or during a call; the caller's choice is carried by the invite, and either participant can start/stop their own recording through `POST /calls/recording`.
- The recorder stores local microphone and decoded far-end PCM, mixes them, downsamples 48 kHz to 16 kHz mono, and writes a temporary WAV. On stop it encodes M4A/AAC, deletes the temporary WAV, and reports the saved path in the call screen and logs.
- Final format: **M4A/AAC**. Average call bitrate across all rate changes is tracked for the whole call; the encoder target is rounded to a supported low bitrate (8 kbit/s for average ≤ 9, 12 kbit/s otherwise) and the average is included in the filename (`call_<date>-<time>_<peer>_avg<N>kbps.m4a`).
- Save location: Windows `Documents\torgLink`; Linux `~/torgLink`; Android tries public `Documents/torgLink` and falls back to app-private storage if the system refuses access.
- Signaling exposes `RecordingByMe` and `RecordingByPeer` in call state. When peer recording becomes active/inactive, the remote screen shows/hides a localized text notice and plays a bundled female-voice prompt: start “The call is being recorded.”, stop “Call recording has stopped.” (localized for ru/en/de/es/fr/zh). Ending the call clears recording flags and triggers the stop prompt on the other side while its call screen remains open.
- The source phrases for the 12 notice clips and the generation script are tracked in the repository; clips are Ogg Opus at 12 kbit/s target.
