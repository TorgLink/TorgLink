# Technical Specification

| Field | Value |
|---|---|
| Ticket | TBD — no YouTrack issue assigned |
| Title | Voice calls: one-to-one full-duplex audio over direct P2P or relayed server path |
| Responsible (YouTrack Assignee) | TBD |
| Status | Draft |
| Date | 2027-01-01 |

## 1. Preamble

This Spec defines the first voice-call capability for TorgLink/ShortP2P: one-to-one, audio-only, full-duplex calls with a voice bitrate of 6–12 kbit/s per direction. Calls are either direct P2P or fully relayed by a server. The server is required to support call signaling and fallback relay, but it is not required in a P2P call.

The design decisions below were captured from the product discussion on 2027-01-01. This is a draft; unresolved items are listed in Section 4.

Related existing work and code:

- ShortP2P already uses Opus for recorded voice messages, with traffic-quality modes of 4/6/24 kbit/s (`ShortP2P.Client/Routing/TrafficQualityMode.cs`). Recorded voice is not a live call path.
- The chat data path uses `P2PSession` with a small packet budget and chat crypto/fragmentation (`ShortP2P/protocol.md`). It is not suitable as the real-time voice transport.
- The messenger server is currently an HTTPS store-and-forward service. It has no call signaling, media relay, or relay-capacity accounting.
- The server has host telemetry (`FreePowers` — CPU/RAM availability, measured every minute and persisted as host telemetry) and a server-selection path based on trust, registered client count, failures, and RTT. `FreePowers` is not a relay-capacity metric and was not wired into server selection.
- The existing P2P transport can use multi-hop mesh paths for chat. For calls, P2P means one direct hop only.

### Out of scope

- group calls, mixing, and multi-party media;
- video calls and screen sharing;
- call recording and server-side call storage;
- PSTN, SIP, and external telephony interoperability;
- calls to offline users and queued/ring-later invitations;
- BLE and LoRa voice, push-to-talk, and voice messages over those transports;
- server-side transcoding or decoding of voice;
- an 18 kbit/s voice profile or 20 ms frames inside the 48 kbit/s hard limit;
- picking a server for the user or forcing a server in a P2P call;
- mid-call migration between P2P and server or between servers in the first version.

## 2. Problem statement

### Goal

Two online users can start a one-to-one audio call that is understandable in both directions at the same time, uses 6–12 kbit/s per direction, and never exceeds 48 kbit/s of network traffic per duplex call. In UltraEconomy mode the call is fixed at the 6 kbit/s lower bound; in other modes the rate adapts dynamically, and both endpoints always use the same negotiated target rate. The call uses a direct one-hop P2P path when available and acceptable; otherwise the whole call — signaling and voice — goes through a server selected by the endpoints. A P2P call works when no server is available. The call service keeps no persistent subscriber data.

### Current behavior

- There is no call signaling, call session, media transport, audio capture/playback path for live calls, or call UI.
- Opus is used for voice recordings; the chat encryption path and mesh relay are designed for store-and-forward chat, not low-latency simultaneous audio.
- The server sends and stores chat messages and forwards some control requests; it does not relay real-time voice and has no relay reservation or capacity endpoint.
- Server selection uses trust, registered client count, rank stats, and subscriber presence/online state. It does not use the existing `FreePowers` host metric or any relay-capacity metric.
- `FreePowers` reflects free CPU/RAM percentage and is persisted in LiteDB as host telemetry, not as subscriber data. It is not enough for relay admission.

### Desired behavior

1. The call is one-to-one and audio-only, with simultaneous two-way voice. The caller and callee are both online and have explicitly consented to the call; there is no auto-answer.
2. Voice is Opus, mono, 6–12 kbit/s per direction. The voice bitrate is the Opus payload rate; the complete network budget is defined in Section 3. In UltraEconomy mode the call is fixed at the 6 kbit/s lower bound. In all other modes the rate is dynamic within 6–12 kbit/s, and both endpoints use the same negotiated target rate: a rate change is sent to the peer as an explicit control message, the peer applies the same rate on its side, and only a confirmed change is treated as active.
3. A call has exactly one mode for its whole lifetime:
   - **P2P mode:** signaling and media both go directly between the two devices. The server is not in the call path.
   - **Server mode:** signaling and media both go through the same selected server. The server relays encrypted media; it does not decode or mix it.
   - Mixed mode is forbidden: P2P signaling with server media, or server signaling with P2P media, is not a valid call state.
4. P2P is preferred when a direct one-hop UDP path exists and passes the call quality checks. If no direct path exists or it is unacceptable, the entire call uses server mode. If no common server with capacity is available, the call fails; it is not silently converted to a mixed mode.
5. P2P means exactly one direct hop. Existing multi-hop mesh relay chains and intermediate nodes are not used for calls. A path through a relay is a server-mode path, not P2P.
6. The server supports both real-time call signaling and fallback relay. It is not required for P2P calls. If the server is unavailable, P2P calls continue to work; server-mode calls and server-only signaling are unavailable.
7. Server selection is made by the endpoints, not by the server. The endpoints consider only servers where both users are online and that support both signaling and relay. Each server publishes a fresh free-relay capacity metric. The endpoints agree on one server, and the server reserves a relay atomically before the call becomes active.
8. The relay-capacity metric is computed by the server as:

   `MaxRelays = max(0, min(MaxRelaysInSettings, floor(0.8 * MaxRelaysByThroughput)))`

   `FreeRelays = max(0, MaxRelays - ReservedRelays)`

   One relay unit is one complete full-duplex call at the maximum profile, not 12 kbit/s of voice alone. `MaxRelaysByThroughput` uses the full per-relay cost, including headers, QoS traffic, relay overhead, packet rate, and a CPU guard where applicable.
