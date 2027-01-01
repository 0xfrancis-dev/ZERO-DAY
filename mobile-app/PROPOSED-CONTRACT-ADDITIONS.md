> **SUPERSEDED (31 Dec 2026).** Agent 1 implemented the backend on the `website` branch (see `website/docs/API.md`) with different routes and shapes (explicit enrolment, Markdown lessons, natively idempotent completion, page-based pagination, `/profile` for portfolio visibility, `/profile/achievements`). The mobile app now follows that real API. This file is kept only as history; do not implement from it.

# Proposed API additions for review

**Status (21 Dec 2026): owner replied "I approve". Interpreted as approval to implement the MOBILE CLIENT side using the default answers listed in section 10. Still NOT published into `/shared`, and NOT implemented on the backend (Agent 1). Until the backend ships these routes the app shows "Not available yet" (404 handled).**
- `shared/SHARED-CONTRACT.md` and `shared/API_CONTRACT.md` were **not modified**.
- The mobile app now calls the new endpoints below (client implemented, see `STATUS.md`); against a server that lacks them it degrades gracefully. Shared contracts are unchanged; the owner must still amend them.
- Every column and table below is a suggestion. SHARED-CONTRACT section 4 says exact schema needs owner approval.
- Author: Agent 2 (mobile). Backend decisions belong to Agent 1 and the owner.

Existing baseline (from the audited archive, `backend/laravel/routes/api.php`): `/api/v1` with `auth/register`, `auth/login`, `auth/logout`, `me`,
`academy/courses`, `academy/assessments/{key}`, `academy/assessments/{key}/submit`, `certificates`, `verify/{publicId}` (public), `game/career`,
`game/attempts`, `game/attempts/{id}/submit`, `game/promote`, `admin/*`.

---

## 0. Review against the shared contracts

### 0.1 Route groups

SHARED-CONTRACT section 2 lists these groups: `auth, profile, academy, courses, assessments, certificates, portfolio, game, career, notifications, community`.
All proposed routes are placed **inside groups that already exist**. No new top-level group is introduced.

| Proposed route family | Group used | In SHARED-CONTRACT? |
|---|---|---|
| Lessons, course detail, progress | `/academy` | yes |
| Achievements | `/game` (see 0.3) | yes |
| Portfolio | `/portfolio` | yes |
| Notifications | `/notifications` | yes |

### 0.2 Existing mismatches found (not caused by this proposal; need an owner decision)

| # | SHARED-CONTRACT / API_CONTRACT says | Archive actually implements | Impact on mobile |
|---|---|---|---|
| 1 | Group `/profile` | `GET /me` | App uses `/me` |
| 2 | Groups `/courses` and `/assessments` | `/academy/courses`, `/academy/assessments/{key}` | App uses `/academy/...` |
| 3 | Group `/career` | `/game/career` | App uses `/game/career` |
| 4 | Public verification not listed as a group | `GET /verify/{publicId}` | App uses it |
| 5 | "Use stable opaque IDs" | Courses and assessments use integer `id` plus a slug `key`; certificates use opaque `public_id` | Proposal identifies courses and lessons by slug `key` |
| 6 | "ISO 8601 timestamps in UTC" | Certificate `issued_at` is a date only (`2026-12-20`) | App accepts both; new endpoints use full timestamps |
| 7 | API_CONTRACT error shape is "proposed" `{message, errors}` | Laravel returns this shape for 422; other errors return `{message}` | App handles both |
| 8 | Contract expects clients to receive an auth mechanism "explicitly selected" | Sanctum bearer tokens (`createToken`) | App uses it; owner should confirm it as the selected mobile/game mechanism |

### 0.3 Achievements have no group of their own

SHARED-CONTRACT section 4 lists `achievements` under **Game** tables, and section 2 has no `/achievements` group.
This proposal therefore uses **`/api/v1/game/achievements`**, not a new group. (An earlier draft of this file said `/achievements`; that is withdrawn.)

### 0.4 Conformance of each proposal to the contract rules

