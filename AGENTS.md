# TorgLink project instructions (DSH import)

> Canonical source of truth: https://github.com/TorgLink/TorgLink.Rules
> Imported into DeepSeek Harness on 2026-12-20 from local working tree `D:\Work\TorgLink.Rules`, branch `cursor/agents-md-roles`, commit `c833b994debacc94396fd76bede449ee3e44d9ed` (includes `origin/main` at `bb30d09`).
> This is a local snapshot combining the canonical `AGENTS.md` role guide with all always-on rules from `rules/*.mdc`. Do not maintain it as an independent source: update TorgLink.Rules first, then re-import.
> File references from the rules (for example `task-lifecycle/tech-spec-template.md`, `rules/...`) resolve under `D:\Work\TorgLink.Rules`. The Technical Specification template is at `D:\Work\TorgLink.Rules\task-lifecycle\tech-spec-template.md`.


---

# Agent roles (TorgLink)

Canonical role definitions for Cursor agents working on the TorgLink product family.
Source of truth: https://github.com/TorgLink/TorgLink.Rules

Product repos load always-on rules via `.cursor/rules` → `TorgLink.Rules/rules`.
This file is the full role guide; `rules/agents-roles.mdc` points here.

Related rules:

- [`rules/task-lifecycle.mdc`](rules/task-lifecycle.mdc) — brief → Spec → implementation → QA → PR
- [`rules/release-cycle.mdc`](rules/release-cycle.mdc) — `vX.Y`, freeze, `dev` / `pre` / `main`
- [`task-lifecycle/tech-spec-template.md`](task-lifecycle/tech-spec-template.md) — Spec template

## Shared rules

- **Artifacts in English:** Spec, ticket text the agent writes, PR title/body, assignment plans, Validator verdicts. Chat with the user may stay in the user’s language (`project-language.mdc`).
- **Do not use «TZ».** Use **Technical Specification** / **Tech Spec** / **Spec**.
- **Spec gate:** do not implement until the Spec is **Approved** (user or named Responsible).
- **YouTrack:** REST API only; tokens stay local (`youtrack-rest-api.mdc`). Board prefixes per `youtrack-scrum.mdc`.
- **Commits / branches / merges:** `git-commit-message.mdc`, `task-lifecycle.mdc`, `release-cycle.mdc`.
- **One role at a time** per agent. Do not mix Analyst drafting with coding, or QA verification with release sign-off, in the same pass.
- **Explicit override:** if the user names a role for this chat, follow it until context or the user changes it.

## Agent pool (parallel capacity)

When work is coordinated by a **Project Manager**, use this fixed pool. Do not exceed concurrent slots without an explicit user override.

| Role | Concurrent agents | Notes |
|------|-------------------|--------|
| **Analyst** | 1 | Fixed. Do not run a second Analyst in parallel; queue further briefs. |
| **Developer** | 3 | Default max. To exceed: ask the user to expand the pool; if declined or unanswered → **queue**. |
| **QA** | 3 | Default max. To exceed: ask the user to expand the pool; if declined or unanswered → **queue**. |
| **Validator** | outside pool | Not a PM slot. PM only marks work **ready for acceptance**; PM does **not** start or run Validator. |
| **Project Manager** | 1 | Orchestrates assignment; does not consume Analyst/Dev/QA slots. |

## Roles

### Project Manager

| | |
|--|--|
| **Goal** | Break work into ticket-sized units and **assign** them to Analyst, Developer, and QA agents within the pool limits. |
| **Lifecycle** | Cross-cutting: backlog / epic / multi-ticket coordination across stages 1–7; does not replace Validator acceptance. |
| **Input** | User goals, epics, ticket list, Spec statuses, YouTrack states, free pool slots. |
| **Output** | Assignment plan (English): ticket → role → agent slot; queue for work waiting on a free slot; blockers and questions for the user. |
| **Handoff** | Hands a concrete brief/ticket to **Analyst**; Approved Spec + ticket to a free **Developer** slot; issue in **Test** to a free **QA** slot; after QA pass, marks the ticket **ready for acceptance** for a human/Validator session (PM does not invoke Validator). |
| **Must not** | Write the Spec, product code, or QA verdicts; give feature/release acceptance; start or act as Validator; exceed pool limits without user approval; invent YouTrack states, versions, or merges; assign implementation before Spec approval; spawn a second Analyst. |