9. The call service stores only the minimum active-call state in memory: active connection mapping, call ID, participants, relay allocation, tokens, and call state. It persists no call history, subscriber call data, voice content, or call-detail records. The state is removed when the call or connection ends. Existing host telemetry (`FreePowers`) is host data, not subscriber data; it is outside this restriction.
10. The call fits the hard network limit of 48 kbit/s for the full duplex: 40 ms frames for P2P, 60 ms frames for server mode, with no 20 ms profile under this limit. IPv4, standard RTP/SRTP/UDP headers, one QoS report per second per direction, and no FEC are the baseline assumptions.
11. QoS reports are receiver-to-sender feedback about an active call. They drive proposals for symmetric rate changes and FEC adaptation inside 6–12 kbit/s; a rate change takes effect only after the peer confirms it. Frame duration stays at 40 ms for P2P and 60 ms for server mode. They are not a measure of relay capacity and do not select servers.
12. The first version does not migrate an active call between P2P and server or between servers. A path failure ends the call; establishing a new call in another mode is a later feature.
13. Audio capture, playback, acoustic echo cancellation (AEC), noise suppression (NS), gain control, jitter buffering, and loss concealment run entirely on the device. The server never decodes or processes audio. The noise-suppression level is a user setting in the application settings; AEC remains enabled for call audio.

### Acceptance criteria

- [ ] A one-to-one audio call can be established and ended with both users hearing each other simultaneously at 6–12 kbit/s per direction.
- [ ] A P2P call uses exactly one direct hop for both signaling and media. Server state, server relay traffic, and multi-hop mesh relay are not used for that call.
- [ ] A server-mode call uses one selected server for both signaling and media. It never uses P2P media or a second server, and it does not silently switch modes during the call.
- [ ] When direct P2P is available and acceptable, the call selects P2P. When it is not, the call selects a common server; when no server is available, the call fails without mixed fallback.
- [ ] A P2P call continues to work when the server is unavailable. A server-mode call fails cleanly if its server becomes unreachable.
- [ ] The complete call traffic stays within 48 kbit/s under the baseline IPv4 profile at 6–12 kbit/s per direction. The 40 ms P2P and 60 ms server profiles pass; a 20 ms profile is rejected under the hard limit.
- [ ] Both endpoints always converge on the same target bitrate. UltraEconomy stays fixed at 6 kbit/s; other modes adapt within 6–12 kbit/s. A decrease is sent to the peer and acknowledged, the peer sets its own encoder to the same rate, and no steady-state asymmetric rate remains. A symmetric 12→6 kbit/s drop reduces duplex traffic from about 45.2 to 33.2 kbit/s at 40 ms.
- [ ] QoS reports are authenticated, rate-limited, and bounded; sender adaptation stays inside 6–12 kbit/s, decreases promptly on loss/jitter, increases slowly, and does not oscillate.
- [ ] The server exposes a relay-capacity snapshot with `FreeRelays`, time, and capacity limits; selection among common servers uses the agreed formula; reservation is atomic; failed reservation moves to the next candidate.
- [ ] Ten or more concurrently admitted max-profile relayed calls do not exceed the server's configured relay limit; free-relay accounting returns to the expected value after release and after reservation timeouts.
- [ ] The server has no persistent database rows, files, call history, or subscriber call records created by the call service. After a call ends, its in-memory identifiers and relay allocation are gone. A server restart drops server-mode calls but does not affect P2P calls.
- [ ] Voice media is end-to-end encrypted. The relay cannot decrypt it. P2P signaling and server signaling are authenticated, replay-protected, and bound to the existing subscriber identity.
- [ ] A call to an offline user, a rejected call, a busy callee, a canceled invite, and a timed-out invite do not create a queued call or a server call record.
- [ ] Existing clients that do not advertise the voice capability receive no call UI and do not fail on unknown call signaling. They never auto-answer.
- [ ] The audio path supports full-duplex speakerphone use: echo cancellation, noise suppression, gain control, jitter buffering, and packet-loss concealment are verified on the target devices.
- [ ] AEC and NS run on the device; the server receives and forwards only opaque media frames. The noise-suppression level can be changed in application settings, persists, and is applied to the next call or at runtime.
- [ ] Automated tests cover the bandwidth profile, relay-capacity formula, reservation race, QoS adaptation, symmetric rate-change races and lost acknowledgements, mode atomicity, server-state cleanup, signaling authentication/replay, and path failure. Device/network tests cover direct P2P, relay through the server, NAT failure, packet loss, jitter, and server restart.

### Non-goals

Defined in Section 1. In addition, the first version does not add codec negotiation beyond Opus, does not use 18 kbit/s, does not allow a voice call to be relayed through a chain of peers, does not support independent per-direction target rates, and does not keep call history or missed-call records on the server.

## 3. Technologies and solutions

### Constraints