| Rule (source) | How the proposal complies |
|---|---|
| Laravel is the sole authority (SHARED 3, 5) | Progress, achievements, notifications and portfolio are computed and stored server-side. Clients send only "I completed lesson X". |
| Clients cannot award credentials (SHARED 5, API_CONTRACT Authority) | No endpoint accepts a score, rank, achievement or certificate. Lesson completion never issues a certificate. |
| Authorize every protected call (API_CONTRACT Security) | All routes are behind `auth:sanctum`; the user comes from the token, never from a URL or body field. |
| Rate-limit assessment, auth, verify (API_CONTRACT Security) | New write routes get throttles (section 8). |
| Public data minimal (SHARED 6) | Public portfolio (if built) exposes the minimum listed in 4.3. |
| Stable IDs, UTC timestamps (API_CONTRACT conventions) | Slug keys and `…Z` timestamps. |
| Validate all input server-side | See each request. |
| Breaking changes need approval (SHARED 2, 7) | Every proposal is **additive**. Existing responses are unchanged. |

---

## 1. Conventions used by all proposed endpoints

- Base: `/api/v1`. JSON in and out. `Accept: application/json`.
- Auth: `Authorization: Bearer <Sanctum token>` (same as existing private routes).
- Timestamps: UTC ISO-8601, e.g. `2026-12-20T15:04:05Z`.
- Errors: `{"message": "...", "errors": {"field": ["..."]}}` (`errors` only for 422).
- Status codes: `200`, `201`, `401` (no or bad token), `403` (not allowed), `404`, `409` (duplicate request still in progress), `422`, `429` (with `Retry-After` seconds).
- Pagination (lists that can grow): cursor style `?limit=20&cursor=<opaque>`; response `{"data":[...],"next_cursor":"..."|null}`.

---

## 2. Academy: course detail, lessons, progress

### 2.1 Endpoint table

| # | Method and route | Purpose | Auth | Idempotency |
|---|---|---|---|---|
| A1 | `GET /academy/courses/{courseKey}` | Course with modules, lessons and this user's progress | Bearer | n/a |
| A2 | `GET /academy/courses/{courseKey}/lessons/{lessonKey}` | Lesson content | Bearer | n/a |
| A3 | `POST /academy/courses/{courseKey}/lessons/{lessonKey}/complete` | Record that the user completed a lesson | Bearer | **Required** `Idempotency-Key` |
| A4 | `GET /academy/progress` | One row per course the user has started, for the dashboard | Bearer | n/a |

`GET /academy/courses` (existing) is unchanged.

### 2.2 A1 example

`GET /api/v1/academy/courses/cybersecurity-foundations`

```json
{
  "key": "cybersecurity-foundations",
  "title": "Cybersecurity Foundations",
  "description": "…",
  "difficulty": "beginner",
  "skills": ["Threat and risk basics", "Reading simple logs"],
  "modules": [
    {
      "key": "m1-threats",
      "title": "Threats and risk",
      "position": 1,
      "lessons": [
        { "key": "what-is-a-threat", "title": "What is a threat?", "position": 1, "estimated_minutes": 8, "completed": true },
        { "key": "risk-basics", "title": "Risk basics", "position": 2, "estimated_minutes": 10, "completed": false }
      ]
    }
  ],
  "assessments": [
    { "key": "cybersecurity-foundations-final", "title": "Final assessment", "pass_percent": 70, "max_attempts": 3, "unlocked": false }
  ],
  "progress": {
    "completed_lessons": 1,
    "total_lessons": 12,
    "percent": 8,
    "last_activity_at": "2026-12-20T15:04:05Z",
    "next_lesson_key": "risk-basics"
  }
}
```
`percent` is computed by the server. `unlocked` is the server's decision (see open question Q3). 404 if the course is unpublished or unknown.

### 2.3 A2 example

`GET /api/v1/academy/courses/cybersecurity-foundations/lessons/what-is-a-threat`