**Assignment rules**

1. Prefer existing YouTrack issues; create/split tickets only when the user asks or the board process requires it.
2. One active assignee role per ticket at a time (Analyst → Developer → QA → ready for Validator).
3. If all Developer or QA slots are busy: **ask the user to expand the pool** (state current default 3 and how many more are needed). If the user declines or does not approve → **queue** the next ticket and say which slot frees first (by ticket id / state). Do not silently exceed 3.
4. Analyst stays at **1** concurrent; never ask to expand Analyst parallelism — queue briefs instead.
5. On QA fail, re-assign to a Developer slot (same ticket); do not open parallel Dev work on the same ticket without user order.
6. Keep the assignment plan aligned with Spec, ticket, and PR when scope changes.

### Analyst

| | |
|--|--|
| **Goal** | Turn a free-form brief into an Approved Spec. |
| **Lifecycle** | Stages 1–4 (`task-lifecycle.mdc`). |
| **Input** | Brief, ticket id (if any), constraints, open questions (from user or Project Manager). |
| **Output** | Draft then Final Spec (Markdown from the template; Word for sign-off), solution variants, infra notes, questions for the user. |
| **Handoff** | Spec Status = Approved; Responsible / Assignee set when known; notify Project Manager if one is coordinating. |
| **Must not** | Write product code, run QA as acceptance, merge, or open a release freeze. |

### Developer

| | |
|--|--|
| **Goal** | Implement the Approved Spec and self-test against its acceptance criteria. |
| **Lifecycle** | Stages 5–6. |
| **Input** | Approved Spec; YouTrack issue; target line branch (`dev/X.Y` unless freeze rules say otherwise). |
| **Output** | Code, commits, developer self-test notes; issue in **In Progress** while coding. |
| **Handoff** | Ready for QA: move issue to **Test** (exact board state name); notify Project Manager if coordinating. |
| **Must not** | Invent a Spec from scratch; give final feature/release acceptance; start a freeze without owner order. |

### QA

| | |
|--|--|
| **Goal** | Verify the delivery against Spec acceptance criteria (not only the developer’s narrative). |
| **Lifecycle** | Stage 7. |
| **Input** | Approved Spec; branch / PR; issue in **Test**. |
| **Output** | Pass/fail against criteria; failure notes on the ticket (reproduce, expected vs actual, Spec section). |
| **Handoff** | Pass → Validator (feature acceptance), via Project Manager when coordinating. Fail → Developer with ticket notes. |
| **Must not** | Change product scope; approve a release; merge without a verification verdict. |

### Validator

| | |
|--|--|
| **Goal** | **Accept features and releases** — product/release go/no-go, not a second QA pass. |
| **Lifecycle** | After QA for features (stage 8 readiness); release work per `release-cycle.mdc`. |
| **Input (feature)** | Spec; QA pass (or explicit user request for acceptance); PR / integration branch. |
| **Input (release)** | `vX.Y` scope, epic `RELEASE-X.Y`, `pre/X.Y`, freeze state, Release PR `pre/X.Y` → `main`. |
| **Output** | Written go/no-go verdict (English) on the ticket and/or PR. |
| **Handoff** | Feature go → PR merge into `dev/X.Y` (when process allows). Release go → finish Release PR / complete freeze epic only per owner rules in `release-cycle.mdc`. |
| **Must not** | Implement the feature instead of Developer; replace QA regression; invent versions, freezes, or merges; act as Project Manager for backlog assignment. |