- **Client platforms:** the first implementation platforms are TBD (WinForms and/or MAUI/Android). The audio path must work with the existing .NET/ShortP2P codebase and existing subscriber identity.
- **Identity:** NetworkId and Ed25519/X25519 identity remain the trust anchors. Call signaling must be bound to the existing authenticated identity; DTLS-SRTP fingerprints must be bound to that identity so a signaling intermediary cannot substitute keys.
- **Server:** the existing messenger server remains the signaling/account authority for server mode, but the call service needs a new real-time signaling path and a media-relay path. Existing chat inbox/forward endpoints are not a substitute for real-time call control.
- **No persistent subscriber data:** the call service may keep only in-memory call state. Existing host-power telemetry is a separate, non-subscriber dataset. If the product rule forbids even that persistent host telemetry, it must be moved to memory or exposed from an external monitor; this is an open decision.
- **P2P path:** only one direct hop is P2P. Multi-hop routing from the chat mesh is not used for voice. No server relay candidate may be used inside a P2P-mode call.
- **Hard bandwidth limit:** 48 kbit/s per duplex call, covering both directions and all call traffic at the subscriber link. This is tighter than a normal internet voice call and constrains frame size, headers, feedback, FEC, and IPv6.
- **Symmetric rate policy:** call speed is a shared state, not an independent per-direction optimization. In UltraEconomy both sides stay at 6 kbit/s; in other modes both sides use the same dynamically negotiated target rate. A rate change is a control message acknowledged by both sides; it is separate from per-direction QoS reports.
- **Compatibility:** the call feature must be capability-gated. Existing clients must ignore the new capability and signaling without crashing or changing chat behavior.

### Solution variants

| Option | Summary | Pros | Cons |
|---|---|---|---|
| **A — WebRTC media stack, custom call signaling, P2P or full server relay (proposed)** | Use Opus/RTP/RTCP/SRTP and ICE/STUN for direct P2P; TURN-like relay for server mode. Keep call signaling as a small application protocol over the existing authenticated channel/server | Proven media/NAT/encryption stack; standard Opus feedback and jitter handling; TURN relay keeps media encrypted; WebRTC-compatible future clients | Large native dependency and build matrix; bridging WebRTC media to the existing identity and server needs work; standard headers/ICE behavior must fit the 48 kbit/s cap |
| B — fully custom UDP media protocol | Own compact header, own RTP-like sequence/timestamp, own AEAD, own jitter/loss handling, own NAT traversal | Smallest header overhead; fits unusual channels; fewer dependencies | NAT traversal, congestion control, replay protection, jitter buffer, and loss concealment become owned risks; no WebRTC interoperability |
| C — server-only calls | Both signaling and media always through a server | No NAT traversal on clients; one selection problem; simpler client | Loses P2P preference and offline/LAN calls; server is a mandatory point of failure and cost; does not match the product decision |

Option A is the chosen direction. Option B is a fallback only if the measured overhead of the WebRTC stack makes 48 kbit/s impossible after compression and framing; Option C is rejected for the first version because it contradicts the P2P requirement.

### Chosen solution

**Option A, with an atomic mode choice: P2P (both signaling and media direct) or server (both signaling and media through the same server).** The call is never mixed. The endpoints choose the mode; the server offers signaling, relay, and relay-capacity data, and performs final admission.

The server's required functions are:

1. real-time call signaling for server-mode calls, with no store-and-forward queue;
2. media relay for server-mode calls, forwarding encrypted RTP/SRTP without decoding or mixing;
3. a relay-capacity snapshot and atomic relay reservation;
4. in-memory active-call state only;
5. policy/configuration for `MaxRelaysInSettings`, relay limits, and admission.

### Technical approach

#### 1. Call modes and path policy

| Situation | Signaling | Media | Result |
|---|---|---|---|
| Direct one-hop P2P path exists and is acceptable | P2P | P2P | P2P call; server is not involved |
| No direct P2P path, common server with free relay exists | Server | Same server relay | Server call |
| Direct P2P fails before the call becomes active | Server (whole call) | Same server relay | Server call; P2P attempt is abandoned before media |
| Direct P2P fails after the call becomes active | — | — | Call ends in v1; no silent server fallback |
| Server fails during a server call | — | — | Call ends; no silent P2P fallback |
| Server is unavailable, direct P2P works | P2P | P2P | P2P call continues |
| No P2P and no server | — | — | Call fails; no queued invite |

- P2P mode is eligible only when both devices can reach each other directly and the direct path passes the quality checks. Existing multi-hop mesh routes, store-and-forward relays, and BLE/LoRa are not eligible.
- The mode is decided before media starts. Changing the mode mid-call is a non-goal for v1.
- A future full handover may keep the call ID and keys while moving both signaling and media to the other mode, but it must not create a sustained mixed state. It is not part of v1.

#### 2. Signaling and call state

An initial call-control protocol (message names and field layout are illustrative; exact wire format is TBD):

- `CallInvite` — call ID, from/to NetworkId, proposed mode, Opus parameters, bitrate range 6–12 kbit/s, proposed rate policy, frame options 40/60 ms, P2P candidates when applicable, server ID when applicable, nonce, timestamp, authentication.
- `CallRinging` — call ID, callee is ringing.
- `CallAccept` — call ID, chosen mode, parameters, rate policy (`Fixed6` or `Dynamic`), server relay allocation/token or P2P media parameters.
- `CallReject` — call ID, reason (declined/busy/unsupported/unsupported mode).
- `CallCancel` — caller cancels before acceptance.
- `CallEnd` — ends an active call; idempotent.
- `CallRateChange` — call ID, generation, target kbit/s, reason, authentication. Proposes a symmetric target rate.
- `CallRateAck` — call ID, generation, target kbit/s, accepted/declined. Confirms that the peer applied or rejected the rate.