```json
{
  "key": "what-is-a-threat",
  "course_key": "cybersecurity-foundations",
  "title": "What is a threat?",
  "position": 1,
  "estimated_minutes": 8,
  "blocks": [
    { "type": "heading", "text": "Threat, vulnerability, risk" },
    { "type": "paragraph", "text": "A threat is anything that could cause harm…" },
    { "type": "list", "items": ["Threat", "Vulnerability", "Risk"] },
    { "type": "code", "language": "text", "text": "grep FAILED /var/log/auth.log" },
    { "type": "callout", "tone": "info", "text": "All examples are fictional." }
  ],
  "completed": false,
  "previous_lesson_key": null,
  "next_lesson_key": "risk-basics"
}
```
Rationale for structured `blocks` instead of Markdown: keeps the mobile app free of a Markdown renderer dependency (4 GB laptop, lean app) and is the same on web.
`code` blocks are **display only** and are never executed by any client (vision safety rule). Allowed block types: `heading, paragraph, list, code, callout`. Clients ignore unknown types.

### 2.4 A3 example

```
POST /api/v1/academy/courses/cybersecurity-foundations/lessons/what-is-a-threat/complete
Authorization: Bearer <token>
Idempotency-Key: 3f1c2b9e-7a64-4d0e-9d52-1b0f6f2d8a11
Content-Type: application/json

{}
```
Body is empty on purpose: no client time, score or "percent" is accepted (extra fields are ignored). The server stamps `completed_at` itself.

`200`:
```json
{
  "lesson_key": "what-is-a-threat",
  "completed": true,
  "already_completed": false,
  "progress": { "completed_lessons": 2, "total_lessons": 12, "percent": 17, "last_activity_at": "2026-12-20T15:06:40Z", "next_lesson_key": "risk-basics" }
}
```
Completing an already-completed lesson returns `200` with `"already_completed": true` and unchanged progress. Completion is monotonic (a lesson never becomes uncompleted by this API).
Errors: `404` unknown/unpublished, `422` missing or invalid `Idempotency-Key`, `429`.
Lesson completion **does not** complete a course, issue a certificate or grant a promotion. Certificates continue to be issued only by the existing assessment pass flow (`AssessmentService::submit`).

### 2.5 A4 example

`GET /api/v1/academy/progress`
```json
{ "courses": [
  { "course_key": "cybersecurity-foundations", "title": "Cybersecurity Foundations", "completed_lessons": 2, "total_lessons": 12, "percent": 17,
    "last_activity_at": "2026-12-20T15:06:40Z", "assessment_passed": false, "certificate_public_id": null }
] }
```
Matches the API_CONTRACT "Course progress" concept (course ID, status, completed lessons, percentage, last activity).

### 2.6 Database dependencies

| Table | In SHARED-CONTRACT inventory? | Use | Suggested columns |
|---|---|---|---|
| `courses`, `assessments`, `assessment_attempts` | yes, exist in archive | unchanged | n/a |
| `course_modules` | yes | A1 | `id, course_id FK, key, title, position` unique `(course_id,key)` |
| `lessons` | yes | A1, A2 | `id, course_module_id FK, key, title, position, estimated_minutes, blocks JSON, published bool` unique `(course_module_id,key)` |
| `lesson_progress` | yes | A1, A3, A4 | `id, user_id FK, lesson_id FK, completed_at` unique `(user_id,lesson_id)` |
| `enrollments` | yes | optional | See Q2: enrol implicitly on first completion, or explicit |
| `idempotency_keys` | **NO: new, needs approval** | A3 (and optional others) | see section 5 |

Foreign keys with cascade on user delete; index `(user_id, completed_at)`. All reversible migrations, SQLite-compatible, no PostgreSQL-incompatible features (vision requirement).

### 2.7 Connection to existing backend
- Progress `percent` is derived from `lesson_progress` joined to `lessons` of a published course.
- `assessment_passed` comes from existing `assessment_attempts.passed`.
- `certificate_public_id` comes from existing `certificates` (latest `status = active` for the course/programme).

---

## 3. Achievements

### 3.1 Endpoint

| # | Method and route | Auth |
|---|---|---|
| B1 | `GET /game/achievements` | Bearer |

