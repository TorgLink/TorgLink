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
- on-device capture/playback, Opus encode/decode, AEC and NS for Windows MAUI;
- a voice-call noise-suppression setting in the P2P routing settings page (ShortP2P.MauiApp and TorgLink.Maui).

The P2P one-hop path, automatic QoS feedback, DTLS-SRTP/E2E media encryption, and Android audio are **not** in this slice.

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
  "AdvertisedHost": "127.0.0.1",
  "RelayUdpPort": 17600,
  "MaxRelaysInSettings": 100,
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

For two devices, set `AdvertisedHost` to the server's LAN address that both devices can reach. The client uses `AdvertisedHost` and `RelayUdpPort` from the call state.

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
3. On both devices open the chat and press **Call** (toolbar). The first slice polls incoming invites only on this screen, so both devices must be on the call screen.
4. Press **Call** on one device. The caller selects a server where the peer is online and `FreeRelays` is highest. The callee presses **Accept**.
5. Audio starts on Windows: SoundFlow capture + WebRTC APM (AEC + NS) + Concentus Opus 48 kHz mono, 60 ms frames. Use **Lower/Raise 2 kbit/s** to change the symmetric target; the server tracks the generation and both clients poll and apply it. **Hang up** ends the call and releases the relay.

The noise-suppression level is in the P2P routing settings screen (`Voice-call noise suppression`, Off/Low/Moderate/High/VeryHigh, default High). AEC is always enabled for call audio.

TorgLink.Maui uses the same call screen from the phone icon in the chat composer; its noise-suppression setting is under Settings → P2P routing → Voice-call noise suppression.

## Verification done

- `dotnet build` for the server API: passes.
- `dotnet build src\ShortP2P.MauiApp -f net10.0-windows10.0.19041.0`: passes, 0 errors (pre-existing warnings only).
- `dotnet build src\Fx48\ShortP2P.Client.Fx48.csproj`: passes, 0 errors (shared settings compile for the net472 client).
- Full server test suite: 293 passed, 0 failed.
- 8 new server tests in `src/Server/ShortP2P.MessengerServer.Tests/Calls/CallServiceTests.cs`: capacity formula, settings cap, reserved/release, relay exhaustion, rate generation/limit, UltraEconomy fixed 6, relay hub slot forwarding.
- Live HTTP signaling test: register two users → invite → pending → accept (slot 0/1, free relays 100→99) → rate 8→10 → end (free relays 100). 
- Live UDP relay test: one direction forwarded after both slots registered. Both-slot media flow follows the same code path; the first packet from a slot is dropped before the peer is known.
- Windows audio engine smoke (run by the audio-engine task against real default Windows audio devices): 28 checks passed — 40/60 ms Opus frames, AEC wired to the playback reference, NS Off/High/VeryHigh reaching APM, mute/silence, invalid-frame error handling, stop/restart/dispose. AEC echo-cancellation quality was not acoustically measured with a loopback rig.

Not yet run: a full two-device MAUI GUI call through both clients (HTTP signaling and UDP relay and the audio engine were exercised separately).

## Known limitations of this slice

- **No P2P path yet.** The call screen always uses the server relay. P2P one-hop signaling/media is the next slice.
- **No E2E media encryption.** Opus frames currently travel as plaintext payloads between client and UDP relay. The signaling uses the existing JWT/pinned TLS HTTPS connection, but media is not SRTP/DTLS-SRTP. Do not use outside the lab.
- **QoS is manual.** The call screen changes the rate by button; RTCP/receiver reports, automatic decrease/increase, FEC, and jitter-buffer adaptation from the Spec are not implemented yet.
- **Call control is polling/HTTP, not the final real-time transport.** The server API is an experimental in-memory coordinator; no call data is persisted.
- **Windows audio only.** Non-Windows MAUI has a stub (`IsSupported=false`).
- **No global ringing.** Both clients must have the call screen open; pending invites are polled there.
- **No call history**, no offline calls, and no multi-party calls.
- **Single server selection is caller-driven.** The callee accepts on the same server; independent candidate exchange/reservation negotiation is simplified.

## Next steps

1. Add the direct one-hop P2P signaling/media path and device-side mode selection.
2. Add per-call DTLS-SRTP (or equivalent AEAD) with identity-bound fingerprints; the relay should only see ciphertext.
3. Implement RTCP/receiver feedback and the symmetric rate-change acknowledgment state machine; remove manual-only control.
4. Add Android system AEC/NS and the platform audio path.
5. Add global incoming-call notifications and an invite poller outside the call screen.
6. Add a real-time signaling transport and server load/admission tests.