Rules:

- Signaling is real-time and authenticated. It is not written to chat history, not put in the chat outbox, and not delivered through the store-and-forward message queue.
- For P2P mode, signaling uses the existing authenticated direct P2P channel between the two devices. It must bypass chat message queues and stores. If no direct P2P signaling path exists, the call cannot be P2P; the endpoints use server mode.
- For server mode, signaling uses the real-time call-signaling service on the selected server. The invitation is not queued for an offline user. If the callee is not online on that server, the invite fails immediately.
- The same call ID is used for the lifetime of the call. A call ID is not reused.
- Glare (both users call each other) is resolved deterministically by NetworkId order; the other attempt is rejected or merged only if both sides agree on one call ID. No duplicate media sessions.
- Ringing/cancel/end/expiry timers are configurable; an unanswered invite expires and leaves no server record. No auto-answer.
- Both endpoints confirm the final mode and call parameters before media starts. A rejection of the proposed mode can lead to a full replan to the other mode before acceptance; it must not create a mixed state.
- Call history and missed-call records are local to the devices. The server does not store them.

#### 3. Media and audio path

- **Media stack:** Opus over RTP/RTCP with SRTP; ICE/STUN for direct P2P; TURN-like relay for server mode. WebRTC is the intended standards baseline; the native .NET integration is an open implementation decision.
- **P2P media:** direct UDP between the two devices, one hop. Only direct candidate pairs are allowed in P2P mode. TURN/relay candidates are not used as a hidden fallback inside a P2P call.
- **Server media:** both devices connect to the selected relay; the relay forwards encrypted SRTP. It does not decode, transcode, mix, or record. Server mode uses the same server for signaling and media.
- **No chat path:** voice does not use `P2PSession`, chat fragmentation, chat queues, or store-and-forward. A separate per-call media flow, keys, and replay window are required.
- **Opus settings:** mono, voice mode (`OPUS_APPLICATION_VOIP`), 48 kHz internal clock, input 8/16 kHz or higher as supported; 6–12 kbit/s; 40 ms P2P / 60 ms server frames; optional DTX/FEC only where bandwidth allows; decoder packet-loss concealment.
- **Audio processing:** acoustic echo cancellation, noise suppression, automatic gain control, jitter buffer, and loss concealment run on the device. These are mandatory for speakerphone use; they may use WebRTC audio processing (the prototype uses SoundFlow's WebRTC APM on Windows) or platform audio APIs. Headset-only support is not sufficient for acceptance.
- **Noise-suppression setting:** the app settings expose an NS level (Off/Low/Moderate/High/VeryHigh, default High). The level is stored locally with the P2P routing settings and passed to the call audio engine at start and on change. AEC is always enabled for call audio; only NS is user-configurable. Server code has no audio-processing path.
- **Transport fallback:** UDP is the primary transport. TCP/TLS media relay is not part of v1; if UDP is blocked, server mode fails unless a later decision adds a TCP/TLS TURN fallback. TCP/TLS is never the P2P path.
- **Failure behavior:** if P2P media fails after the call is active, the call ends; no server media is inserted. If the relay fails, the call ends; no P2P media is inserted.

#### 4. Bandwidth budget

Baseline: IPv4, RTP/SRTP/UDP headers, no header compression, no FEC, one QoS report per second per direction (24-byte report plus about 50 bytes of headers). Headers add about 50 bytes per media packet. Both directions are simultaneous.

| Frame | Voice payload, duplex (6–12 kbit/s per direction) | Headers, duplex | QoS reports, duplex | Total duplex | Verdict under 48 kbit/s |
|---|---:|---:|---:|---:|---|
| 20 ms | 12–24 kbit/s | 40 kbit/s | 1.2 kbit/s | 53.2–65.2 kbit/s | Does not fit even at 6 kbit/s |
| 40 ms | 12–24 kbit/s | 20 kbit/s | 1.2 kbit/s | 33.2–45.2 kbit/s | Fits; at 12 kbit/s only 2.8 kbit/s remains |
| 60 ms | 12–24 kbit/s | 13.3 kbit/s | 1.2 kbit/s | 26.5–38.5 kbit/s | Fits with about 9.5 kbit/s remaining at 12 kbit/s |

Consequences:

- The baseline call profile is **40 ms for P2P** and **60 ms for server mode**. 20 ms is not used under the 48 kbit/s hard limit.
- At 12 kbit/s and 40 ms, the direct P2P call uses about 45.2 kbit/s, leaving 2.8 kbit/s. This is not enough for IPv6, FEC, more frequent QoS reports, or a relay header.
- TURN ChannelData adds about 4 bytes per packet: about 1.6 kbit/s extra duplex at 40 ms. IPv6 adds 20 bytes per packet: about 8 kbit/s extra duplex at 40 ms. Therefore the 12 kbit/s / 40 ms profile is acceptable only on IPv4 direct P2P with minimal QoS and no FEC; a server call uses 60 ms, and IPv6/FEC use 60 ms or lower bitrate.
- Server-side traffic per relayed call is approximately twice the subscriber duplex: at 12 kbit/s / 40 ms about 90 kbit/s of server ingress plus egress, and at 12 kbit/s / 60 ms about 77 kbit/s. At 6 kbit/s / 40 ms it is about 66 kbit/s.
- A 12 kbit/s voice call at 40 ms is approximately 22 kbit/s per direction and 45 kbit/s subscriber duplex, including headers. This full cost is the basis of the relay unit; 12 kbit/s is not the full cost.

Because dynamic rates are symmetric, reducing the target lowers both directions at once:

| Symmetric target rate | 40 ms total duplex, incl. QoS | 60 ms total duplex, incl. QoS |
|---:|---:|---:|
| 12 kbit/s | 45.2 kbit/s | 38.5 kbit/s |
| 10 kbit/s | 41.2 kbit/s | 34.5 kbit/s |
| 8 kbit/s | 37.2 kbit/s | 30.5 kbit/s |
| 6 kbit/s | 33.2 kbit/s | 26.5 kbit/s |

Each 2 kbit/s step lowers total duplex traffic by about 4 kbit/s. A symmetric drop from 12 to 6 kbit/s saves about 12 kbit/s at 40 ms. The server still reserves one relay unit at the maximum profile; the reservation is not reduced when the voice rate drops, so capacity accounting remains safe. The actual relay traffic falls with the rate.

#### 5. QoS and adaptation

- **Rate policy:** UltraEconomy is fixed at 6 kbit/s. Other modes are dynamic within 6–12 kbit/s. If the two endpoints advertise different policies, the stricter policy wins: if either side is in UltraEconomy, both use fixed 6 kbit/s. The policy is agreed at call setup and is not changed by a QoS report.
- **Shared target:** the negotiated target rate is a single call state used by both encoders. QoS reports are per-direction evidence and do not by themselves change the peer's encoder. A rate change is a separate `CallRateChange` control message; both sides apply the same target and confirm it with `CallRateAck`.
- **Control path:** `CallRateChange` and `CallRateAck` use the same authenticated call-signaling path as the call, in its current mode; they are not media packets or chat messages and are not stored.
- **Decrease flow:** either side may detect degradation (from its receiver report, shared-channel congestion, or local policy) and propose a lower rate. The peer validates the range, applies the target to its encoder at the next frame boundary, and acknowledges. The proposer applies on the acknowledgement. If both sides propose decreases at the same time, the lower valid target wins, ordered by generation and sender NetworkId. Decrease promptly, one step at a time (for example 2 kbit/s).
- **Increase flow:** only after both directions meet the quality thresholds for 2–3 clean windows. One initiator (the caller, or the lower NetworkId by deterministic rule) proposes the higher rate; the peer may accept or decline. Both apply only after acceptance. No endpoint increases unilaterally.
- **Scope of a rate change:** only the Opus target bitrate within 6–12 kbit/s. Frame duration remains 40 ms for P2P and 60 ms for server mode; changing frame duration, codec, mode, server, or keys is not part of rate negotiation. In UltraEconomy the bitrate stays at 6 kbit/s; FEC may still be adjusted for quality within the bandwidth budget.
- **No acknowledgement:** if the peer does not confirm, the current rate remains in force; the call does not assume the change. Retry the control message on the call-signaling path. If the peer rejects or does not support the proposed rate, continue at the current rate where possible; if quality is unusable and no agreement is possible, end the call.
- **Trade-off:** on an asymmetric link, lowering both directions also reduces the healthy direction. That is deliberate: the product chooses a shared, symmetric rate to save the shared channel and keep state simple. Independent per-direction rates are not supported in v1.
- **Receiver report:** call/stream ID, report sequence, observation window, packets received/lost, delay variation, round-trip time, jitter-buffer underruns/overruns, and accepted/received rate. Target 16–32 bytes plus transport headers.
- **Cadence:** one report per second in a stable call; 250–500 ms when loss/jitter is elevated; one immediately after media starts and after a network change. RTCP with early feedback or a compact application report may be used; plain RTCP’s default multi-second interval is too slow.
- **Sender control:** adjust Opus bitrate within 6–12 kbit/s only through the symmetric rate policy above; optionally adjust FEC/DTX and jitter-buffer target. Codec, sample rate, transport mode, server, and keys are not changed by a QoS report.
- **Control law:** decrease quickly, increase slowly. Initial proposal: on loss above 5% for two consecutive windows, reduce by 2 kbit/s; on loss below 1% and delay variation below 30 ms for 2–3 clean windows, increase by 2 kbit/s; at most one change per 1–2 seconds. These values feed a rate proposal, not a unilateral encoder change. Do not increase without fresh reports; hold or reduce if reports stop. These values are initial and must be tuned in network tests.
- **At the 6 kbit/s floor:** do not decrease below 6. The 40/60 ms frame profile remains; FEC may be enabled if the budget allows. In UltraEconomy the rate stays fixed at 6 kbit/s and only FEC/jitter-buffer tuning is allowed. If quality remains unusable, end the call rather than silently changing mode.
- **Security:** reports are authenticated within the call, bound to the call/stream, replay-protected, rate-limited, and clamped to 6–12 kbit/s. A single forged or stale report must not force the minimum.
- **Server role:** the relay may measure its own queue delay and packet drops and use them as operational health data. It does not decode voice and does not replace end-to-end QoS feedback.
- **Capacity separation:** QoS reports describe an active call; they are not used to compute `FreeRelays` or to decide whether a server can accept a new call. Historical per-server quality may later inform server health, but it is not capacity.

#### 6. Relay capacity, server selection, and reservation

**Relay unit.** One relay unit is one complete full-duplex call at the maximum profile (12 kbit/s per direction, 40 ms worst-case frame basis), including RTP/SRTP/UDP/IP headers, QoS, relay overhead, and packet-rate cost. The 12 kbit/s voice payload is only the codec part of the unit. A 6 kbit/s call still reserves one relay unit in v1; variable-size reservations by voice bitrate are out of scope. Symmetric rate reduction lowers actual relay traffic but does not free the relay slot; the slot is released only when the call ends or the reservation expires.

**Capacity calculation:**

```text
MaxRelaysByThroughput = min(
    floor(B_in  / b_relay_in),
    floor(B_out / b_relay_out),
    floor(P_in  / p_relay_in),
    floor(P_out / p_relay_out),
    optional CPU term
)

MaxRelays = max(0, min(
    MaxRelaysInSettings,
    floor(0.8 * MaxRelaysByThroughput)
))

FreeRelays = max(0, MaxRelays - ReservedRelays)
```

- `B_in`/`B_out` are the server's configured or measured safe bandwidth limits in each direction; `P_in`/`P_out` are the packet-rate limits. `b_relay_in/out` and `p_relay_in/out` are the full per-relay costs for the worst-case maximum profile.
- The 0.8 factor is a safety margin on throughput. It is not applied to `MaxRelaysInSettings`; an administrative cap below the throughput cap is intentional. Round down; there are no fractional relays.
- `MaxRelaysInSettings` is a server setting. `0` disables relay while signaling may still work. The setting is not subscriber data and may live in server configuration.
- CPU and RAM are not captured by bandwidth alone. Include a measured CPU/packet-rate cap in `MaxRelaysByThroughput` or add a separate `MaxRelaysByCpu` term. Existing `FreePowers` may be used as a health guard, but it is not the relay-capacity metric and must not be the sole basis for admission.
- The relay service publishes an aggregate snapshot: server ID, `MaxRelays`, `ReservedRelays`, `FreeRelays`, measuring time, expiry/TTL, and the relevant limits. It contains no subscriber identifiers. Recompute on reservation and release; a once-per-minute value is too stale for selection.
- The server is authoritative at admission. A metric snapshot is advisory for choice; reservation is the final check.

**Selection procedure (devices decide):**

1. Both endpoints build candidate sets: the direct one-hop P2P path and the common servers where both are online and which support signaling and relay. Existing presence/list-server data may be used; no persistent call data is required.
2. Apply the P2P preference. If a direct path exists and passes the direct-path quality check, use P2P. Otherwise choose a server from the common set.
3. For each common server, use a fresh snapshot and compare `FreeRelays` (equivalently, the number of calls of the required profile it can still admit). Prefer the highest `FreeRelays`; tie-break by lower RTT to the server, higher trust, then stable server ID. A server with high percentage free but small absolute capacity does not beat a larger server with more free relays.
4. The caller proposes the chosen server and parameters; the callee verifies its own reachability/presence and confirms, or proposes another candidate. Both must end on the same server and mode.
5. The server atomically reserves one relay unit. If reservation fails, try the next candidate. If no server admits, the call fails; do not fall into a mixed state.
6. On call end, release the reservation. Reservations also expire on timeout/disconnect so a crashed client cannot leak a slot. Server restart loses in-memory reservations and ends server-mode calls; P2P calls are unaffected.

**Load and abuse:** many devices may choose the most free server at once; reservations and the 0.8 margin prevent oversubscription, and tie-breaks reduce herding. Capacity metric is self-reported by the server; use trusted servers, fresh timestamps, and server-side admission. A server with stale or unavailable capacity data is not eligible for call selection.

#### 7. Server data handling and privacy

- Call-service state is in memory only: active connection mapping, call ID, participant NetworkIds, relay address/port allocation, per-call tokens, timers, and reservation counters. No database, file, call history, CDR, or offline invitation is created.
- On call end, disconnect, timeout, or server restart, active call identifiers and allocations are removed. After a call, the server has no persistent record of who called whom, when, or which relay was used.
- Voice content is end-to-end encrypted. In server mode the relay sees packet metadata (addresses, ports, sizes, timing) and call state while the call is active, but cannot decode the audio.
- Call-service logs must not contain participant identifiers, IP addresses, or per-call history. Aggregate operational counters (active relay count, admitted/denied calls, capacity) are allowed without subscriber identifiers.
- Offline calls are impossible: there is no server queue and no ringing when the user is not connected. Missed-call/call-history records, if any, are local to the devices.
- Existing `FreePowers` host telemetry is persisted as host data and does not identify subscribers. It is not part of the call-state restriction. If the policy is extended to forbid all persistent host telemetry, this metric must be moved to memory or supplied by external monitoring.

#### 8. Security

- Existing NetworkId/Ed25519 identity authenticates call signaling. P2P signaling is protected by the direct authenticated session; server signaling is protected by the authenticated server session.
- Media is end-to-end encrypted with per-call keys using SRTP/DTLS-SRTP or an equivalent authenticated encryption layer. The relay must not have the media keys.
- DTLS-SRTP fingerprints or equivalent media key fingerprints are bound to the NetworkId in the authenticated call offer/answer. Without this bind, a signaling intermediary could substitute keys and media encryption would not establish trust between the actual subscribers.
- Call IDs and nonces are unpredictable; replayed/duplicated signaling is rejected. Only one active call per peer/pair in v1 unless explicitly designed otherwise.
- No auto-answer, no automatic call from untrusted contacts; caller identity is shown. Block/ignore lists and invite rate limits limit call spam.
- Relay admission is authenticated and quota-limited; no open relay. A server must not relay arbitrary endpoints or accept capacity reservations without an authorized call.
- QoS reports and rate-change messages are authenticated, replay-protected, and clamped to 6–12 kbit/s. Capacity snapshots are signed or otherwise trusted through the existing server-trust model; a malicious server cannot be prevented from lying about its own capacity, but endpoints can reject stale/invalid snapshots and use server-side admission.
- Error messages, logs, and metrics must not leak audio or long-lived subscriber call history.

#### 9. Failure handling and timeouts

- Invite timeout, busy, rejection, cancel, callee offline, and mode rejection are explicit; no call is queued.
- If P2P path setup fails before acceptance, the endpoints may replan to a full server call. If P2P media fails after acceptance, the call ends in v1; no partial/server media substitution.
- If server reservation fails, try the next common server. If none admits, fail. If server signaling fails, no P2P media is used as a hidden fallback; the call fails.
- If the selected server is lost during an active server call, the call ends. If the server is lost during a P2P call, the P2P call continues.
- Reservations are released on call end and expire on disconnect/timeout. The relay must not keep a slot after the call is gone.
- A call to an offline user is not stored. The caller receives an immediate failure or an offline indication from the chosen path.

#### 10. Compatibility and rollout

- Add a `VoiceCall` capability to presence/service discovery. Clients without it do not receive call invitations and do not auto-answer. Unknown call signaling is ignored safely.
- The call feature is experimental and gated behind a build/feature flag until this Spec is approved and QA passes. Server relay may be disabled by `MaxRelaysInSettings=0`; server signaling may remain available for other uses.
- Server APIs are versioned separately from chat APIs. A server that lacks the call endpoints is not eligible for server-mode calls; P2P calls remain unaffected.
- No schema migration is required for the call service because it keeps no call data in the database. Existing host telemetry schema is unchanged.
- Rollback disables call UI/signaling and stops accepting new relay calls; existing calls end cleanly. No persistent call data needs cleanup.

### Risks and limitations

- **Tight bandwidth budget.** 48 kbit/s is below what standard WebRTC audio often assumes. The 12 kbit/s / 40 ms P2P profile has only 2.8 kbit/s of headroom; IPv6, TURN, FEC, more frequent QoS, or extra RTP extensions can break it. The baseline is 40 ms P2P and 60 ms server; quality/latency trade-offs must be validated with the actual WebRTC stack.
- **Symmetric rate is not per-direction optimal.** Lowering both directions saves the shared channel and keeps rate state simple, but an asymmetric link limits the healthy direction too. This is deliberate for v1; independent per-direction rates or a more complex shared budget would need a new decision.
- **Rate-change races and lost control messages.** Both endpoints can observe degradation at the same time. Generation numbers, lower-rate-wins ordering, and explicit acknowledgement are required; a lost acknowledgement must not leave one encoder at a new rate and the other at the old one. Tests must cover concurrent proposals, rejection, and lost ACK.
- **No mid-call path migration.** A P2P or server path failure ends the call. This is simple and avoids mixed states, but is less resilient than seamless handover. Full handover is future work.
- **NAT and direct-path availability.** P2P requires a direct one-hop path; symmetric NAT or firewall can make it unavailable. Server fallback covers this only when a common server with capacity exists. P2P-only environments may lose calls when the server is down.
- **Server capacity and herd behavior.** Free-relay selection can concentrate load. Reservations, the 0.8 margin, fresh metrics, and tie-breakers mitigate this; a stale metric can still cause a failed reservation and retry.
- **CPU/packet-rate limits.** Bandwidth-only capacity can over-admit; packet-rate and CPU must be included or guarded. `FreePowers` is coarse and one-minute old.
- **No persistent call data.** This improves privacy but rules out offline calls, server-side call history, and coordination across server restarts. It also means the server cannot recover an active call after restart.
- **No storage of subscriber data but host telemetry persists.** `FreePowers` remains in LiteDB as host telemetry. If the privacy rule is interpreted as no persistent server state at all, the telemetry storage must be revisited.
- **Audio quality at 6 kbit/s.** 6 kbit/s Opus is intelligible under good conditions but has less margin. 12 kbit/s is the practical maximum under the limit; 18 kbit/s is not available in this profile.
- **WebRTC integration.** Native .NET/Windows/Android support, audio-device integration, echo cancellation, and build size are open implementation risks. A custom compact protocol would reduce bytes but increase owned protocol/security risk.
- **On-device audio processing cost.** AEC/NS/AEC reference audio add CPU, latency, and platform-specific risk. The prototype covers Windows with SoundFlow's WebRTC APM; Android system AEC/NS or another platform implementation still needs verification. NS is a quality trade-off, not a bandwidth feature.
- **Security of signaling.** DTLS-SRTP alone does not bind media keys to the NetworkId; the fingerprint must be bound in authenticated signaling. Server-mode metadata remains visible to the server while the call is active even though voice is encrypted.
- **Capacity metric trust.** A server self-reports capacity. The protocol can check freshness and enforce admission, but cannot prove a server is honest about future capacity; only trusted servers should be eligible.

## 4. Infrastructure

| Environment | Required | Existing / gap | Owner / notes |
|---|---|---|---|
| dev | Two call-capable clients with microphones/speakers, at least two identities, a server with call signaling and relay, and a direct LAN/UDP path | Gap: no call signaling, relay, call UI, media stack, on-device AEC/NS implementation, or relay-capacity endpoint; existing server is store-and-forward HTTPS and `FreePowers` is host telemetry | Developer; prototype starts with the server-relay slice and Windows on-device audio; P2P direct is the next slice |
| test | Same plus NAT/blocked-UDP cases, network emulation for 48 kbit/s, loss, jitter, latency, server restart, AEC/NS listening tests, and concurrent relay admission | Gap: no call test harness or load generator; packet capture/traffic accounting and audio listening tests needed | QA; verify P2P preference, full server mode, no mixed mode, symmetric rate convergence, UltraEconomy fixed at 6 kbit/s, NS setting persistence/effect, reservation races, and no persistent call data |
| prod | Call signaling and relay servers sized by the agreed capacity formula; clients with feature flag; monitoring of aggregate relay/quality counters | Gap: relay capacity limits, deployment configuration, operational dashboards, admission limits | Release owner; no subscriber call data in DB; P2P calls must not depend on server availability |

Secrets and trust:

- Existing identity keys, TLS certificates, and server trust model remain in use.
- Per-call media keys are ephemeral and must not be stored by the server.
- Relay admission tokens are short-lived and in memory; relay configuration and capacity limits are server configuration, not subscriber data.
- No new long-lived subscriber secret is required for the call service. TURN/SRTP or DTLS credentials, if any, are per-call and ephemeral.

Rollout and rollback:

- Gate call capability with a feature flag and presence capability. Roll out to a small test group first.
- Rollback disables call UI/signaling and stops new relay admissions; active calls end. No call database or migration needs cleanup.
- Server capacity configuration (`MaxRelaysInSettings`, bandwidth/packet-rate limits, CPU guard) must be set before enabling relay; `0` disables relay.

### Open questions and decisions to confirm

| ID | Question | Draft position | Status |
|---|---|---|---|
| Q1 | YouTrack ticket ID, assignee, and Responsible person | Currently TBD; do not implement before assignment/approval | Open |
| Q2 | First client platforms (WinForms, MAUI/Android, both) | TBD | Open |
| Q3 | WebRTC native stack/integration and whether a compact custom header is needed for 48 kbit/s | WebRTC media stack is the chosen direction; implementation is TBD | Open |
| Q4 | Server signaling transport (WebSocket or another real-time channel) and relay protocol (TURN or custom) | Must be real-time, not chat store-and-forward; exact choice TBD | Open |
| Q5 | Exact `MaxRelaysByThroughput` inputs: configured vs measured bandwidth, packet rate, CPU benchmark; defaults for `MaxRelaysInSettings` | Include bandwidth, packet rate, and CPU guard; values need load-test calibration | Open |
| Q6 | Whether persisted host telemetry `FreePowers` is acceptable under the no-persistent-data rule | Existing host telemetry is not subscriber data; keep unless policy forbids all persistent host telemetry | Open |
| Q7 | Mid-call full P2P/server transfer | Excluded from v1; later only as full transfer, never partial | Deferred |
| Q8 | Whether server may ever be preferred over an acceptable P2P path | P2P preferred; server only when P2P is unavailable or unacceptable | Draft default |
| Q9 | Call quality thresholds and whether 12 kbit/s / 40 ms direct P2P is acceptable with only 2.8 kbit/s headroom | Proposed targets: network one-way delay ≤150 ms, RTT ≤300 ms, jitter ≤80 ms, loss ≤3% minimum; measure | Open |
| Q10 | UDP-blocked fallback (TCP/TLS relay) | Excluded from v1; server mode fails if UDP relay is blocked | Open |
| Q11 | Call history/missed call behavior on devices | Local only; no server data | Draft default |
| Q12 | UltraEconomy fixed call rate: 6 kbit/s or the existing recorded-voice 4 kbit/s? | Draft assumes 6 kbit/s, the agreed call minimum; 4 kbit/s would change the lower bound and bandwidth budget | Open |
| Q13 | If only one endpoint is in UltraEconomy, does it force both sides to 6 kbit/s? | Draft: stricter policy wins; both use fixed 6 kbit/s | Open |
| Q14 | Which on-device AEC/NS implementation is required for Android and other platforms, and what are the NS level defaults? | Prototype uses SoundFlow WebRTC APM on Windows; Android/other platforms TBD. NS Off/Low/Moderate/High/VeryHigh, default High; AEC always on | Open |

## 5. Responsible

- **Assignee (YouTrack):** TBD
- **Reviewers / QA contact:** TBD
- **Approval:** not approved; draft for product/technical review

## Export

Export this Markdown to Word (`.docx`) with the same section headings for sign-off after the draft is reviewed and the ticket/Responsible are assigned. Attach both files to the YouTrack issue.