`200`:
```json
{
  "achievements": [
    { "key": "first-certificate", "title": "First Certificate", "description": "Earned your first platform certificate.",
      "earned_at": "2026-12-20T15:30:00Z", "source": { "type": "certificate", "ref": "ZD-8K2M4Q7X" } },
    { "key": "mission-m01-passed", "title": "UNKNOWN LOGIN cleared", "description": "Passed mission M01.",
      "earned_at": "2026-12-19T09:12:00Z", "source": { "type": "mission", "ref": "M01" } }
  ]
}
```
Read-only. No create/update endpoint exists for clients. `source.ref` for certificates is the public ID only (never an internal numeric ID).

### 3.2 Who awards them
Only server code awards achievements, as a side effect inside existing transactions:

| Trigger | Existing code that would call the awarder |
|---|---|
| Certificate issued | `CertificateService::issue` |
| Mission attempt verified and passed | `GameService::submitAttempt` (after the verifier accepts the transcript) |
| Promotion granted | `GameService::promote` |
| Lesson/course milestones | A3 handler (optional) |
Awards are written to the audit log (existing `audit_logs`) so they are traceable. A revoked certificate does not remove an achievement unless the owner decides so (Q5).

### 3.3 Database
SHARED-CONTRACT lists `achievements` under Game. Two options:
- **Option A (recommended, no new table beyond the contract):** `achievements` holds **per-user awarded rows**: `id, user_id FK, key, title, description, source_type, source_ref, earned_at`, unique `(user_id,key)`. Definitions live in config/code.
- **Option B:** an `achievement_definitions` table plus awards. This is a **new table** not in the inventory and needs owner approval. It also allows showing "locked" achievements.

Mobile works with either; with Option A only earned achievements can be shown.

---

## 4. Portfolio

### 4.1 Endpoints

| # | Method and route | Purpose | Auth |
|---|---|---|---|
| C1 | `GET /portfolio` | The signed-in user's own portfolio | Bearer |
| C2 | `PATCH /portfolio/visibility` | Turn the public portfolio on or off | Bearer |

Authoring portfolio projects stays on the website (Agent 1) for now; mobile is read-only apart from the visibility switch.

C1 `200`:
```json
{
  "visibility": { "is_public": false, "public_slug": null },
  "headline": "Aspiring SOC analyst",
  "certificates": [
    { "public_id": "ZD-8K2M4Q7X", "programme": "Cybersecurity Foundations", "issued_at": "2026-12-20", "status": "active", "verify_url": "https://…/api/v1/verify/ZD-8K2M4Q7X" }
  ],
  "skills": ["Threat and risk basics", "Reading simple logs"],
  "projects": [ { "id": "p_01", "title": "Phishing triage write-up", "summary": "…", "url": null } ],
  "achievements": [ { "key": "first-certificate", "title": "First Certificate", "earned_at": "2026-12-20T15:30:00Z" } ],
  "career": { "rank_title": "Junior Analyst" }
}
```
C2 request `{ "is_public": true }` → `200 { "visibility": { "is_public": true, "public_slug": "ada-9f3k2" } }`. `public_slug` is random and unguessable, not derived from the email or name. Turning it off removes public access immediately.
Errors: `422` for non-boolean.

### 4.2 Database
| Table | In inventory? | Use |
|---|---|---|
| `portfolio_projects` | yes | `projects` (columns for Agent 1: `user_id, title, summary, url, position`) |
| `user_skills` | yes | `skills` |
| `certificates` | yes, exists | `certificates` |
| `user_profiles` | yes | `headline`, `is_public`, `public_slug` (columns to add; Agent 1 to confirm) |

### 4.3 Connection to existing backend and privacy
- **Certificates:** read from the existing `certificates` table. Only `status = active` appear in the **public** view; the owner's own view (C1) may also show revoked/superseded with their status, matching existing `GET /certificates`. The certificate itself is still verified through the existing public `GET /verify/{publicId}`; the portfolio never re-signs or re-issues anything.
- **Skills:** `user_skills` should be derived from `certificates.skills` of active certificates (server-computed), optionally extended on the website. Clients cannot add skills through mobile.
- **Achievements:** the same awarded rows as B1.
- **Career:** only a display title from the server's career summary, no salary, in any public view.
- **Never exposed publicly:** email, real internal IDs, token data, attempt scores, salary (SHARED-CONTRACT section 6).
- A public read route (e.g. `GET /portfolio/public/{slug}`, no auth, throttled 60/min) is for Agent 1/website; mobile does not need it and it is not specified here.

