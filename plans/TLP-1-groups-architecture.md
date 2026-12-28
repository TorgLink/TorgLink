# TLP-1: groups architecture

Branch: `experimental/TLP-1` (implementation — stack `experimental/TLP-1-wave1-infra` … `wave4-ui`).  
Status: architecture plan + locked channel decisions for v1 MVP; code lands in waves TRL-67 / TRL-72 / TRL-79 / TRL-91.

> **TRL-107 amendment (2026-12-28):** Message editing and deletion are refined by the approved [`TRL-107 Technical Specification`](./TRL-107-message-edit-delete-spec.md). Only the Active author edits their own message; the Owner and Active Admin may delete another member's message but cannot edit it. All deletions use the dedicated `DeleteMessage` CR, signed by the initiator's Ed25519 identity and verified against its NetworkId and GroupId. A self-delete CR is accepted on the author signature without extra quorum, while deleting another member's message uses the normal CR quorum; eligible Active human devices automatically vote after successful validation. `DeleteMessage` uses State retention. Where this document still says that Delete/Edit is a no-quorum MSG operation or that Owner/Admin may edit another member's message, this amendment and the TRL-107 Spec take precedence.

### Channel decisions locked at implementation start (2026-12-15)

| Topic | v1 decision |
|---|---|
| Fan-out | **One put + multi-target / server expand** (§2 #38). Not N× 1:1 puts. |
| Mesh | **Addressed** delivery only (unicast). Radio-broadcast TECH **no** (§2 #53). |
| Group receipts | **LOCK (cancelled, not deferred):** aggregates “N/M” / “12/30” / “100/100” and per-recipient UI **are not built**. Delivery signal = receipt from a **peer (member)** **or** receipt from the **server** (whichever worked). For CR — exactly one such receipt (§2 #39, #41). |
| Manual Mesh | Outbound under Mesh limits; **inbound** catch-up of CR/feed from the server when the server is available (§2 #40). |
| UI 12/30 | **Cancelled permanently:** no delivery counters “N of M” and none planned (no stub, no separate ticket). |
| SHO-31 | Required on ShortP2P tip before group Mesh: `IsForbiddenOnMeshtastic` + skip binaries in queue; group path enforces the same (§2 #42). |

Related materials:

- `group-support-schema.odt` / `.png` — entities, Change Request, quorum, trust reference
- `group-for-users-*.png` — simplified story for website / social
- `group-interactions-*.png` — interaction diagram (short)
- `group-interactions-pro-*.png` — detailed diagram for specialists
- generators `_gen_group_*.py` — source of diagram texts

Code baseline today (1:1, no groups):

- Client: local SQLite (`ChatMessageEntity`, `ChatRepository`), session `ChatP2PSession`, keys/crypto in ShortP2P.Crypto / Messenger.
- Server: store-and-forward of opaque ciphertext (`Message.EncryptedDataBase64`, `Blob`/`BlobChunk`), limit `MessageLimits.MaxCiphertextBytes` = 256 KiB; server does not read content.
- Meshtastic/LoRa: binaries forbidden (`EnsureMeshtasticAllowsBinary`), text ≤ 250 chars (`MaxMeshtasticMessageChars`); channel policy for groups — §13.
- 1:1 delivery path: `ChatDeliveryPath` Auto/Server/Mesh; server stores `EncryptedDataBase64` + device fan-out; ChatWire kinds in `ChatWireCodec`.

---

## 0. Context: TorgLink / ShortP2P today → groups

Today chat is **1:1**: a NetworkId pair, local feed on device, delivery over channels (server / UDP / Bluetooth / LoRa), encryption on clients. The server stores ciphertext and distributes it; it is not a rights arbiter.

Groups add a **shared group identity** and **shared membership**, while keeping the same trust philosophy:

| What | Where truth lives | What the server does |
|---|---|---|
| Membership, roles, ban, join requests, name/avatar | Local **Actual State** on each member after CR + quorum | Optionally stores/serves sealed CR and approvals |
| Message feed | Local feed on device after MSG signature check | Optionally store-and-forward of MSG ciphertext |
| Private keys | Clients only | No keys |

**Proposal:** group ciphertext on the server uses the same contract “opaque body + addressing by NetworkId (and optional opaque GroupId in routing metadata)”, with no group roster table on the server. Group key and server TTL — §14.

---

## 1. Goals

1. Lock roles and permissions so they can be verified on the client without the server deciding “for the user”.
2. Separate two planes: **CR** (membership/roles/meta + quorum) and **MSG** (messages, signature only).
3. Align user decisions on roles, screens, and group rules (§2; images `group-for-users-*`) with protocol diagrams in `plans/` and current ShortP2P patterns.
4. Explicitly mark **proposals** where the user has not answered yet.

---

## 2. Locked decisions (must not be lost)

| # | Topic | Decision |
|---|---|---|
| 1 | Roles | Owner, Admin, Member; owner = creator by default |
| 2 | Group name and avatar | Owner only |
| 3 | Approving join requests | Owner and **Active** admin (Banned admin — no, §2 #23) |
| 4 | Unban: who | Owner and **Active** admin (same restriction scope as ban; Banned admin — no) |
| 5 | Unban: after | Immediately **Active**; no new join request needed |
| 6 | Owner leave | Not allowed without transferring ownership (`ChangeOwner`) |
| 7 | Admin power | No power over another admin or over the owner |
| 8 | Message deletion | Hard delete through `DeleteMessage` CR (TRL-107): self-delete accepted on the author signature; deletion of another member's message requires the normal CR quorum; the message row and content are physically removed and only a separate minimal hard-delete marker is retained |
| 9 | Edit-own window | Only the Active author edits their own message; Owner/Admin cannot edit another member's message. In **v1 — no finite time limit** while the message remains in the feed. Finite window (N minutes after send) — **next phase** |
| 10 | Bots and quorum | Bots do not vote and are not in the denominator |
| 11 | Quorum unit | **NetworkId** among humans (`isBot = false`, Active status); denominator N includes only NetworkIds from which the local node received **≥1 ping in the last 24 hours** (§2 #34) |
| 12 | Join-request UX | On submit: UI «Ожидаем одобрения» (“Awaiting approval”; localizable); in log — full message that the request awaits approval by group nodes / quorum |
| 13 | Role visibility in UI | Member sees owner and admins, their contacts (TorgLink contact model), can open a private 1:1 chat |
| 14 | Sticky ban | Leave (`Leave`) and re-apply **do not** clear the ban; only owner or **Active** admin can clear via `UnbanMember` |
| 15 | Re-join of banned user | Request is **accepted** (not REJECT because of ban); after approval the ban **remains** (Status stays Banned until Unban) |
| 16 | Attachments: owner toggles | Owner enables/disables types: photo / video / voice / other binary; plus max sizes |
| 17 | Attachments: default sizes | Photo **100 KiB**; video **1 MiB**; documents/other **5 MiB**; voice — **allowed by default**, `MaxVoiceBytes` = **90 KiB** (92 160 B). Rule: **1 minute** in **economy** mode, **OGG Opus**, medium compression (TorgLink Economy **12 kbit/s**); figure — Concentus measurement + round up to 10 KiB (§6.3a) |
| 18 | Server TTL: Actual State | Ciphertext needed for **Actual State** catch-up (snapshots / CR chain / Sender Key Distribution) — **at most 6 months** from `CreatedUtc` (§14) |
| 19 | Server TTL: Add/Edit feed | Ciphertext of MSG add / edit in the group (and short TECH of the same plane) — **at most 1 day** from `CreatedUtc`. `DeleteMessage` CR is State (TRL-107, §14) |
| 20 | Server and membership | **Amended (TRL-102):** server keeps an **admission allowlist** (GroupId → NetworkId → Active/Banned/Pending) fed by **quorum-signed / quorum-tallied** results — a routing barrier, not a replacement for client Actual State. Clients remain the source of truth after local signature + quorum verify. **Votes:** each voter uploads an **encrypted** vote ciphertext (State retention, catch-up/audit) **plus** authenticated vote metadata (GroupId, CrId, VoterNetworkId, Approve) so the server can **tally quorum without decrypting** bodies. On threshold, server upserts admission and may expose quorum status; clients still verify before applying. Ordinary MSG/CR put with `GroupId` from a non-Active Src → **REJECT**. Opaque ciphertext for feed/CR bodies is unchanged. |
| 21 | Actual State catch-up: poll order | Client requests Actual State / missing State frames in order: **1) server → 2) known nodes over UDP → 3) Bluetooth → 4) LoRa/Meshtastic**. Server is preferred transport, not a rights arbiter (§8, §13.5a) |
| 22 | Part boundaries | Confirmed §4.1: Actual State on client; CR vs MSG; optional server without rights or keys; channels do not replace policy; role UI from locally accepted membership |
| 23 | Banned admin | While `Role=Admin` and `Status=Banned` (until `UnbanMember`): **does not** send MSG, **does not** vote (like any Banned) **and does not** initiate admin CR/actions (approve joins, invite, exclude/ban/unban, delete others’ MSG). Role field may stay — Status cuts rights. After Unban → Active, admin rights return if Role is still Admin |
| 24 | Ban reasons | Closed `BanReasonCode` (enum, wire uint8) in CR `BanMember`; UI — keys `groups.ban.reason.*`. Full v1 list — §4.3 BanReason table. Code does not change sticky/Unban. Unknown code on old client: show “Other”, still apply ban |
| 25 | Ban-reason visibility | Reason (code + catalog string) is visible to: the banned user; owner; Active admins; **and other members with `Role=Member`**. Pending applicant does not see full membership (§2 #29) |
| 26 | Open CR timeout | **24 hours** wall-clock from `CreateUtc`; then Expired, votes cleared; new CR with new id |
| 27 | Leave — not a CR | Leave is **not** a Change Request: local action + signed **TECH notice** `LeaveNotice` (no quorum). On receive and signature check all nodes remove the NetworkId from membership (Status=Left, no rights). Server has **no** group roster (§2 #20); if the client has a server fan-out target list, the leaving member and remaining members **remove** that NetworkId from targets on later puts (§13.4). Owner cannot leave without `ChangeOwner`; sticky ban and its reason **remain** (§2 #14–15); Role on Left grants no rights — §16 item 27; sender-key re-share trigger — §14.2 |
| 28 | Banned sees owner/admins | A banned member **sees** owner and admins and may **open 1:1** with them (escalation); writing to the group and voting remain **forbidden** |
| 29 | Pending does not see membership | Applicant with Pending status **does not** see full group membership; at most — **group name** and status «Ожидаем одобрения» (“Awaiting approval”) |
| 30 | Target group size v1 | Up to **~50 human NetworkIds** per group when a server is available; larger — separate phase. Pure mesh — substantially smaller (**proposal:** guide ≤ 10 online) |
| 31 | Group encryption v1 | **Sender keys** (not shared GCK): each Active member has their own chain key per group; receiver stores keys of all other senders. Device compromise reads only that owner’s feed; leave/ban: delete their chain state; **each** remaining member **automatically re-shares their own** sender key (§2 #44). Signature remains personal (trust reference); distribution and rotation — §14 |
| 44 | Re-share sender key | After local apply of `ExcludeMember` / `BanMember` / accepted TECH `LeaveNotice`, **every** remaining Active member **automatically** re-shares **their own** chain key (new generation + distribution to remaining). Explicit TECH/CR for own rotation is optional; **forced** rotation of someone else’s key via CR **does not exist** — each rotates only their own |
| 45 | 1:1 TTL on same server | **1:1** traffic on the same server stays on a single TTL of **30 days** (current `MessageRetention`). Dual-class State/Ephemeral is for **groups**; 1:1 is **not** moved to Ephemeral 1 day in this phase |
| 46 | Wipe at excluded member | By default the excluded/left member **wipes locally**: group feed, own chain key, and other senders’ chain state (group keyring). No new distributions. Remaining members: delete their chain state + **auto** re-share own keys (§2 #44) |
| 47 | `RetentionClass` tag | Client sets transparent `RetentionClass` on put: **`State = 0`**, **`Ephemeral = 1`**. Server purges with two TTLs by tag + `CreatedUtc`, **without** reading the body and **without** knowing membership. For **backward compatibility**: if tag is absent — server defaults to **`State`**. Wrong class only yields wrong TTL, not rights |
| 48 | After `ChangeOwner` | Former owner becomes **Member** (not Admin, not a second Owner) |
| 49 | Role on Leave / rejoin | On Leave (Status=Left) keep **Role for history** (no rights). On new join (Approve after Leave/Exclude or new request) Role is set to **Member** automatically (do not restore former Admin/Owner) |
| 50 | Bots and roles v1 | `isBot=true` is **not** Owner and **not** Admin in v1; not in quorum (§2 #10–11). Feed role — like a member without a vote, if a bot is allowed into the group |
| 51 | Ban reason required | On new `BanMember` the reason code is **required**: UI and protocol require choosing **1–15**. `Unspecified = 0` only for old frames / missing field (backward compatibility), not as a valid new-ban choice |
| 52 | Ban-reason comment | In addition to code 1–15, a **short free-text ≤ 30 characters** is allowed on **all** channels (Server/UDP/Mesh) if the whole CR fits channel limits. Does not replace the required enum |
| 53 | Mesh: unicast only | On Mesh — **addressed** delivery to members only (unicast to known MeshIds). Radio-broadcast for TECH/alerts in v1 **no** |
| 32 | Actual State snapshot: format | Snapshot for a newcomer — **full dump**: group members (NetworkId + fingerprint/pubkey trust refs + isBot), Role and Status of each, group policy (name, avatar id, AttachmentPolicy with toggles and limits). Not “CR chain only”; the chain remains a journal, the snapshot is the resulting state at issue time |
| 33 | Actual State snapshot: signature | Snapshot is signed by **every voter**: collection of quorum signatures over the **snapshot hash** (signatures of Active human NetworkIds that participated in the last applied CR). Newcomer verifies quorum threshold (§5) before applying. Owner signature alone is **not enough** |
| 34 | Quorum: activity base | Quorum denominator (N) — **only humans from whom the local node received at least one ping in the last 24 hours**. Activity criterion: **accepted ping** from that NetworkId (MSG/vote/TECH are not substitutes for ping). Long-silent members **are not in N**: otherwise in a group where most are long offline, no CR can reach threshold. Rights are not lost: a member without a fresh ping stays a member (Status=Active, role kept), just is not counted in N for the current CR; their vote, if it arrives in time, **counts**, but their absence does not block quorum. Journal of last accepted pings — local on the node (±5 min clock window preserved) |
| 35 | Server rate limit and CR priority | From one NetworkId to the server — **at most 10 requests per minute**; over limit — **HTTP 429**. On client: CR and quorum approvals are **higher priority** than outbound MSG/attachments **> 10 KiB** (CR/approvals leave first, then large bodies) |
| 36 | Rejecting a join request | No separate CR `RejectMember`. Request is either approved (`ApproveMember`) or stays unapproved and **expires** (Expired) / is withdrawn by applicant (Cancelled). No explicit “rejected” in protocol |
| 37 | Attachment policy packing | One CR `SetAttachmentPolicy`: all toggles and max sizes in one `ChangeData` (traffic / quorum savings). No separate CR per type/limit |
| 38 | Server fan-out v1 | **One put** with ciphertext + **target list** (multi-target / server expand list): server distributes to target devices’ inboxes. Not N× independent puts from the client. Server still **does not** store group roster and does not decide rights — only routing by the provided NetworkId list (§13.4) |
| 39 | Group receipts (CR) | **LOCK:** delivery signal = **one** receipt: from a **peer (member)** that accepted the frame, **or** from the **server** on successful server delivery (whichever first / worked). Do not collect N receipts or build “delivered N/M”. Vote quorum is separate from this receipt. On Mesh a separate receipt is **not** required if one already exists from peer or server |
| 40 | Feed catch-up under manual Mesh | Even with manual Mesh at the sender: **inbound** feed catch-up (Ephemeral: MSG Add/Edit) when the **server is available** starts with the server (same priority as Actual State §2 #21). Outbound still under Mesh limits. The identifier-only `DeleteMessage` CR follows State catch-up (TRL-107) |
| 41 | Group delivery UI | **LOCK (cancelled):** only a **shared** status from one receipt (§2 #39) — peer **or** server. Aggregates “12/30”, “100/100”, “N of M” and per-recipient UI **are not built** (not “later” — **will not exist**) |
| 42 | SHO-31 predecessor | Before group code, **must** merge SHO-31 into ShortP2P tip (`IsForbiddenOnMeshtastic`, skip queued binary retries, strip Meshtastic destinations). Without this, group Mesh will again try to send binaries from the queue |
| 43 | Feed attachment blobs | Attachment body blobs on the server — class **Ephemeral**, TTL **≤ 1 day** (same as MSG Add/Edit), otherwise the body outlives Delete metadata |

---

## 3. Critique of the current / stated approach

### 3.1. Weak points

1. **Rights dump without a trust layer.** An “owner/admin/member” matrix alone does not yield the same picture on all devices. Without signatures and local quorum, the server or one client easily becomes a hidden arbiter.
2. **Mixing CR and MSG.** If deleting another’s message or changing membership share one path, either the feed becomes expensive (quorum on every message) or membership becomes cheap and forgeable.
3. **Diagrams vs decisions drift.** In odt/generators `SetAvatar` is still with admin; bots in quorum and quorum unit in odt are still open — user decisions already closed these; materials must be synced.
4. **Hard delete without catch-up policy.** A late joiner never sees the text; without an explicit rule “MessageId missing = deleted / never existed”, feeds diverge.
5. **Join request without an explicit UX state.** If “request sent” and “quorum/approval in progress” are not separated, the user expects instant join while nodes are still voting.
6. **Role visibility without contact binding.** If owner/admins are shown only as a NetworkId string without a contact card and 1:1 navigation, users cannot properly message them privately.

### 3.2. Risks

- Two worlds: UI rights vs network truth after offline / reordering.
- Member key compromise → valid MSG without quorum; owner key → can initiate ChangeOwner (quorum still required).
- CR poll spikes on weak channels under frequent membership changes.
- Maintenance cost: scattered role checks in UI instead of one ChangeType ↔ role ↔ quorum registry.

### 3.3. Maintenance cost

Every new right without a CR type and without a REJECT test breaks both protocol and screens. Cheaper to keep one operation registry and a local Actual State apply engine.

---

## 4. Proposed approach

### 4.1. Part boundaries (confirmed by user, §2 #22)

| Part | Does | Does not |
|---|---|---|
| **Group Actual State (client)** | Stores Group, Membership, Role, Ban, JoinRequest, NetworkId+fingerprint+pubkey trust refs | Does not trust the server as arbiter |
| **CR plane** | Membership, roles, ban/unban, name/avatar, join approvals, and `DeleteMessage` (TRL-107); local quorum by human NetworkId | Does not vote on ordinary messages except the explicit `DeleteMessage` CR; its self-delete branch needs no extra quorum |
| **MSG plane** | Add / Edit (own only); signature + trust ref only | Does not delete messages, change membership, or grant moderation edit rights |
| **Server (optional)** | store/serve sealed copies; fan-out; **admission allowlist + encrypted vote store + quorum tally (TRL-102)** | Does not hold private keys; does not replace client Actual State; may REJECT puts from non-admitted Src |
| **Channels** | Actual State catch-up: server → UDP → Bluetooth → LoRa (§2 #21); outbound fan-out — §13 | Do not replace rights policy; server is not membership arbiter |
| **Role / contact UI** | Owner and admin list from locally accepted membership; cards; navigate to 1:1 | Does not take roles from the server “as truth” |

### 4.2. Why this is better

1. Matches already agreed diagrams and the 1:1 ShortP2P model (client decides, server stores ciphertext).
2. Expensive operations are rare (CR); the feed stays cheap (MSG).
3. Quorum by NetworkId without bots is resilient to multi-device and is not diluted by bots.
4. Join UX and owner/admin visibility rest on **locally accepted** state — no second source of truth.

### 4.3. Data (entities)

#### Group

- `GroupId` (GUID)
- `Name`, `Description`, `Avatar` (id/link; body not carried over LoRa)
- `Status`: Active / Non-Active
- `OwnerNetworkId`
- Attachment policy (owner only changes): `AllowPhoto`, `AllowVideo`, `AllowVoice`, `AllowOtherBinary`; `MaxPhotoBytes` (default 100 KiB), `MaxVideoBytes` (default 1 MiB), `MaxOtherBinaryBytes` / docs (default 5 MiB); `AllowVoice` default **on**; `MaxVoiceBytes` default **90 KiB** (92 160 B) — rule “**1 minute** / economy / OGG Opus / medium compression”

#### Membership

- `GroupId`, `NetworkId`
- `NickName`, `Avatar` (member profile in the group)
- `isBot`
- `Role`: Owner | Admin | Member (owner also OwnerNetworkId on Group)
- `Status`: Active | Banned | PendingJoin | Left (Left — after voluntary leave; **proposal**)

#### Role

**Not** a separate people table and **not** a server opinion. Role is a field (or deterministic derivation) of the `Membership` record in the **locally accepted** Actual State.

Three values: `Owner` | `Admin` | `Member`. On screen: Owner / Admin / Member.

##### Invariants (after applying a CR)

| Invariant | Meaning |
|---|---|
| Exactly one Owner | Exactly one Membership with `Role=Owner`; its `NetworkId` **matches** `Group.OwnerNetworkId`. No two owners. No zero owner on an Active group (after creation creator is Owner; change only via `ChangeOwner`). |
| Admin — zero or many | Any number of `Role=Admin`. Empty admin list is allowed. |
| Member — other Active | Every `Status=Active`, `isBot=false`, who is neither Owner nor Admin, has `Role=Member`. No fourth human role in v1. |

“Projection” means: the UI list “owner / admins / members” is **built by filters** over Membership, not copied into a second registry. If filter and Role field diverge — REJECT / repair Actual State, do not “show as on the server”.

##### Role and Status are orthogonal

| Status | Owner | Admin | Member |
|---|---|---|---|
| Active | Sends MSG, initiates owner CR, votes | Sends MSG, initiates admin CR (not against Owner/Admin), votes | Sends MSG, votes, does not initiate membership CR |
| Banned | Invalid without prior `ChangeOwner` (otherwise group has no owner) | Role **may** remain Admin, but until Unban: no MSG, no vote, **no admin actions** (§2 #23). In UI “Administrators” — only `Role=Admin` **and** `Status=Active` (§6.5) | Does not write, does not vote; ban is sticky (§2 #14–15) |
| PendingJoin | No | No | Applicant is not yet Membership Active; has no group role |
| Left | Owner does not Leave without `ChangeOwner` | After accepted TECH `LeaveNotice` (§2 #27): Status=Left; **keep Role for history** (§2 #49), no rights | Same |

`Ban` / `Unban` / leave (`LeaveNotice`) **need not** change the Role field; rights look at the **pair** (Role, Status=Active). For a banned admin this is **locked** (§2 #23): admin CR under their signature → REJECT while Status ≠ Active. Permanently demote admin — separate `RemoveAdmin` (Admin → Member). On Leave: **keep Role for history**, Status=Left (§2 #49). On new join Role = **Member** automatically (§2 #49); former Admin/Owner is not restored. Exclude (`ExcludeMember`) removes from membership (or Status=Left) — role rights do not apply.

##### How Role changes (CR only)

| Transition | CR | Who initiates |
|---|---|---|
| (group creation) → Owner | local, N=0 | creator |
| Member Active → Admin | `AddAdmin` | Owner only |
| Admin → Member | `RemoveAdmin` | Owner only |
| Owner A → Owner B; A becomes **Member** | `ChangeOwner` | current Owner only; quorum required (§2 #48) |
| Join Approved → Member (or Banned, if sticky ban) | `ApproveMember` | Owner or Admin |

**Locked (§2 #48):** after successful `ChangeOwner` the former owner becomes **Member** (not Admin and not a second Owner).

Bots: `isBot=true` is **not** Owner and **not** Admin in v1 (**locked §2 #50**); not in quorum and not in “other Active” for the denominator (§2 #10–11). Bot role in the feed — like a member without a vote, if allowed into the group at all.

##### Rejections

- Second Owner without `ChangeOwner` → REJECT.
- `AddAdmin` on already Owner → REJECT.
- `RemoveAdmin` / Ban / Exclude of an admin **by another admin** → REJECT (§2 #7).
- TECH `LeaveNotice` from Owner without `ChangeOwner` → REJECT (do not apply, keep Owner in membership; leaving UI — transfer ownership first).
- UI showing a role from the server or an unverified frame → forbidden; only after local quorum/signature.

##### Why not store Role apart from Membership

Otherwise two lists (“role” and “membership”) diverge after offline. Maintenance cost: one `Role + Status` filter on the client, invariant tests “exactly one Active Owner”.

#### Ban

- Target: `NetworkId`
- Initiator, TimestampUTC, `BanReasonCode` (closed list, §4.3 BanReason; new ban: **1–15 required**, §2 #51), optional `BanReasonComment` ≤ 30 characters (§2 #52)
- After successful CR `BanMember`: Status = Banned; does not send MSG, does not vote; if target was Admin — **additionally** does not initiate admin actions until Unban (§2 #23)
- `UnbanMember` → Status = Active immediately; initiator — only owner or **Active** admin (admin — not against Owner/Admin). A banned admin cannot initiate Unban.
- **Sticky ban:** ban record is bound to `(GroupId, NetworkId)` and is **not** cleared on `Leave`, membership expiry, or re-submit of JoinRequest. Ban can be cleared **only** by successful `UnbanMember` from owner/admin.

##### BanReason — locked §2 #24

Free text as the only reason is **not** used: translation, CR size on LoRa, signed accusations. Server does not interpret the code.

```text
enum BanReasonCode : uint8
{
    Unspecified     = 0,  // no code / old frame; UI: “Reason not specified”
    Misconduct      = 1,  // misconduct
    Insult          = 2,  // insults
    Profanity       = 3,  // profanity
    Scam            = 4,  // scam (incl. phishing / malicious links)
    Pornography     = 5,  // pornography
    Violence        = 6,  // violence
    Spam            = 7,  // spam
    Ads             = 8,  // advertising
    Harassment      = 9,  // harassment
    Impersonation   = 10, // impersonation
    Privacy         = 11, // others’ personal data
    Illegal         = 12, // illegal content
    Compromised     = 13, // compromised access
    MeshAbuse       = 14, // airtime abuse
    Other           = 15  // other
}
```

Values `16…255` are reserved; unknown code on client → treat as `Other`, ban still applies.

| Wire | Enum | UI key | Screen (EN) | Meaning |
|---:|---|---|---|---|
| 0 | `Unspecified` | `groups.ban.reason.unspecified` | Reason not specified | Old frames / missing field only. New ban: choose **1–15 required** (§2 #51) |
| 1 | `Misconduct` | `groups.ban.reason.misconduct` | Misconduct | General bucket when nothing finer fits |
| 2 | `Insult` | `groups.ban.reason.insult` | Insults | Attacks on a person |
| 3 | `Profanity` | `groups.ban.reason.profanity` | Profanity | Lexicon; not the same as insult |
| 4 | `Scam` | `groups.ban.reason.scam` | Scam | Fraud, phishing, malicious links |
| 5 | `Pornography` | `groups.ban.reason.pornography` | Pornography | |
| 6 | `Violence` | `groups.ban.reason.violence` | Violence | Threats / calls to physical harm |
| 7 | `Spam` | `groups.ban.reason.spam` | Spam | Repetition, mass send, feed flooding |
| 8 | `Ads` | `groups.ban.reason.ads` | Advertising | Commerce without mass flood |
| 9 | `Harassment` | `groups.ban.reason.harassment` | Harassment | Systematic bothering |
| 10 | `Impersonation` | `groups.ban.reason.impersonation` | Impersonation | Identity / nick / key spoofing |
| 11 | `Privacy` | `groups.ban.reason.privacy` | Others’ personal data | Leaking phones, addresses, third-party documents |
| 12 | `Illegal` | `groups.ban.reason.illegal` | Illegal content | One bucket; server does not classify |
| 13 | `Compromised` | `groups.ban.reason.compromised` | Compromised access | Revoke member + re-share sender keys (§14), not “guilt” |
| 14 | `MeshAbuse` | `groups.ban.reason.mesh_abuse` | Airtime abuse | LoRa/mesh abuse, not only feed spam |
| 15 | `Other` | `groups.ban.reason.other` | Other | Optional comment ≤ 30 chars (§2 #52) |

In v1 there are **no** separate codes for: off-topic, politics, religion.

The code **does not** affect sticky/Unban. For `Compromised` on the client — **proposal:** alongside ban, suggest re-share of sender keys.

**Who sees the reason:** banned user, owner, Active admins, and other members with `Role=Member` — locked §2 #25. Pending applicant does not see full membership (or others’ ban reasons) (§2 #29).

**Comment (§2 #52):** optional text field **≤ 30 characters** with code 1–15; allowed on Server/UDP/Mesh if the whole CR fits channel limits (§13).

#### JoinRequest

- `JoinRequestId` (GUID)
- `GroupId`, `ApplicantNetworkId`, applicant fingerprint/pubkey
- `Status`: Pending | Approved | Expired | Cancelled (**no** Rejected: no separate reject, §2 #36)
- `CreatedUtc`, anti-replay
- While Pending: applicant is **not** Member Active
- **Banned applicant:** an existing ban is **not** automatic grounds to refuse the request. Owner/admin may approve JoinRequest; after Approved the ban **remains** → member is back in membership as Banned (no MSG, no vote) until Unban → Active. Cannot “reject because of ban” via a separate CR — ban is already sticky after Approve.
- Unapproved request: waits until expiry (JoinRequest / CR-window timeout) → Expired; applicant may Cancelled. UI: “not approved / expired”, not “RejectMember”.

#### GroupInvite (wire, TRL-100)

Binary 1:1 frame to a **known contact** (not `ChatInvite` 0x30). Frame **`0x34`**, magic `SP2G`, version 1.

| Field | Wire |
|---|---|
| InviterNetworkId | CompressedNetworkId |
| TargetNetworkId | CompressedNetworkId (one target per frame; list = N frames) |
| GroupId | GUID 16 B |
| TimestampUTC | int64 unix ms BE |
| TtlSeconds | uint32 BE = **172800** (48h); `ExpiresUtc = TimestampUTC + TtlSeconds` |
| Signature | u16 len + Ed25519 over Magic..TtlSeconds |

No public key and no group secrets on the wire. Invitee: trust from existing contact key → verify signature → TTL → blacklist (same as 1:1) → else silent REJECT. UI card like chat invite; Accept → `PendingJoin` (no R/W); Decline → local dismiss. Owner/Active Admin also enqueues CR `AddMember`. Zombie pending-row cleanup after expiry is deferred.

**Delivery (TRL-100):** same `0x34` frame on **two** paths — UDP invite port (when peer has a usable IP) **and** messenger-server opaque put (`TryDeliverWireAsync` / session ciphertext). Success if either path works. Inbound server path: early demux of plaintext `0x34` before ChatWire history ingest → same `IncomingGroupInvite` handler. Idempotent by NetworkId if both paths arrive.

#### ChangeRequest (CR)

- `ChangeType`, `ChangeData`, `Fingerprint`, `Signature`, `TimestampUTC`, request id
- Types (normalized to decisions):
  - `ChangeOwner`, `AddAdmin`, `RemoveAdmin`, `SetName`, `SetAvatar`, `SetAttachmentPolicy` (one packet for whole policy — §2 #37), `ApproveMember`, `AddMember` (invite), `ExcludeMember`, `BanMember`, `UnbanMember`, and `DeleteMessage` (TRL-107; identifier-only feed operation).
  - **`Leave` is not here:** leave is not a CR but a local action + TECH `LeaveNotice` without quorum (§2 #27).
  - **`RejectMember` is not here:** no explicit join reject (§2 #36) — only Approve or expiry/cancel.
- Owner only: ChangeOwner, AddAdmin, RemoveAdmin, SetName, SetAvatar, SetAttachmentPolicy
- Owner and **Active** admin: Approve, Add/Exclude/Ban/Unban (admin — not against Owner/Admin; Banned admin — no, §2 #23)
- `DeleteMessage` (TRL-107): the Active author's self-delete is accepted on the author signature without extra quorum; the Owner or Active Admin deleting another member's message uses the normal CR quorum. `DeleteMessage` uses State retention and carries no message text or attachment bytes.

#### Message (MSG)

- `MessageId` (GUID), `GroupId`, `AuthorNetworkId`, `TimestampUTC`, payload, `Fingerprint`, `Signature`
- Operations: Add / Edit (own only) — no quorum
- Delete is the dedicated `DeleteMessage` CR; see §4.3 and the TRL-107 Spec

#### Keys and signatures

- Trust reference on the node: `NetworkId` + public-key fingerprint + verify material
- Any CR/MSG check: (1) NetworkId ∈ trust ref, (2) fingerprint matches, (3) body signature valid — else REJECT
- Anti-replay: id + UTC within ±5 min window; duplicate id — drop
- Group content keys — **sender keys** (per-sender chain key, §2 #31), **separated** from identity signature keys; distribution, storage, rotation — §14

### 4.4. Rights matrix

Legend: **CR** — Change Request + quorum; **MSG** — signature only.  
Column **Admin** = `Role=Admin` **and** `Status=Active`. A banned admin is **not** in this column (§2 #23).

| Action | Owner | Admin (Active) | Member | Non-member / Pending / Banned |
|---|---|---|---|---|
| Create group | — (creator) | No | No | Yes (new group) |
| Request join | — | — | — | Yes → JoinRequest Pending |
| Approve join | CR ApproveMember | CR ApproveMember | No | No |
| Explicitly reject join | No (§2 #36) | No | No | No |
| Add (invite) | CR | CR | No | No |
| Leave | No without ChangeOwner | TECH LeaveNotice | TECH LeaveNotice | — |
| Exclude / ban / unban | CR | CR* | No | No |
| Add / remove admin | CR | No | No | No |
| ChangeOwner | CR | No | No | No |
| Group name / avatar | CR | No | No | No |
| Attachment toggles + max size | CR | No | No | No |
| Write / edit own | MSG | MSG | MSG | No |
| Delete own | CR DeleteMessage (author signature, no extra quorum) | CR DeleteMessage (author signature, no extra quorum) | CR DeleteMessage (author signature, no extra quorum) | No |
| Edit others’ | No | No | No | No |
| Delete others’ | CR DeleteMessage + quorum | CR DeleteMessage + quorum | No | No |
| See owner and admins, open 1:1 | Yes | Yes | Yes | Banned — **yes** (§2 #28); Pending — only group name and status «Ожидаем одобрения» (“Awaiting approval”), no membership (§2 #29) |

\* Admin does not act on the owner or another admin.  
\*\* Banned (including Role=Admin): no MSG to the group, no vote, no admin CR; cannot Unban self. Leave still does not clear the ban.

### 4.5. Rejections and change cost

- No signature / trust ref → local REJECT.
- No quorum → CR hangs until timeout (**proposal** in §7).
- Leave (TECH `LeaveNotice`) by owner without ChangeOwner → REJECT.
- Admin → Owner/Admin → REJECT.
- CR from `Role=Admin` with `Status=Banned` → REJECT (§2 #23), including Approve/Ban/Unban/Exclude/AddMember and deleting others’ MSG.
- “Avatar owner-only” is already locked; fix odt/generator.
- Hard delete: catch-up policy is mandatory (§8), otherwise expensive support chaos.

---

## 5. Two planes: CR vs MSG

```mermaid
flowchart LR
  subgraph CR["CR plane — membership / roles / meta"]
    A[Initiator signature] --> B[Distribute to members]
    B --> C[Local trust-ref check]
    C --> D[Human NetworkId vote]
    D --> E{Quorum?}
    E -->|yes| F[Apply Actual State]
    E -->|no| G[Wait / expire]
  end
  subgraph MSG["MSG plane — feed"]
    H[Author signature] --> I[Distribute]
    I --> J[Trust-ref + signature check]
    J --> K[Feed: UTC / MessageId]
  end
  S[(Ciphertext server)] -.-> B
  S -.-> I
```

Quorum rules (from diagrams; unit NetworkId, without initiator, without bots; **N base — only humans active in last 24 hours**, §2 #34):

| N (active in 24h excluding initiator) | Rule |
|---|---|
| 0 | Auto-confirm |
| 1 or 2 | 100% of those NetworkIds |
| 3..7 inclusive | simple majority ≥ floor(N/2)+1 |
| ≥ 8 | ≥ floor(N × 0.75) |

**24-hour activity (§2 #34):** a NetworkId counts in N if the **local node accepted at least one ping from it** in the last 24 hours. MSG / vote / TECH alone **do not** replace ping for this criterion (ping is a separate presence signal). Members without a fresh ping do not block quorum and do not lose membership: their timely vote counts, but their absence does not prevent reaching the threshold from “pinged” members. This removes the deadlock “300 members, two thirds long offline — no decisions”.

---

## 6. Flows (create / administer / operate)

### 6.1. Creating a group

```mermaid
sequenceDiagram
  actor U as Creator
  participant L as Local client
  participant P as Peers (later)
  U->>L: Create group (name, optional avatar)
  L->>L: GroupId, Owner=U, Owner trust ref, Actual State
  L-->>U: Group Active, role Owner
  Note over L,P: While one person — quorum N=0 not needed for starter CR
```

### 6.2. Join request (JoinRequest) + UX

**Who notifies the applicant:** only the **applicant’s local client** immediately after successfully placing JoinRequest in Pending and placing the outbound CR/request in the outbound queue. The server **does not** send a “business approval notification” — it has no join semantics, only ciphertext store-and-forward.

**Idempotency:**

- Resend with the same `JoinRequestId` — does not create a second Pending; UI does not duplicate the toast.
- Resend with a new id while Pending already exists for the same (GroupId, ApplicantNetworkId) — **proposal:** REJECT locally (“request already pending”).
- Re-show UI on app restart: if Status=Pending — again show calm status «Ожидаем одобрения» (“Awaiting approval”), without repeating a full log event as a new submit (**proposal:** log “submit” once; then debug/trace on resume).

```mermaid
sequenceDiagram
  actor A as Applicant
  participant CA as Applicant client
  participant S as Server (optional)
  participant M as Owner/admin nodes
  A->>CA: Submit join request
  CA->>CA: JoinRequest Pending + idempotent JoinRequestId
  CA-->>A: UI: «Ожидаем одобрения» (“Awaiting approval”; localization)
  CA->>CA: Log (full text): request awaits approval by group nodes / quorum
  CA->>S: put sealed JoinRequest (optional)
  CA->>M: deliver request (server/UDP/BT/LoRa)
  M->>M: owner or Active admin initiates ApproveMember CR
  M->>M: quorum by human NetworkId
  M->>CA: result (Approved → Active + trust ref)
  CA-->>A: UI: joined / expired / not approved
```

Strings:

- UI (short, localizable): key like `groups.join.pending` → «Ожидаем одобрения» (“Awaiting approval”).
- Log (full meaning, not truncated): e.g.  
  `Join request {JoinRequestId} for group {GroupId} is pending approval by group nodes (quorum/CR).`

### 6.3. Approve / ban / unban / role changes

- ApproveMember / Ban / Unban / Exclude — CR from Owner or **Active** Admin (*admin restrictions; Banned admin — REJECT, §2 #23).
- Unban → Active immediately; the **only** way to clear a ban (Leave/rejoin do not clear it).
- ApproveMember with an active ban on the same NetworkId: **allowed**; after quorum the ban remains (sticky), Banned until Unban.
- AddAdmin / RemoveAdmin / ChangeOwner / SetName / SetAvatar / attachment limits — Owner only.

### 6.3a. Group attachment limits (owner)

Owner sets binary attachment policy in the group with **one** CR `SetAttachmentPolicy` (all toggles and sizes in one `ChangeData` — §2 #37; traffic savings):

| Type | Toggle | Default max size |
|---|---|---|
| Photo | on/off | **100 KiB** |
| Video | on/off | **1 MiB** |
| Voice | on/off; **default on** | **90 KiB** (92 160 B) — see rule and measurement below |
| Other binary / documents | on/off | **5 MiB** |

**Voice rule (locked by user):** default size = **1 minute** of voice in **economy** mode, container **OGG**, **medium** compression.

**Encoder parameters (TorgLink):**

| Parameter | Value | Source |
|---|---|---|
| Mode | `TrafficQualityMode.Economy` (“Economy”) | `MediaEconomy` |
| Codec / container | Opus in OGG (`audio/ogg`), mono, `OPUS_APPLICATION_VOIP` | `OggOpusEncoder` / `VoiceRecordHelper` |
| Encoder clock | 48 000 Hz | `OpusCodecFactory.CreateEncoder(48000, 1, …)` |
| Recording PCM | Android 48 kHz; Windows MAUI 16 kHz mono PCM16 | `VoiceRecordingSession` |
| Economy bitrate (medium compression in TorgLink) | **12 000 bit/s** | `MediaEconomy.EconomyVoiceBitrateBps` (overrides ShortP2P Economy **6 000**) |
| No separate Opus “quality/medium” | compression is set by mode **bitrate** | — |

**Measurement (Concentus 2.2.2 + Concentus.Oggfile 1.0.7, same APIs as the app):** 60 s, bitrate 12 000, VOIP mono → OGG:

| Signal | PCM rate | File size |
|---|---|---|
| Speech-like noise | 48 kHz | **90 321 B (88.2 KiB)** |
| Speech-like noise | 16 kHz | **89 252 B (87.2 KiB)** |
| 440 Hz tone (reference) | 48 kHz | 51 796 B (simple signal compresses more) |
| CBR estimate | — | `12 000×60/8` = 90 000 B |

**Chosen group limit (confirmed by user):** **90 KiB = 92 160 B** — round **up** from measured ~88 KiB to nearest 10 KiB (headroom for OGG tags / speech variation). If the encoder changes, the **rule** matters more (“1 min / Economy / OGG / medium compression”); recompute the number the same way.

Sender and receiver clients check MSG/attachment against locally accepted policy; violation → REJECT locally (server still does not parse content type, only the general server ceiling such as 256 KiB ciphertext).

### 6.4. Messages

- Active Member/Admin/Owner sends AddMessage + Actual State metadata.
- Receive: trust ref + signature; feed by UTC, MessageId tie-break; outside ±5 min — not into the feed.
- Edit own — **no time limit in v1** (§2 #9); Owner/Admin cannot edit another member's message. Delete — hard, through `DeleteMessage` CR (TRL-107): self-delete by author signature without extra quorum, moderation by Owner/Active Admin only through normal CR quorum. Finite edit window — next phase.

### 6.5. UI: owner, admins, contacts, private chat

Data source: **locally accepted** membership after CR apply (not “server opinion”).

| UI element | Data | Behavior |
|---|---|---|
| “Owner” block | Membership Role=Owner | Card: nick, contact avatar if in local book, NetworkId |
| “Administrators” list | Role=Admin, Status=Active | Same |
| Contact | Existing TorgLink / ChatEntity peer contact model | If NetworkId already in contacts — show contact card; else — **proposal:** “by group NetworkId” card with “Add to contacts” |
| Open private chat | Navigation / deep-link into existing 1:1 `ChatP2PSession` | If no chat — create 1:1 as today when adding a chat by NetworkId; if exists — open |

```mermaid
sequenceDiagram
  actor U as Member
  participant G as Group screen
  participant AS as Local Actual State
  participant C as Contacts / ChatRepository
  participant P as ChatP2PSession 1:1
  U->>G: Open “Members / Admins”
  G->>AS: Owner + Admins (accepted membership)
  AS-->>G: NetworkId list + roles
  G->>C: map to contacts
  U->>G: Open chat with admin
  G->>C: find/create ChatEntity 1:1
  C->>P: EnsureChatSession / open chat UI
```

**Locked (§2 #28):** a banned member **sees** owner and admins and may **open 1:1** with them for escalation; writing to the group and voting remain forbidden.  
**Locked (§2 #29):** a Pending applicant **does not** see full membership; at most — group name and status «Ожидаем одобрения» (“Awaiting approval”).

---

## 7. Edge cases and concurrency

| Question | Default proposal |
|---|---|
| Open CR timeout | **24 hours** wall-clock from CreateUtc; then Expired, votes cleared; new CR with new id (§2 #26) |
| Exclude/Ban during an open CR | Recalculate N and threshold from **current** humans active in 24h (§2 #34); discard already collected votes from excluded NetworkIds |
| Leave format | **Not a CR:** local action + signed TECH `LeaveNotice` (no quorum), §2 #27; for Owner — REJECT without prior ChangeOwner |
| Two concurrent CRs | Apply in order (TimestampUTC, ChangeRequestId); conflicting on one field — second REJECT after first applies |
| Multiple devices of one NetworkId | One vote; approval from any device of the identity counts as that NetworkId’s vote (idempotent by CR id + NetworkId) |
| Repeat JoinRequest | See §6.2 |
| Leave while Banned | Ban remains; Leave is not Unban |
| Rejoin after Leave with old ban | JoinRequest accepted; Approve does not clear ban; separate Unban required |
| Hard delete on catch-up | See §8 |
| Clocks outside ±5 min | Do not apply until inside window; do not silently widen the window |
| Admin approves join while RemoveAdmin in parallel | If by local apply time the initiator is already not Admin/Owner — REJECT that Approve |
| Admin initiated CR, then Ban in parallel | By apply time: if initiator is Banned — REJECT their admin CR (§2 #23); do not count Banned votes in quorum |

---

## 8. Offline, ordering, hard delete, catch-up

**Catch-up policy** (Actual State poll order — **locked** by user, §2 #21):

1. Nodes keep a continuous journal of accepted `MessageId` (and CR id) + Actual State snapshot.
2. **Obtaining / catching up Actual State** on the client — poll sources **strictly by priority** until a sufficient set of State frames is obtained (snapshot / missing CR ids / Sender Key Distribution), or sources are exhausted:
   1. **Server** (opaque State-class ciphertext server, TTL ≤ 6 months — §14);
   2. **Known nodes over UDP**;
   3. **Bluetooth**;
   4. **LoRa / Meshtastic** (compact frames / hint only; full snapshot over LoRa — MUST NOT as a large body per §13.3 matrix — then stub + fall back to a thicker channel).
3. Accepted frames are applied **locally** after signature and trust-ref checks; a server response is **not** membership truth by itself (§2 #20, §9).
4. MSG feed catch-up (Ephemeral, TTL ≤ 1 day) uses the **same channel order** unless stated otherwise; on Mesh — under §13 limits.
5. Hard delete: after accepted DeleteMessageRequest the message row and its body/attachments are **physically removed locally**; a separate minimal marker `Deleted(MessageId)` without text, preview, or payload is retained for replay rejection.
6. For late joiners and on catch-up: if only Delete or Deleted marker arrived — **do not** restore text; feed slot shows no content (empty gap / missing row — UI choice; semantics “message does not exist”).
7. If Add never arrived but Delete did — accept Delete as an absence marker (idempotent).
8. Out-of-order Add after Delete with the same MessageId — REJECT Add.
9. Membership snapshot on join: after Approve the new member receives a compressed **Actual State snapshot — full dump** (members + trust refs + isBot, Role/Status of each, group policy: name, avatar-ID, AttachmentPolicy — §2 #32) together with a **collection of quorum signatures over the snapshot hash** (§2 #33: each voting NetworkId signs; newcomer verifies §5 threshold, else snapshot is not applied) and MSG catch-up per policy above; CR chain remains a journal for verify/audit, snapshot is the resulting state at issue time. Snapshot delivery — same poll order §2 #21.

---

## 9. Server role

| Allowed | Forbidden |
|---|---|
| Store opaque CR/MSG/approval ciphertext | Read bodies, decide rights |
| Serve compressed copies to the client | Vote in quorum |
| Size/rate limits (as today 256 KiB per message) | Be the source of roles for UI |
| Fan-out to registered addressees | Replace trust refs |

A server with trust rating 0.8–1.0 in diagrams is the preferred server; absence of a server does not cancel CR in pure mesh (completion is slower, unfinished-quorum risk higher).

---

## 10. Scaling

| Growth | What breaks first | What to change later |
|---|---|---|
| Tens of members | Full CR poll still tolerable | Keep full poll |
| Hundreds | Polling all NetworkIds and storing trust refs on client | Trusted sample / committee + state snapshots |
| Thousands | Client Actual State and feed catch-up | Feed sharding, cold storage, drop full fan-out |
| Many groups per user | I/O and battery on mobile | Lazy sync of inactive groups |
| Many devices per NetworkId | Delivery duplicates | Dedup by id; one vote per NetworkId already in model |
| Several server instances | Inbox replication needed | Same as current store-and-forward; no group semantics on server |

**Target v1 scenario (locked, §2 #30):** up to ~50 human NetworkIds per group; larger — separate phase.

---

## 11. Peak load on server and channels

| At peak | Behavior (locked §2 #35 + rest) |
|---|---|
| What slows first | Long-poll / server inbox delivery; then UDP queues; mesh degrades first of all |
| What is rejected | Over `MaxCiphertextBytes`; **> 10 puts/min from one NetworkId → HTTP 429** (§2 #35); on LoRa — binaries and text > 250 chars already |
| Queues | CR and approvals **higher priority** than outbound MSG/attachments **> 10 KiB** (§2 #35); on server — FIFO without parsing body types |
| Mesh | Binaries and long text are cut; keep short CR/alerts longer |
| Recovery after peak | Client catches up missing ids from server; expired CR are not resurrected; MSG catch-up per §8; server TTL — §14 |
| Pure mesh without server | CR may complete if the online set covers the threshold; else — timeout |

---

## 12. Security

| Topic | Decision / proposal |
|---|---|
| Who has access to what on device | Actual State, trust refs, feed, keys — local to the device user |
| Server | Ciphertext only; routing metadata (id, from/to, time) visible to server operator — minimize |
| Secrets | Private keys only on client; not in git, not on server |
| Member device compromise | Valid MSG in their name; revoke — CR Exclude/Ban + trust-ref update; alert manually (from diagrams) |
| Owner compromise | Can initiate ChangeOwner/admins, but quorum required; emergency path — human quorum on Exclude/ChangeOwner |
| Outsider with public fields | Without private key cannot assemble signature → REJECT |
| Role UI | Does not reveal message bodies; Owner/Admin display — from local membership |
| Banned sees Owner/Admin | **Locked (§2 #28):** yes, for 1:1 escalation; does not grant vote or group write feed |
| Maintenance | Single ChangeType ↔ role ↔ quorum-needed registry; REJECT automated tests; do not scatter checks only in UI |

---

## 13. Channels: user MSG and technical messages (Mesh / UDP / Server)

This section locks the **plane policy** for groups: what rides which channels, who sends to whom, how to dedup and catch up after hard delete. It builds on working 1:1 in ShortP2P / TorgLink and explicitly marks what groups still lack.

### 13.0. What already exists in code (1:1) vs what groups need

| Already in 1:1 (baseline) | Groups need additionally |
|---|---|
| `ChatDeliveryPath`: Auto / Server / Mesh; manual Server↔Mesh; Auto — fallback to server when UDP unavailable | Per-member / per-payload channel choice; one peer may be Mesh-only, another Server-only |
| `IsMeshtasticPathActive`, `IsCommunicatingViaMessengerServer`, `ActiveChannelChanged` / `FormatChannel` (TRL-28) | UI “group member channels” + group attachment policy (§6.3a) on top of the path |
| Server: store-and-forward of `Message.EncryptedDataBase64`, fan-out by devices `TgtNetworkId` (`DeviceFanoutService`), limit `MessageLimits.MaxCiphertextBytes` = 256 KiB; Blob separate up to ~62 MiB | **v1 (§2 #38):** one put + multi-target / expand target list; group semantics on server **do not** appear |
| ChatWire kinds: Text, Image, File, TransferOffer/Control, UserInfo, Vocab*, CompressedText, SessionProbe, MlKemCapability | New kinds / wrappers for CR, approvals, Deleted markers, membership/key sync (or a separate plane over the same server) |
| Meshtastic: `EnsureMeshtasticAllowsBinary` + `MaxMeshtasticMessageChars` = 250 (SHO-29 / TRL-33); TorgLink UI cuts binaries on active mesh path (TRL-34) | Same for group fan-out; stub “type + download via server” for members that have Server |
| SHO-31 (branch `feature/SHO-31-exclude-binary-over-lora`, **not yet in current submodule tip** on `experimental/TLP-1`): `ChatWireCodec.IsForbiddenOnMeshtastic` (Image/File/Transfer*/UserInfo), skip queued binary retries, strip Meshtastic destinations | **Mandatory predecessor** before group code (§2 #42) |
| Inbox dedup: `SeenServerMessageEntity` by MessageId across servers | Dedup MSG/CR id per group + channel (UDP + Server + Mesh may deliver the same) |
| Receipts: `SubmitDeliveryReceiptUseCase` on server (by DeviceId) | **Groups / CR (§2 #39, LOCK):** exactly one receipt — peer **or** server; not N-of-N / not “N/M” UI; Mesh not separately required |

### 13.1. Critique of naive approaches

1. **Same payload on all channels.** Mesh (LoRa/Meshtastic) is a narrow airtime and ~250-char text limit; binaries and UserInfo/avatar must not go there. Pushing the same ChatWire Image/File/CR-with-snapshot over Mesh either fails or degrades the whole group because of one “mesh-only” member.
2. **Server as membership/role authority.** Contradicts ShortP2P and §0/§9: server stores opaque ciphertext. If role UI or Accept Join is taken from the server “as truth”, a hidden arbiter appears and drifts from local Actual State after offline.
3. **Mesh for large binaries / full Actual State snapshot.** Airtime fills up, delivery is unreliable, half-duplex + duty cycle (ShortP2P.LoRa). Large bodies — Server only (and UDP when possible); on Mesh — short pointers / stub.
4. **Pure P2P fan-out without server when N≫2.** Sender must deliver to every member; under partial reachability feeds diverge, CR quorum hangs. Without optional store-and-forward, offline catch-up is expensive.
5. **Technical CR “as ordinary chat text”.** Mixing with MSG feed breaks priority, dedup, and UI; on Mesh a long CR will not fit 250 chars without a separate compact schema.

### 13.2. Proposed approach

#### Boundaries

| Plane | Contents | Who decides to accept | Server |
|---|---|---|---|
| **MSG** | Feed Add / Edit / Delete; attachment bodies per group policy | Signature + NetworkId trust ref; no quorum | Optional ciphertext / Blob server |
| **CR** | Join/Approve/Ban/Unban/Exclude, roles, name/avatar, `SetAttachmentPolicy` (**no Leave** — §2 #27) | Initiator signature + local quorum (§5) | Optional sealed CR/approval server |
| **TECH (service)** | CR receipts (§2 #39: **one** — first accepting node or any available server), key/membership sync hints, “attachment on server” stub, compact alert, **`LeaveNotice`** (leave; signature, no quorum — §2 #27) | Local rules; **membership without CR changes only via `LeaveNotice`**; receipt is not a quorum vote | CR receipt: from first node and/or on put to server; sync hints — like CR/MSG by size; `LeaveNotice` — compact frame, class **State** for catch-up (§14.2) |

Channels are **transport**, not rights policy. Peer path preference (as in 1:1 Auto): **Server (if available and path is not Mesh) → UDP/LAN → Bluetooth → Meshtastic/LoRa**. Manual Mesh in 1:1 disables server inbox (`AcceptsServerTransport`); for groups — see §13.5.

#### Data on the wire (minimum)

- Common: `GroupId`, `MessageId` / `ChangeRequestId`, `FromNetworkId`, `CreatedUtc`, signature, ciphertext body.
- MSG: kind Add|Edit|Delete; for attachments — type + size + optional `BlobId`/transfer meta (on Mesh without body).
- CR: `ChangeType`, target NetworkId, metadata payload (name, etc.); approval references `ChangeRequestId`.
- TECH stub: `AttachmentStub { MessageId, MediaType, SizeHint, FetchHint=Server }` without binary body.

#### Rejections

| Condition | Behavior |
|---|---|
| Binary / UserInfo / Transfer* on active Meshtastic path | REJECT / skip (as `EnsureMeshtasticAllowsBinary` + SHO-31 policy) |
| Text / compact CR > 250 chars on Meshtastic | REJECT on that path; queue for Server/UDP |
| Group toggle violation (§6.3a) | REJECT locally at sender and receiver |
| Ciphertext > 256 KiB on server message API | Server rejects; large bodies — Blob API |
| Sender on manual Mesh, recipient Server-only | **Proposal:** stub/delivery error for that member + catch-up when a shared channel appears; do not break Mesh policy for others |
| CR did not reach quorum by timeout | Expired (§7); do not “force” via server as a vote |

#### Change cost

- Extend router from 1:1 `ChatP2PSession` to **GroupSession / fan-out planner** (per-recipient channel + per-payload class).
- Merge SHO-31 before group mesh.
- New wire kinds or GroupEnvelope container; per-group id dedup journal.
- UI: channel is not one per “chat”, but a member reachability summary.

#### Why this is better

Separating MSG/CR/TECH + the channel matrix keeps ShortP2P philosophy, does not kill LoRa airtime, and does not make the server a rights arbiter. Offline catch-up reuses the existing ciphertext server.

### 13.3. Channel policy matrix

Legend: **MAY** — allowed within limits; **MUST NOT** — forbidden by protocol/client; **prefer** — prefer when the channel is available.

| Payload class | Server | UDP (LAN / short mesh IP) | Meshtastic / LoRa |
|---|---|---|---|
| Short MSG text (≤ 250 chars) | MAY | MAY | MAY |
| Long MSG text / CompressedText | MAY | MAY | **MUST NOT** (cut or stub + Server only) |
| MSG photo/video/voice/document (body) | MAY (group limits + Blob/message) | MAY (if size fits UDP) | **MUST NOT** |
| MSG TransferOffer / Control | MAY | MAY | **MUST NOT** (SHO-31) |
| MSG Edit / `DeleteMessage` CR (compact identifiers only) | MAY | MAY | MAY if fits in 250 |
| Attachment stub (“type + download from server”) | prefer origin | MAY | **MAY** (main way to hint an attachment on mesh) |
| CR join/ban/role/meta (compact) | prefer | MAY | MAY at ≤ 250; else **MUST NOT** on Mesh |
| CR with snapshot / group avatar | MAY | MAY | **MUST NOT** avatar body; on Mesh — id/hash only |
| Quorum approvals | prefer | MAY | MAY (short) |
| Key / membership sync (full) | prefer | MAY | **MUST NOT** full; hint id + catch-up from Server/UDP |
| CR receipts (one, §2 #39) | MAY (put to server = sufficient signal) | MAY (first accepting node) | **MUST NOT require** a separate Mesh receipt if one already exists from node/server |
| UserInfo / personal avatar | MAY | MAY | **MUST NOT** (SHO-31) |
| Reliability / order | Server + inbox; order not globally guaranteed | Best-effort; client dedup | High loss; manual retry; LoRa auto-retry window |

**Group binary toggles (§6.3a):** even if the owner enabled photo/video/voice/docs, an **active Meshtastic path to a specific recipient still MUST NOT carry the body** — only stub + body delivery over Server/UDP when the recipient is reachable there. Toggle ≠ permission to break TRL-34 / SHO-29 / SHO-31.

### 13.4. Fan-out model for groups

```mermaid
flowchart TB
  S[Sender] --> P[Fan-out planner]
  P --> R1[Recipient A: Server]
  P --> R2[Recipient B: UDP]
  P --> R3[Recipient C: Mesh only]
  R1 --> Store[(Ciphertext server)]
  Store --> R1b[Inbox A]
  R3 --> Stub[Stub / short CR/MSG]
  Stub -.->|body later| Store
```

**Who sends to whom (v1 proposal):**

1. Sender builds **one logical** MSG/CR id.
2. For each Active member (except self) chooses the **best available channel** per §13.3 matrix and payload class.
3. **Server path (locked §2 #38):** **one put** of ciphertext + **`TgtNetworkId` list** (multi-target / server expand list); server distributes to target device inboxes. N independent puts from the client in v1 are **not** used. Server **does not** interpret GroupId as rights and **does not** keep a roster — only routing by the provided list. Clients fetch inbox.
4. **UDP path:** direct (or short 1–3 hop relay) delivery to those with a fresh LAN/presence endpoint.
5. **Mesh path (locked §2 #53):** only allowed compact frames; **unicast only** to known member MeshIds. Radio-broadcast (including TECH alert) in v1 **no**.
6. Pure P2P without server is acceptable for small online groups; for offline catch-up **prefer** Server store-and-forward ciphertext.

The server **does not** vote in quorum and **is not** the source of Actual State.

### 13.5. Preferred route and fallback

| Situation | Behavior |
|---|---|
| **Actual State catch-up** (locked §2 #21) | Poll: **server → UDP (known nodes) → Bluetooth → LoRa**; lower channel only if upper did not yield needed State frames |
| Auto, outbound delivery, Server available | prefer Server (**proposal**, aligned with catch-up) |
| Peer visible over UDP, no Server | UDP |
| Peer Meshtastic only | Compact MSG/CR/stub only; binary — Failed for that peer + stub if text hint exists; body waits for Server/UDP |
| Sender manual Mesh (1:1 analog) | Outbound: Mesh limits. **Inbound Actual State and feed (Ephemeral) catch-up:** if server available — it is **first** (§2 #21, §2 #40) |
| Mixed group (some Server, some Mesh-only) | Per-recipient: thick channels — full body; mesh-only — stub; one MessageId |
| Mid-flight channel change | Dedup by id; SHO-31 skip if queue suddenly on Meshtastic |

### 13.5a. Actual State poll (detail)

```mermaid
flowchart TD
  Start[Need Actual State catch-up] --> S{Server available?}
  S -->|yes| Spoll[Request State from server]
  Spoll --> Sok{Enough frames / snapshot?}
  Sok -->|yes| Apply[Local signature check and apply]
  Sok -->|no| U
  S -->|no| U{Known UDP nodes?}
  U -->|yes| Upoll[Poll peers over UDP]
  Upoll --> Uok{Enough?}
  Uok -->|yes| Apply
  Uok -->|no| B
  U -->|no| B{Bluetooth peers?}
  B -->|yes| Bpoll[Poll over Bluetooth]
  Bpoll --> Bok{Enough?}
  Bok -->|yes| Apply
  Bok -->|no| L
  B -->|no| L[LoRa: compact / hint]
  L --> Apply
```

- Parallel poll of all channels at once by default **no** (airtime, battery). **Proposal:** on slow server response, UDP may start in parallel without starting LoRa until thick channels are exhausted.
- Multiple replies from different channels → dedup by id; local trust-ref check wins, not “who answered first from the server”.

### 13.6. Dedup, order, offline catch-up, hard delete

1. **Dedup:** canonical id (`MessageId` / `ChangeRequestId`); client keeps a per-group seen-set (like `SeenServerMessageEntity`, but per group + all channels). Repeat from UDP after Server — ingest skip, ack if needed.
2. **Order:** feed by UTC ±5 min + id tie-break (§6.4); channel does not guarantee order. CR — by (TimestampUTC, ChangeRequestId) (§7).
3. **Offline catch-up Actual State:** poll order §2 #21 / §8 / §13.5a; CR/approvals/State preferred over large Blobs.
4. **Hard delete (TRL-107):** an accepted `DeleteMessage` CR leaves marker `Deleted(MessageId)` without body; a self-delete CR is accepted on the author signature, while moderation needs the normal quorum. Catch-up does not restore text; Add after Delete → REJECT (§8).
5. **Mesh-loss:** message may stay Pending/Failed until manual retry (like LoRa-only auto-retry window in `ChatP2PSession`); for groups Failed for one recipient need not Failed for the whole fan-out. **UI (§2 #41, LOCK):** only shared status from one receipt (peer **or** server); aggregates “12/30” / “N/M” **cancelled**, not deferred.

### 13.7. Edge cases and concurrency

- Simultaneous delivery of one MSG over Server and UDP → dedup; UI once.
- Two devices of one NetworkId → one logical recipient; server fan-out by DeviceId already exists; CR vote — one per NetworkId.
- Peak outbound CR + attachments → local queue: CR/approvals before Blob; on Mesh Blob is not even queued.
- Recipient banned mid-send → after local Ban apply, outbound to them stops; ciphertext already on the server may still be readable while the key is valid — key/trust-ref revocation is a separate CR (**open question** on key rotation).
- Partial fan-out (10 of 30 got the CR) → quorum counts only accepted votes; initiator retries undelivered.

### 13.8. Channel scaling

| Growth | What breaks | What to change |
|---|---|---|
| N members ↑ | Outbound fan-out O(N) from sender device | Server-side fan-out from one put’s target list; client sends one ciphertext |
| Many mesh-only | Airtime and manual retries | Stub+Server for bodies; CR compact only; group size limit on pure mesh |
| Many groups / device | Battery, long-poll | Lazy sync of inactive groups (§10) |
| Several servers | Inbox duplicates | Already: MessageId dedup; keep for groups |

Target v1: ~50 human NetworkIds (§10, §2 #30) with a server; pure mesh — substantially smaller (**proposal:** guide ≤ 10 online).

### 13.9. Peak load on server (group fan-out)

| At peak | Behavior |
|---|---|
| Slows | Long-poll / inbox delivery; writing N fan-out copies; Blob put |
| Rejected | > `MaxCiphertextBytes`; **> 10 puts/min from one NetworkId → HTTP 429** (§2 #35); over-quota Blob |
| Queues | Server FIFO without body parsing; client prioritizes CR/approvals before MSG/attachments **> 10 KiB** (§2 #35) |
| Recovery | Clients catch up missing ids; expired CR are not resurrected |
| Group amplification | Without multi-target peak = O(N)×MSG put from client; **v1 (§2 #38):** one put + expand list — server inbox write peak remains O(N), but client upload is O(1) |

### 13.10. Channel security

| Topic | Rule |
|---|---|
| Body confidentiality | E2E; server and mesh neighbors without group/pair keys do not read content |
| Metadata | Server sees from/to/time/size; Meshtastic channel PSK does not replace TorgLink signatures — signature and trust ref are mandatory |
| Mesh broadcast | In v1 **forbidden** (§2 #53); unicast only. Do not send member lists and key trust refs over the air |
| Outsider on server | Without key — ciphertext only; cannot forge Accept without a member key |
| Rogue client on Mesh | May flood airtime — rate limit / ignore on receive; group rights do not change from that |
| Maintenance | One §13.3 matrix + REJECT tests on Meshtastic for forbidden kinds |

### 13.11. Meshtastic / LoRa (summary, aligned with code)

- Avatars (personal and group) are **not** carried over mesh.
- Binary bodies — REJECT / skip on active Meshtastic path; stub “type + download via server” when the recipient has a server.
- Text ≤ 250 chars (`MaxMeshtasticMessageChars`).
- Fit CR and short TECH into the limit; otherwise Server/UDP only.
- Code today: `EnsureMeshtasticAllowsBinary`, UI TRL-34; catch submodule up with SHO-31 (`IsForbiddenOnMeshtastic`, skip queued retries).

---

## 14. Group encryption: sender keys, rotation, and server wipe

Code baseline today (1:1): pairwise session `P2PSession` (AES-128 + HMAC after ECDH); on server-path — `ServerCipherSession` / envelope; server stores `EncryptedDataBase64` and purges by unified `MessengerInboxOptions.MessageRetention` (default **30 days**, `MessageRetentionHostedService`); device inbox copy is removed on delivery receipt. Groups and epoch keys are not in code yet.

### 14.1. Critique of naive approaches

1. **One eternal shared group key (GCK).** Compromising one member’s device reads the **entire** group feed for the epoch; Exclude/Ban requires O(N) wrap rotation after every leave. Rejected by the user for v1: **sender keys** chosen.
2. **Server knows membership and itself distributes / rotates the key.** Directly violates §2 #20 and ShortP2P model: server without group semantics. Leak or capture of the server = member map + ability to inject a “new” key.
3. **TTL classification by decrypt or by “membership”.** Server must not open bodies and must not keep a roster. Lifetime is therefore set by a **transparent retention class** that the client sets on put, not by inferring “this is a CR of group X”.
4. **Only pairwise encrypt MSG to each** (no sender keys). Confidentiality is good, but cost is O(N) per message and there is no single feed; for fan-out and mesh more expensive than sender keys.
5. **Wipe on server “immediately after hard delete in UI” without a tag.** Server does not see Delete in plaintext; without a short TTL on the feed plane, deleted text may sit in ciphertext until general retention (today up to 30 days) and be fetched by a late device.
6. **Keep the whole feed on the server for 6 months “just in case”.** Inflates disk, widens the window for legal/operator access to metadata and old ciphertext; contradicts the stated 1-day MSG limit.

### 14.2. Proposed approach

#### Key boundaries

| Material | Where it lives | Purpose | On server |
|---|---|---|---|
| Identity signature key | Client | Sign CR/MSG, trust ref | No |
| **Sender Chain Key** (per *sender × group*) | Sender client | Symmetric ratchet key used by the sender to encrypt their MSG/attachments in the group | No |
| **Sender Key Distribution** (initial chain key / re-share, sealed to recipient pubkey) | Clients; distribution frame copies may sit on server as opaque put | Give newcomer / update others with sender X’s key | Ciphertext only → `TgtNetworkId` |
| Pairwise 1:1 sessions | As today | Deliver distribution frames and service TECH when no ready channel | Envelope as in 1:1 |

**v1 model (locked by user, §2 #31): sender keys** — each Active member has **their own** chain key per group; the receiver stores keys of **all** other senders (one per member). Compromising one member’s device reads **only their** feed, not others’ messages. Signature remains personal (NetworkId trust ref); sender key never replaces signature.

#### Data

- `SenderKeyId` (per sender × group; monotonic generation counter + GUID), chain key (e.g. 32 bytes), ratchet counter (chain index), optional sender public ratchet key if an asymmetric ratchet step is used.
- Message ciphertext carries `SenderKeyId` + chain index (inside AEAD or in AD) so the receiver selects that sender’s key and advances the ratchet to index.
- Locally: per group — own chain key + table “member NetworkId → their chain state” (one per sender); store ratchet skips in a window (like skipped keys in 1:1); beyond the window — body does not open.
- On server put: routing `SrcNetworkId`, `TgtNetworkId`, `CreatedUtc`, **`RetentionClass`** (transparent), opaque body. **No** GroupId→members table.

#### `RetentionClass` (how the server wipes without knowing membership)

The server **does not** classify by group meaning. The client sets the class on put; purge looks only at `CreatedUtc` + class (extension of today’s unified `MessageRetention`).

Wire enum (§2 #47):

| Value | Code | TTL | What to put |
|---|---|---|---|
| **State** | **0** | **≤ 6 months** | Snapshot / chain fragments for Actual State catch-up; CR and quorum approvals; `DeleteMessage` CR (TRL-107); Sender Key Distribution |
| **Ephemeral** | **1** | **≤ 1 day** | MSG Add / Edit; feed attachment stub; **feed attachment body Blobs** (§2 #43); receipts and other short feed TECH |

**Backward compatibility (§2 #47):** if `RetentionClass` is **absent** (old client / old put) — server treats as **`State` (0)** by default.

**Locked (§2 #43):** feed attachment Blobs — Ephemeral.  
**Locked (§2 #47):** wrong class does not grant rights — only wrong TTL; clients still check signature/trust ref locally.

Code alignment: today one 30-day TTL for everything. Groups need **dual-class** retention (or a message tag + two cutoffs in `MessageRetentionHostedService`). **1:1** on the same server — **keep 30 days** (§2 #45).

#### Distributing sender keys

1. Group creation: creator generates **their** group chain key (`SenderKeyId`, generation 1); stores locally; no self-distribution needed.
2. After ApproveMember (quorum applied): **every Active member** sends the newcomer their Sender Key Distribution (their initial chain key), sealed to the newcomer’s pubkey, over 1:1 / server put (`RetentionClass=State`); the newcomer, on joining, generates **their** chain key and distributes to all Active. Result O(N) distribution frames per join, each independent.
3. Ordinary MSG: sender advances **their** ratchet (chain index+1), encrypts with their chain key; fan-out ciphertext to members (§13); server does not see the key. Receiver advances **that sender’s** ratchet to the indicated index (skipped keys in window).
4. Mesh: do **not** broadcast chain keys over radio; distribution — addressed only and preferably Server/UDP (§13.3).

#### Rotation (updating the sender’s own sender key)

With sender keys **whole-group rotation on leave is not needed**: the left member simply stops receiving others’ distribution frames, and others delete their chain state — their own key is dead for new messages, and they cannot read others’ feeds because they do not know those keys.

Triggers for updating **one’s own** sender key (re-share, **locked §2 #44**): after local apply of `ExcludeMember` / `BanMember` / accepted TECH `LeaveNotice` — **automatically** for every remaining Active member (cut the left member off from reading **my future** messages). Explicit TECH `SenderKeyReshare` is optional for manual rotation (compromise without Exclude); **forced** rotation of someone else’s key via CR does not exist. Optional scheduled rotation.

```mermaid
sequenceDiagram
  actor A as Sender (group member)
  participant L as Local Actual State
  participant M as Remaining Active
  participant S as Server (opaque)
  A->>L: New generation SenderKeyId+1, new chain key
  A->>L: TECH SenderKeyReshare (or consequence of Exclude/Ban/LeaveNotice)
  L->>M: Sender Key Distribution (A’s new chain key) to each remaining Active
  M->>S: put distribution RetentionClass=State (optional)
  Note over M: A’s old chain key stays local for history
  M->>M: New MSG from A only under new generation
  Note over S: Left member gets no distribution; old ciphertext on server lives by class TTL
```

Rules:

1. After re-share, locally **new** MSG from the sender — only under the new generation of their chain key.
2. Excluded / banned / left member **does not** receive distribution; their own sender key is deleted at others (their “messages” are no longer accepted — they are not a member anyway). They cannot read others’ future feeds regardless of re-share: they lack those chain keys.
3. Server **does not** choose “who gets distribution”; the client sends N separate frames to known NetworkIds from **local** membership.
4. Missed distribution (offline): State catch-up ≤ 6 months; without it a lagging member cannot read **that sender’s** bodies (UI: “no sender key”; other feeds remain available).
5. **Do not** require re-encrypting history on the server (expensive and breaks the feed’s 1-day TTL). History stays on devices under old chain-key generations; server feed is short anyway.

#### Wipe: server vs device

| Where | What is wiped | Criterion |
|---|---|---|
| Server Ephemeral | Ciphertext MSG Add/Edit, stub, receipts, feed blob | `CreatedUtc` older than **1 day**; plus existing inbox-copy removal on receipt |
| Server State | Snapshots, catch-up CR/approvals, `DeleteMessage` CR (TRL-107), Sender Key Distribution | `CreatedUtc` older than **6 months** |
| Device after hard delete | Message row with text and attachment bytes locally; separate minimal marker | Policy §8; **does not** depend on whether the server already wiped ciphertext |
| Device after Leave/Exclude | Receive no new distributions; **wipe** chain keys (own and others’) and group feed locally | **Locked (§2 #46):** wipe local feed and group keys at the excluded member; remaining — delete their chain state + **auto** re-share own keys (§2 #44) |

Group hard delete: Add/Edit messages remain Ephemeral (1 day); the identifier-only `DeleteMessage` CR is State (≤ 6 months, TRL-107) so an offline member can still learn about the deletion. The original row and content are physically removed locally; only the separate minimal marker remains.

### 14.3. Edge cases and concurrency

- Two concurrent re-shares from one sender → generation tie-break (higher `SenderKeyId` wins; if equal — TimestampUTC, frame id); chain state may temporarily hold both generations until reconciled.
- Approve + Reshare race: newcomer must receive **final** chain keys of all senders after both; else repeat distribution.
- Ratchet far ahead (sender sent, receiver offline): advance chain to index from the frame; skipped-key window is bounded — beyond it body does not open; wait for catch-up/retry.
- Member offline > 1 day: will not catch feed from server; Actual State and distribution still may (up to 6 months). Product expectation: feed — “recent”; membership and keys — “longer”.
- Member offline > 6 months: need a live peer or new Approve/snapshot from members; server State is already empty.
- Leak of one sender’s chain key without Exclude: only **that** sender’s feed is readable; heal with their re-share (new generation), without touching others.
- Client tagged ordinary MSG as State: server will keep up to 6 months — hole in feed wipe policy. **Proposal:** receivers accept MSG, but sender-client policy + linter/test; server may cap max size for State harder without parsing the body.
- Multiple devices of one NetworkId: distribution to NetworkId; each device fetches inbox; sender’s chain key is one per identity (devices of one NetworkId share chain state — as they share 1:1 session today).

### 14.4. Scaling

| Growth | Effect | What to change |
|---|---|---|
| N members | Distribution O(N) on join/leave/re-share; store N chain states on client | On frequent membership change — throttle re-share; compact chain-state table (32 B + counters per sender) |
| Many key generations | Client memory | Keep last K generations per sender + skipped window; do not open old bodies without key |
| State 6 months × many groups | Server disk | Quotas per NetworkId; no group roster index on server |
| Ephemeral 1 day | Feed catch-up only “yesterday” | Accept as v1 product norm |

### 14.5. Peak load on server

- Auto re-share after Exclude/Ban/LeaveNotice → State put spike (up to N distributions per sender). Do not parse bodies; limit **≤10 puts/min** per NetworkId else **429** (§2 #35); clients — jitter/throttle re-share.
- MSG peak → Ephemeral; short TTL reduces accumulation vs current 30-day default.
- Purge: two cutoffs (1 day / 6 months) hourly (as today’s `MessageRetentionHostedService`); index by `(RetentionClass, CreatedUtc)`.
- After peak: server frees itself by TTL; clients do not wait for a server “wipe ACK” for local hard delete.

### 14.6. Security

| Topic | Rule |
|---|---|
| Server | No chain keys, no roster, no re-share decision; sees Src/Tgt, time, TTL class, sizes |
| Inferring membership from fan-out | Operator may statistically link frequent same Tgt — minimize: do not write GroupId→members; do not log “group”; later if needed — padding/unrelated ids (**proposal** not in v1) |
| Excluded member | Gets no new distributions; their chain state deleted at others; cannot read others’ feeds (future and past without their keys) — one-device compromise limited to that owner’s feed |
| Distribution spoof | Distribution frame must be signed by the sender (trust ref) and consistent with local membership; else REJECT |
| State TTL 6 months | Long catch-up ciphertext window for membership and keys — acceptable; do not put feed bodies there |
| Maintenance | Tests: after Ban + re-share old sender-key generation does not open their new MSG; excluded cannot open others’ feeds without their chain keys; Ephemeral purge < 24h+ε; State lives up to 6 months |

### 14.7. Why this is better

Sender keys isolate members: device compromise reads only that owner’s feed; leave/ban — delete their chain state and **auto** re-share remaining members’ own keys (§2 #44). Server stores frames with **two TTLs without knowing membership**; 6-month / 1-day limits cover Actual State and key catch-up and a short window for deleted/ordinary feed on the server. Cost — O(N) chain states and distribution frames on membership change; at target ~50 members (§2 #30) this is acceptable.

---

## 15. Diagram sync (documentation debt)

| Topic | ODT / png (`group-support-schema`) | Remaining debt |
|---|---|---|
| SetAvatar, quorum, bots, Unban, TTL, catch-up channels, BanReason, Role+Status | Updated in generators | — |
| Join UX Pending | In plan §6.2 | Add to pro interaction diagram |
| Owner/Admin visibility + 1:1 | In plan §6.5 | Reflect in user/pro images |
| Sticky ban / attachments | In ODT (member Status, AttachmentPolicy) | Pro images on next user/pro generator run |

---

## 16. Open questions (need user confirmation)

Marked as **proposal** above; short list for answers:

1. ~~CR timeout 72 hours — OK?~~ **Closed by user:** timeout **24 hours** from `CreateUtc` (§2 #26).
2. ~~Leave as a separate CR type — OK?~~ **Closed by user:** Leave is **not a CR**; local action + signed TECH notice `LeaveNotice` (no quorum). All nodes remove the left member; clients with a server fan-out group remove them from put targets (§2 #27).
3. ~~Banned sees owner/admins and may open 1:1 — OK?~~ **Closed by user:** yes, sees and may open 1:1; MSG and vote forbidden (§2 #28).
4. ~~Pending applicant does not see full membership — OK?~~ **Closed by user:** yes, does not see; at most group name and status «Ожидаем одобрения» (“Awaiting approval”) (§2 #29).
5. ~~Target group size v1 (~50 NetworkId) — OK?~~ **Closed by user:** yes, ~50 human NetworkIds — v1 target; larger — separate phase (§2 #30).
6. ~~Group encryption model~~ **Closed by user:** in v1 — **sender keys** (per-sender chain key), not shared GCK and not a “separate phase” (§2 #31, §14).
7. ~~Actual State snapshot for newcomer: format and who signs after quorum~~ **Closed by user:** format — full dump of members/roles/policy (§2 #32); signature — **every voter**, quorum signature collection over snapshot hash, newcomer verifies threshold (§2 #33).
8. ~~Server rate limit and CR priority over attachments — OK as direction?~~ **Closed by user:** from one NetworkId **at most 10 requests/min**, else **HTTP 429**; CR/approvals higher priority than outbound MSG/attachments **> 10 KiB** (§2 #35).
9. ~~Is RejectMember needed as a separate type, or is “request expired / not approved” enough?~~ **Closed by user:** `RejectMember` **not needed**; request either Approve or expires / is cancelled (§2 #36).
10. ~~Edit window: when to introduce a finite limit?~~ **Closed by user:** no limit in v1; finite window — **next phase** (§2 #9).
11. ~~Voice: confirm “allowed by default” and whether a separate MaxVoiceBytes is needed?~~ **Closed:** voice **allowed** by default; `MaxVoiceBytes` = **90 KiB** (92 160 B) — Concentus measurement ~88 KiB for 60 s @ 12 kbit/s OGG Opus Economy, ceil to 10 KiB (§2 #17, §6.3a).
12. ~~Attachment policy packing: one CR `SetAttachmentPolicy` or separate toggles/sizes?~~ **Closed by user:** one CR for whole policy (§2 #37).
13. ~~Fan-out v1: N× 1:1 put to server **or** one put with multi-target / server expand list?~~ **Closed by user:** one put + multi-target / expand list (§2 #38).
14. ~~Mesh: addressed delivery to members only **or** allow radio-broadcast for tiny TECH alerts?~~ **Closed by user:** **unicast** only (§2 #53).
15. ~~Group receipts: needed at all; if yes — Server/UDP only, no Mesh requirement?~~ **Closed / LOCK:** delivery signal = **one** receipt from a **peer (member)** **or** from the **server** (§2 #39). Do not collect per-member aggregates.
16. ~~Manual Mesh: fetch Ephemeral/feed from server first too?~~ **Closed by user:** yes — if server available, it is preferred for the feed too (§2 #40).
17. ~~Per-recipient delivery state in UI (delivered 12/30) — needed in v1?~~ **Cancelled permanently (not deferred):** UI “N/M” / “12/30” / “100/100” **not built**; only shared status from peer or server receipt (§2 #41).
18. ~~Merge SHO-31 into ShortP2P tip before group code — OK as mandatory predecessor?~~ **Closed by user:** yes, mandatory (§2 #42).
19. ~~Server TTL State 6 months / Ephemeral (MSG Add/Edit) 1 day~~ **Closed by user; TRL-107 adds State for the identifier-only `DeleteMessage` CR** (§2 #18–19, §14).
20. ~~Feed attachment Blobs also Ephemeral (1 day) — OK?~~ **Closed by user:** yes, feed Blobs — Ephemeral ≤ 1 day (§2 #43).
21. ~~Sender-key re-share: auto / explicit / forced CR?~~ **Closed by user:** automatic for every remaining after Exclude/Ban/LeaveNotice; no forced rotation of someone else’s key (§2 #44).
22. ~~1:1 traffic on same server: keep unified 30-day TTL or also Ephemeral 1 day?~~ **Closed by user:** keep **30 days** for 1:1 (§2 #45).
23. ~~At excluded member, wipe local feed and group keyring by default — OK?~~ **Closed by user:** yes, wipe (§2 #46).
24. ~~Transparent `RetentionClass` tag on put — OK?~~ **Closed by user:** `State = 0`, `Ephemeral = 1`; if tag absent on server default **State** (§2 #47).
25. ~~Part boundaries §4.1~~ **Closed:** confirmed by user (§2 #22).
26. ~~After `ChangeOwner` former owner becomes Admin — OK?~~ **Closed by user:** becomes **Member** (§2 #48).
27. ~~Ban/Leave do not change Role field (Status cuts rights)~~ **Closed by user:** on Ban Role may stay (Status cuts rights, §2 #23); on Leave keep Role **for history**; new join → Role=**Member** automatically (§2 #49).
28. ~~Bots in v1 are never Owner/Admin — OK?~~ **Closed by user:** yes (§2 #50).
29. ~~Ban-reason extensions~~ **Closed:** full enum 0–15 locked (§2 #24, §4.3 BanReason table).
30. ~~Is ban reason required, or may it be “unspecified”?~~ **Closed by user:** required (1–15); `Unspecified=0` for compatibility only (§2 #51).
31. ~~Ban-reason visibility~~ **Closed:** banned, owner, Active admins, and `Role=Member` see the wording (§2 #25).
32. ~~Free-text ban comment: forbid / up to N chars Server/UDP only?~~ **Closed by user:** short text **everywhere**, **≤ 30 characters** (§2 #52).

---

## 17. Next steps

1. ~~Confirm §16 proposals~~ — closed; channels §13 and key/TTL §14 locked.
2. Update odt/generators for matrix, Join/role UX, channels, sender keys.
3. ~~RetentionClass / dual TTL / multi-target~~ — wave 1 (TRL-67).
4. ~~SHO-31 on tip~~ — wave 1 / ShortP2P `experimental/TLP-1-wave1-infra`.
5. ~~Group transport~~ — wave 2 (TRL-72).
6. ~~Client Actual State DAL~~ — wave 3 (TRL-79).
7. ~~UI shell~~ — wave 4 (TRL-91); stub `IGroupService`, no network wiring.
8. **TRL-97 (in progress):** client reads group `AttachmentPolicy`; show policy on Group Info; on oversize attach — compress-to-fit dialog with **automatic** quality; type disabled — refuse without send. Full re-encode pipeline — subtasks. Create Group entry on Chats (𐀪𐀪𐀪).
9. Next: live GroupSession ↔ UI. **Do not build:** delivery aggregates “N/M” / per-recipient counters (decision §2 #41 cancelled, not deferred).