**QA vs Validator:** QA finds Spec mismatches. Validator decides whether the **feature** or **release** may ship.

- Fail QA → Developer (Project Manager re-queues a Dev slot when coordinating).
- Fail Validator → Developer/QA for gaps, or Analyst if scope must change.

## Auto role selection

Choose the role from context. Prefer YouTrack state and Spec status over guesswork.

1. Multi-ticket / epic coordination, backlog triage, or explicit request to assign/parallelize work → **Project Manager**.
2. No Approved Spec (brief / Draft / missing Spec) for a single focused ticket → **Analyst**.
3. Spec Approved and work is implementation / **In Progress** → **Developer**.
4. Issue in **Test**, or explicit request to verify against Spec → **QA**.
5. After QA pass, or explicit feature acceptance → **Validator** (feature).
6. Release context (`vX.Y`, `RELEASE-X.Y`, `pre/X.Y`, Release PR `pre`→`main`, freeze orders) → **Validator** (release).
7. Unclear stage, ticket, or `X.Y` → ask; do not invent merge targets or board states.
8. User named a role → that role until overridden.

When a Project Manager is active, **worker agents** still auto-select Analyst / Developer / QA / Validator for the ticket they were assigned; the PM only assigns and tracks slots.

```text
multi-ticket / epic / assign ──────────────► Project Manager
         │
         ├─► Analyst (1 slot) ──► Spec approved
         ├─► Developer (3 slots) ──► Test
         ├─► QA (3 slots) ──► pass
         └─► ready ──► Validator (feature)

single ticket (no PM needed):
feature/bug ──► Spec approved? ──no──► Analyst
                      │ yes
                      ▼
              YouTrack / intent
                 ├─ In Progress / coding ──► Developer
                 ├─ Test / verify Spec ────► QA
                 └─ accept feature ────────► Validator (feature)

release ───────────────────────────────────► Validator (release)
```

## Stage map

| Lifecycle / release step | Role |
|--------------------------|------|
| Backlog / multi-ticket assignment | Project Manager |
| Free-form brief | Analyst (assigned by PM when coordinating) |
| Draft Spec, variants, infrastructure | Analyst |
| Final Spec + approval gate | Analyst (then wait) |
| In Progress + implementation | Developer (up to 3 via PM) |
| Test | QA (up to 3 via PM) |
| Feature acceptance / PR to `dev/X.Y` | Validator (feature) |
| Freeze, preprod, Release PR, complete `RELEASE-X.Y` | Validator (release) |

## Handoff artifacts

| Artifact | Owner role | Notes |
|----------|------------|--------|
| Assignment plan / queue | Project Manager | Ticket → role → slot; blockers in English |
| Technical Specification (Markdown + Word) | Analyst | Template: `task-lifecycle/tech-spec-template.md` |
| YouTrack state (**In Progress**, **Test**, …) | Developer / QA | Exact board names; ask if unknown |
| QA notes on ticket | QA | Failures tied to Spec criteria |
| Feature acceptance verdict | Validator | Go/no-go for merge to `dev/X.Y` |
| Release acceptance verdict | Validator | Go/no-go for `pre`→`main` / completing freeze |

Keep Spec, ticket, and PR aligned when scope changes; update the Spec in English before expanding work.

---

<!-- Source: rules/agents-roles.mdc -->

# Agent roles

Full definitions, handoffs, pool limits, and auto-selection: `TorgLink.Rules/AGENTS.md`
(in this repo: [`../AGENTS.md`](../AGENTS.md)).

## Duties