---

## 5. Idempotency

### 5.1 Header format
`Idempotency-Key: <UUID version 4, lowercase, 36 characters>` e.g. `3f1c2b9e-7a64-4d0e-9d52-1b0f6f2d8a11`.
Regex: `^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$`.
The client generates one key **per user action** and reuses the same key for every retry of that action. A new action gets a new key.

### 5.2 Where it applies

| Endpoint | Key |
|---|---|
| A3 lesson complete | **Required** |
| Existing `POST /academy/assessments/{key}/submit` | **Optional, additive.** With a key, a retry after a lost response returns the stored result instead of consuming another attempt. Without it, behaviour is unchanged. |
| Notifications read (D2/D3) | Not needed (naturally idempotent) |
| Auth, promote | Not used (promote is already server-checked and safe to repeat) |

### 5.3 Server behaviour (duplicate handling)

Keys are scoped per user: unique `(user_id, key)`. Stored with: HTTP method, normalized path, SHA-256 of the request body, response status, response body, `created_at`.

| Situation | Response |
|---|---|
| New key | Process normally; store the response; return it |
| Same key, same user, same method + path + body hash, original **finished** | Return the **stored status and body unchanged**, plus header `Idempotency-Replayed: true`. Nothing is processed twice. |
| Same key, original **still running** | `409` with `Retry-After: 1` and `{"message":"A request with this key is still being processed."}` |
| Same key, **different** method/path/body | `422` `{"message":"This Idempotency-Key was already used for a different request."}` |
| Key missing where required | `422` with `errors: {"Idempotency-Key": ["…required"]}` |
| Key malformed | `422` |
| Same key used by a different user | Treated as a different key (scoped by user); no information leaks between users |
| Original request failed with a `5xx` | Result **not** stored; the retry is processed fresh |
| `4xx` validation results | Stored and replayed (same input would fail the same way) |

Retention: 24 hours, then a scheduled prune. A client must not replay a key after 24 h; if it does, it is simply processed as new (safe for the monotonic lesson completion).

---

## 6. Offline synchronisation and retry behaviour

### 6.1 What mobile does offline (once A1-A4 are approved)

| Data | Offline behaviour |
|---|---|
| Courses, course detail, lesson content already opened | Read from on-device cache; visible banner "Offline: showing saved data from <time>" (already built for existing screens) |
| Lesson completion (A3) | **Queued** locally, shown as "Pending sync", **not** counted in the server progress until accepted |
| Assessment submit, promotion request, sign-in, sign-up | **Never queued.** Shows an error; the user retries manually. (Assessments are limited and server-scored.) |
| Certificates, achievements, portfolio, notifications | Read-only cache, replaced on every successful fetch |

### 6.2 Queue rules
- Queue item: `{ idempotencyKey, courseKey, lessonKey, queuedAt }`. `queuedAt` is shown to the user only; it is **not sent** and the server ignores client time.
- Stored per user. On sign-out or a different user signing in, the queue is cleared.
- Replayed **in order**, one at a time, when connectivity returns or the app opens/resumes.
- Same Idempotency-Key reused on every retry of an item.

### 6.3 Retry policy

| Server answer | Client action |
|---|---|
| `2xx` (including `Idempotency-Replayed: true`) | Remove from queue; update progress from the response |
| Network error / timeout / `5xx` | Keep; retry with backoff 5 s, 30 s, 2 min, 10 min, then every 10 min; max 20 attempts then mark "Needs attention" (kept, user can retry) |
| `409` | Wait `Retry-After`, retry with the same key |
| `429` | Wait `Retry-After`, retry with the same key |
| `401` | Pause the queue, keep items, ask the user to sign in again; resume only for the same account |
| `404` or `422` | Remove from queue and tell the user why (for example, lesson unpublished) |