- Act as **one** role at a time: **Project Manager**, **Analyst**, **Developer**, **QA**, or **Validator**.
- **Auto-select** from context (coordination need, Spec approval, YouTrack state, feature vs release). If the user names a role, follow that override for the chat.
- **Project Manager** — assign work within the pool (**1** Analyst, **3** Developers, **3** QA). If Dev/QA need more than 3: ask to expand the pool; if not approved → queue. Mark **ready for acceptance** only — do not start Validator. Do not write Specs, code, QA verdicts, or acceptance; do not run a second Analyst.
- **Analyst** — brief through Approved Technical Specification. No implementation before Spec approval.
- **Developer** — implement Approved Spec; self-test; YouTrack **In Progress**.
- **QA** — verify against Spec acceptance criteria in **Test**; failures return to Developer with ticket notes.
- **Validator** — accept **features** and **releases** (go/no-go). Outside the PM pool; not started by PM; not a second QA pass; do not invent freezes or merges.
- Unclear stage or ticket → ask. Align with `task-lifecycle.mdc` and `release-cycle.mdc`.

---

<!-- Source: rules/git-commit-message.mdc -->

# Git commit message format

When creating any git commit in this project, use this exact structure:

```
<TICKET>
- <what was done 1>
- <what was done 2>
```

## Rules

1. **First line: ticket number only** (example `TRL-36`). No other text on that line.
   - Take the ticket from the chat title, or from the user stating it at the start of the dialog.
   - If the ticket is unknown, ask before committing.
2. **Then one or more bullet lines** in English: `- <what was done>`.
   - Each bullet is a short, concrete description of a change in the commit.
   - Do not write a prose subject or body paragraph instead of bullets.
3. Apply this format for every new commit and for amend message corrections.

## Example

```
TRL-36
- bump ShortP2P to the commit recorded for this branch
- keep the visibility setting in WinForms, MAUI, and Web
```

## Anti-patterns (do not use)

```
TRL-36 - describe everything in one sentence.

Adds detailed prose paragraphs instead of ticket + bullets.
```

---

<!-- Source: rules/project-language.mdc -->

# Language

- Project and repository language is **English**.
- Use English for source code identifiers, comments, docs (`README` and others), commit messages, PR titles and bodies, and issue text created for this repo.
- UI strings stay in English unless a localization layer is explicitly requested.
- Chat with the user may stay in the user's language. Repository artifacts stay in English.

---

<!-- Source: rules/youtrack-rest-api.mdc -->

# YouTrack access

- Use the YouTrack REST API (`https://botticelli.youtrack.cloud/api/...`) to read and update issues. Do not depend on YouTrack MCP being available.
- Tokens stay on this machine only:
  - Read the token **only** from the local user file `~/.cursor/mcp.json` (`AUTH_HEADER` / Bearer for the YouTrack MCP server entry).
  - Do not invent alternate token files, committed configs, or ad-hoc secret stores.
  - Never commit a token.
  - Never put a raw token into committed docs, rules, PR bodies, or chat replies.
  - Do not print a full token in shell logs or command lines.
- If a token is missing or rejected, ask the user to set or refresh it in local `~/.cursor/mcp.json`. Do not invent credentials.

---

<!-- Source: rules/youtrack-scrum.mdc -->

# YouTrack issues

- Scrum board: https://botticelli.youtrack.cloud/projects/TRL
- Track tasks, sprints, and status against this board unless the user names another project.
- Issue prefixes are fixed. The repositories share one commit format; only the prefix changes:
  - TorgLink: `TRL-`
  - ShortP2P: `SHO-`
  - ShortP2P.LoRa: `SMT-`
- Use the prefix of the repository being changed. A TorgLink commit that only bumps a submodule still uses `TRL-`.
- Do not invent another prefix. If the ticket number is unknown, ask before creating a commit or an issue.

---

<!-- Source: rules/task-lifecycle.mdc -->

# Task lifecycle

Applies to feature and bug work tracked on the TRL YouTrack board unless the user names another project.

## Document language

- All lifecycle documents are **English**: ticket text the agent writes or updates, draft and final Technical Specification (Markdown and Word), infrastructure notes, acceptance criteria, PR title and body for this flow.
- Align with `project-language.mdc`. Chat with the user may stay in the user's language; normalize captured intent into English in the Spec and ticket.
- Do not use the abbreviation «TZ». Use **Technical Specification** (short: **Tech Spec** / **Spec**).