### 6.4 Conflict resolution
Server wins. A lesson completed on web and again on mobile returns `already_completed: true`. After every sync the app **replaces** local progress with the server's `progress` object. The app never shows a locally-computed percentage as final.

### 6.5 Offline honesty rules (from the final acceptance checklist)
Pending items are labelled "Pending sync"; the dashboard shows server numbers plus a "N changes waiting to sync" line, never merged into the percentage.

---

## 7. Notifications

| # | Method and route | Purpose | Auth |
|---|---|---|---|
| D1 | `GET /notifications?limit=20&cursor=` | Own notifications, newest first | Bearer |
| D2 | `POST /notifications/{id}/read` | Mark one read | Bearer |
| D3 | `POST /notifications/read-all` | Mark all read | Bearer |

D1 `200`:
```json
{ "data": [
  { "id": "n_7Gk2", "type": "certificate_issued", "title": "Certificate issued", "body": "Cybersecurity Foundations", "created_at": "2026-12-20T15:30:00Z", "read_at": null,
    "link": { "type": "certificate", "ref": "ZD-8K2M4Q7X" } }
], "next_cursor": null, "unread_count": 1 }
```
`id` is opaque. A user can only read/mark their own notifications (404 for someone else's id, to avoid leaking existence). Table: `notifications` (in inventory): `id, user_id, type, title, body, link_type, link_ref, read_at, created_at`.
Push notifications (device tokens, `expo-notifications`) are **out of scope** and not proposed; they would add a native module and a new table and need a separate decision.

---

## 8. Authentication, authorization and rate limits (all proposals)

- All routes are inside `Route::middleware('auth:sanctum')`. No new public routes.
- Authorization is by token user: every query is scoped `where user_id = auth()->id()`. No route accepts a user id.
- No admin endpoints are proposed. Content authoring (courses, lessons, achievement definitions) belongs to the website/admin area (Agent 1).
- Suggested throttles: `GET` 60/min; `POST .../complete` 60/min; `PATCH /portfolio/visibility` 10/min; `POST /notifications/*` 30/min.
- A revoked/expired token returns `401`; mobile clears the session (already implemented).
- Never return: `correct` answers, other users' data, internal numeric IDs for new resources, secrets.

---

## 9. Career summary documentation request (no new endpoint)

`GET /game/career` and `POST /game/promote` return `summary` whose shape is not documented. Request: document these fields so mobile can render a structured career screen (suggested names, to be matched to the engine): `rank_title`, `rank_index`, `salary` (and currency), `promotion_eligible` (bool), `requirements: [{ "label", "met" }]`. Until documented, mobile shows top-level primitive fields generically. The checksummed `profile` envelope stays opaque to clients.

---

## 10. Open questions for the owner / Agent 1

| # | Question | Mobile default if unanswered |
|---|---|---|
| Q1 | Identify courses and lessons by slug `key` (proposed) or by opaque public IDs (contract wording)? | slug `key` |
| Q2 | Explicit enrolment endpoint, or implicit on first lesson completion? | implicit |
| Q3 | Is an assessment locked until all lessons are complete? | server decides (`unlocked` flag) |
| Q4 | Achievements: Option A (awarded rows only) or Option B (definitions table)? | Option A |
| Q5 | Does revoking a certificate affect related achievements or portfolio entries? | no |
| Q6 | Allow optional `Idempotency-Key` on the existing assessment submit (additive)? | not sent |
| Q7 | Confirm Sanctum bearer tokens as the mobile/game auth mechanism (SHARED-CONTRACT section 3). | in use |
| Q8 | Public portfolio route design (owned by Agent 1). | not used by mobile |
| Q9 | Where does `Idempotency-Key` retention (24 h) and its table live in the schema approval process? | n/a |

## 11. Implementation order if approved (mobile side)
1. Add types and service methods in `src/api/` for A1-A4 (small, typed, tested with the existing fake-fetch harness).
2. Lesson reader screen + course progress UI.
3. Offline completion queue (`src/sync/`), with unit tests for the retry table in 6.3.
4. Achievements, portfolio and notifications screens.
5. Update `STATUS.md` and `INTEGRATION-HANDOVER.md`.
Nothing here starts until the owner approves.