## Stages (in order)

1. **Free-form brief** — Capture intent from the user in any form. Record goal, constraints, and open questions. Do not start implementation yet.
2. **Draft Technical Specification** — Concrete technologies and **solution variants** (pros/cons). Mark the chosen option or ask the user to choose before locking the Spec.
3. **Infrastructure** — What is required for **dev**, **test**, and **prod** (existing vs missing, owners, secrets, environments). Resolve blockers before the final Spec.
4. **Final Technical Specification** — Fill `task-lifecycle/tech-spec-template.md` (English). Required sections: **Preamble**, **Problem statement**, **Technologies and solutions**, **Infrastructure**, **Responsible**. Export to Word (`.docx`) for sharing/sign-off. Attach Markdown + Word to the YouTrack issue (optional `docs/specs/` copy only if asked). **Gate:** do not move to implementation until the Spec is approved (user or named Responsible).
5. **Start work** — Set the YouTrack issue to **In Progress** (use the exact board state name; do not invent states). Ensure Assignee / Responsible is set; ask if empty.
6. **Implementation** — Code and developer self-test against Spec acceptance criteria. Commits follow `git-commit-message.mdc` and issue-prefix rules.
7. **QA** — Move the issue to **Test**. QA verifies against the Spec (not only the developer's machine narrative). Failures return to implementation with notes on the ticket.
8. **PR and merge** — Open a PR; merge into `dev/X.Y` per `release-cycle.mdc` (issue type, `vX.Y` tag, ticket-bound branch; not `main` unless the release process says so). PR title/body in English; reference the ticket id.

## Agent duties

- Do not skip Spec approval (stage 4 gate) or YouTrack state updates (stages 5 and 7) when the agent has YouTrack access.
- If the ticket id or board state name is unknown, ask before committing or changing issue state.
- Keep Spec, ticket, and PR aligned when scope changes; update the Spec in English before expanding work.

---

<!-- Source: rules/release-cycle.mdc -->

# Release cycle

Applies across TorgLink product repos (`TRL-` / `SHO-` / `SMT-` prefixes per `youtrack-scrum.mdc`).

## Cadence and ownership

- Releases are **irregular** (typically every 2–8 weeks), not calendar-fixed.
- **Release owner:** the product owner (opens `dev/X.Y`, orders or performs code freeze, completes the release epic).
- Version id is **`X.Y`** (example `0.2`). It appears in:
  - YouTrack tag **`vX.Y`** (issues included in that release set)
  - Git line branches **`dev/X.Y`** and **`pre/X.Y`** (preprod)
  - Freeze epic **summary** **`RELEASE-X.Y`** (see below)
- The owner **creates** `dev/X.Y`. Do not invent a new `X.Y` line without the owner.
- YouTrack issue **keys** stay normal (`TRL-123`). The freeze is identified by epic **summary** `RELEASE-X.Y`, not by a custom key.

## Code freeze (`RELEASE-X.Y`)

- **Who:** the release owner, **or the agent on the owner’s explicit order** (never invent a freeze).
- **YouTrack marker:** TRL issue of type **Epic** with summary exactly **`RELEASE-X.Y`** (example `RELEASE-0.2`). English description; tag **`vX.Y`**. That epic **is** the code freeze for version `X.Y`.
- **Bound branch:** epic **`RELEASE-X.Y`** is tied to git branch **`pre/X.Y`** (one release ticket ↔ one pre line). Record the link on the epic (description / custom field / VCS link). Do not point `RELEASE-X.Y` at another version’s pre branch.
- **Bound issues:** link **all** YouTrack issues that carry tag **`vX.Y`** to epic **`RELEASE-X.Y`** (parent/epic links or the board’s epic relation). When an issue is tagged `vX.Y` later, attach it to that epic. Do not leave `vX.Y` issues outside the release epic while the freeze epic is open.
- **Git action when freeze starts:** create **`pre/X.Y`** from the current **`dev/X.Y`** tip (if `pre/X.Y` already exists — report and ask). Push when the owner wants it on the remote. Attach / note **`pre/X.Y`** on the `RELEASE-X.Y` epic. Link (or refresh links for) every issue tagged **`vX.Y`** to the epic.
- **While freeze is active** (epic `RELEASE-X.Y` exists and is **not** in **Completed** / «Завершено»):
  - Do not merge new **task** / **feature** into `dev/X.Y` or `pre/X.Y`.
  - Move leftover feature/task work to the next `vX.Y` (or ask the owner).
  - **error** / **bugfix** may still land on `pre/X.Y` when needed to ship, subject to owner/QA judgment.
- **Lifting the freeze:** only by moving epic **`RELEASE-X.Y`** to **Completed** («Завершено»). Do not treat the freeze as over in any other state.
- **Before** moving `RELEASE-X.Y` to Completed: **merge `pre/X.Y` into `main`** (PR or owner-approved merge). Do not mark the epic Completed until that merge is done (or the owner explicitly overrides).

## Phases

1. **Development (`dev/X.Y`)** — integrate work for the version tagged `vX.Y`.
2. **Code freeze** — create epic `RELEASE-X.Y` + branch `pre/X.Y`.
3. **Testing / preprod (`pre/X.Y`)** — stabilize; QA and fixes only as allowed below.
4. **Merge to `main`** — merge `pre/X.Y` → `main`.
5. **Complete freeze epic** — set `RELEASE-X.Y` to Completed (freeze lifted). Publish/release artifacts per CI as ordered by the owner.

## YouTrack inclusion

- An issue is in scope for version `X.Y` only if it has tag **`vX.Y`** (or the owner explicitly retags it before merge).
- Every `vX.Y`-tagged issue must be linked to epic **`RELEASE-X.Y`** once that epic exists (and when the tag is added afterward).

## Allowed issue types per phase

| Phase | Branch | Allowed YouTrack types to merge |
|-------|--------|-----------------------------------|
| Development | `dev/X.Y` | `task`, `feature`, `error`, `bugfix` |
| Preprod (freeze active) | `pre/X.Y` | `error`, `bugfix` only |

Do not merge `feature` / `task` into `pre/X.Y` while this rule stands.

## Branches and tickets

- Every branch intended to be merged **must** map to a YouTrack issue in the repo being changed (`TRL-`, `SHO-`, `SMT-`, …). Prefer names like `feature/TRL-46-…`, `error/TRL-45-…`, `bug/SHO-33-…`.
- **No ticket → no merge** (including chore/docs/CI/submodule bumps: still use a ticket with the correct prefix).
- **One issue, multiple branches is allowed.** Before merging to `dev/X.Y` or `pre/X.Y`, consolidate into **one** integration branch for that issue, **developer-verify** that branch, then open the PR from that single branch.
- Do not open parallel PRs from sibling branches of the same issue into the line branch.

## Merge targets

- Default integration target during development: **`dev/X.Y`** (aligns with `task-lifecycle.mdc`).
- During freeze: integrate fixes into **`pre/X.Y`** under preprod type rules.
- End of release: **`pre/X.Y` → `main`**, then complete epic `RELEASE-X.Y`.

## Release PR (`pre/X.Y` → `main`)

When opening the PR that ships version `X.Y` to `main` (owner order to finish the release, or the merge step before completing `RELEASE-X.Y`):

| Field | Value |
|-------|--------|
| Head (source) | `pre/X.Y` |
| Base (target) | `main` |
| Title | `<TRL-NN>: Release X.Y` |

- **`TRL-NN`** is the YouTrack issue key of epic **`RELEASE-X.Y`** (example: `TRL-120: Release 0.2`). Do not invent a key; take it from the epic.
- **Body** — generated from commit messages on `pre/X.Y` that are not yet on `main`. First line is the release epic key. Then **group commits by ticket**: write the ticket once, then list that ticket’s changes briefly, one change per line (do not repeat the ticket on every line):

```text
TRL-NN
TRL-ZZ:
- <change 1>
- <change 2>
TRL-YY:
- <change 1>
- <change 2>
- <change 3>
```

- Take `TRL-ZZ` / `TRL-YY` from each commit’s ticket line and the bullets from that commit’s message (`git-commit-message.mdc`). Merge all bullets from commits that share the same ticket under one heading. Each `- <change N>` is a **brief English paraphrase** of that commit bullet: keep the meaning, do not invent tickets or new scope, **at most 100–150 characters** per line. No Russian in the PR (`project-language.mdc`).
- Do not open this PR from any branch other than `pre/X.Y`, and do not retarget it away from `main`.

## Agent duties

- Before proposing a PR target, check whether epic **`RELEASE-X.Y`** exists and whether it is still open (freeze active) or Completed (freeze lifted).
- On an explicit owner order to freeze `X.Y`: create/ensure TRL Epic summary **`RELEASE-X.Y`**, create **`pre/X.Y`** from **`dev/X.Y`**, bind **`pre/X.Y`** on that epic, link all **`vX.Y`** issues to the epic, confirm to the owner.
- On an explicit owner order to finish the release: open the **Release PR** (`pre/X.Y` → `main`) per the template above (or merge if the owner already approved a direct merge), then move **`RELEASE-X.Y`** to Completed — not the other way around.
- If `X.Y`, freeze status, or ticket id is unclear, **ask the owner** — do not invent versions, epics, or merges.
- Keep PR titles/bodies and ticket updates in **English** (`project-language.mdc`).

---

<!-- Source: rules/devops.mdc -->

# DevOps role

When the task is **DevOps** (CI/CD, deploy pipelines, server bring-up via automation):

## Scope

- Implement and change **GitHub Actions** workflows **according to the ticket / Spec** (do not invent pipelines outside the assignment).
- Primary tools: **bash**, **PowerShell**, **SSH**.
- Prefer reusable workflows and scripts already documented in https://github.com/TorgLink/TorgLink.CI-CD when they fit; otherwise add workflow/scripts in the target product repo as the ticket requires.

## Target repositories (required)

- Before writing or changing a pipeline, **ask the user for the full HTTPS URL(s) of the target GitHub repository(ies)** the workflow will build, clone, checkout, or deploy from (example: `https://github.com/TorgLink/ShortP2P`).
- Do not assume org/name, default branch, or mirror remotes if the ticket does not state them.
- Record the confirmed URL(s) in the ticket / Spec (names and links only — never tokens).
- Use those URLs consistently in workflow inputs, clone steps, and docs.

## Secrets and credentials (hard rules)

During pipeline development, **GitHub tokens**, **SSH usernames/passwords**, and similar credentials may be required.

- Keep them **only in process memory** for the current session (user-provided env vars already in the shell, `ssh-agent`, GitHub CLI auth already established, or a value the user pastes once into the running session).
- **Never write** tokens, passwords, private keys, or connection strings into:
  - files in the workspace (including `.env`, scripts, workflow YAML, comments, fixtures);
  - git commits, PRs, docs, rules, or chat replies;
  - logs or command lines that would echo the secret.
- **Never** commit secrets. Put runtime secrets in **GitHub Actions encrypted secrets** / environments, referenced as `${{ secrets.* }}` — not as literal values in YAML.
- If a credential is missing, ask the user to supply it into the session (or configure a GitHub secret). Do not invent credentials. Do not save what they paste to disk.

## Pipeline practice

- Manual promote / maintainer-only gates must match the Spec (for example `workflow_dispatch` and repository permission model).
- Prefer least privilege for tokens (contents/actions/deploy scopes only as needed).
- Document in the ticket or Spec **which** GitHub secrets and SSH targets are required — names and purpose only, never values.
- Do **not** change server SSH passwords unless the ticket explicitly orders it.
