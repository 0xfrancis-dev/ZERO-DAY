# ZERO//DAY API v1 reference (current implementation)

**Status:** documents what the code defines. It has **not been run end to end** by the author; the feature tests that cover it were written but not executed in the authoring environment. All data in examples is fictional.
Paths are relative to `/api/v1`. Route groups follow `shared/SHARED-CONTRACT.md`; see `ROUTE-MAPPING.md` for gaps.

## Conventions
- JSON in and out. Send `Accept: application/json`; `/api/*` answers JSON regardless.
- **Auth for native clients:** `Authorization: Bearer <token>` (Laravel Sanctum personal access token from `auth/login` or `auth/register`). Browsers use the website's session + CSRF routes instead (`/login`, `/register`, `/logout`; not part of this API).
- Token lifetime: set `SANCTUM_EXPIRATION` (minutes). An expired or revoked token returns `401`; the client must sign in again.
- **Error shape:** `{"message": "...", "errors": {"field": ["..."]}}` (`errors` only for validation). Statuses: `401` not signed in, `403` not allowed, `404` not found, `422` validation or rule violation, `429` rate limited (retry after the `Retry-After` header), `5xx` server fault (retry later; safe to retry only idempotent calls).
- Timestamps: ISO-8601 UTC. Certificate `issued_at` is a date (`YYYY-MM-DD`).
- IDs: certificates use opaque public IDs like `ZD-7K2M-Q9XH-4TBD-R8WN`. Courses and assessments use string `key`s. Database ids are never exposed for certificates. Lists that can grow (notifications, community, admin lists, audit log) are paginated with `?page=` and `?per_page=` (max 50) and answer `{"data": [...], "meta": {"page", "per_page", "total", "last_page"}}`. Small fixed lists (courses, saves, missions) are plain arrays.
- Clients can never send scores, ranks, certificate status or promotion data; any such field is ignored.

## Academy rules in one place
Enrolment and lessons are scoped to the caller. Completion is decided by the server: a reading or exercise lesson is completed by `POST .../complete`; a **knowledge check is completed only when the server records a passing attempt**; a course is completed when every required lesson is done **and** its final assessment is passed. The final assessment (and any assessment) returns `403` until the caller is enrolled and, for the final, has completed all required lessons (`ZERODAY_REQUIRE_LESSONS`, default on). Lessons open in any order unless `ZERODAY_SEQUENTIAL_LESSONS=true`, in which case a locked lesson returns `409`. Withdrawing keeps progress. Achievements are awarded by the server only.

## Endpoints
| Method and path | Auth | Rate limit | Idempotent |
|---|---|---|---|
| `POST /auth/register` | none | 5/min | no |
| `POST /auth/login` | none | 10/min | no (creates a new token each call) |
| `POST /auth/forgot-password` | none | 5/min | yes (always 202, same body) |
| `POST /auth/reset-password` | none | 5/min | no (token is single-use) |
| `POST /auth/logout` | token | none | yes (revokes current token) |
| `GET /auth/me`, `GET /profile` | token | none | yes |
| `PATCH /profile` | token | 20/min | yes |
| `GET /profile/achievements` | token | none | yes |
| `GET /portfolio/{slug}` | **public** | 60/min | yes |
| `GET /courses` | token | none | yes |
| `GET /courses/{key}` | token | none | yes |
| `GET /academy/progress` | token | none | yes |
| `POST /academy/courses/{key}/enroll` | token | 20/min | yes |
| `DELETE /academy/courses/{key}/enroll` | token | 20/min | yes |
| `GET /academy/lessons/{key}` | token + enrolled | none | yes (records "opened") |
| `POST /academy/lessons/{key}/complete` | token + enrolled | 60/min | yes |
| `GET /assessments/{key}` | token | none | yes |
| `POST /assessments/{key}/submit` | token | 20/min | **no**: each call is a counted attempt |
| `GET /certificates` | token | none | yes |
| `GET /certificates/verify/{publicId}` | **public** | 60/min | yes |
| `POST /admin/certificates/{publicId}/revoke` | token + admin | none | no |
| `POST /admin/certificates/{publicId}/reissue` | token + admin | none | no |
| `GET /admin/audit-log?limit=50` | token + admin | none | yes |

Ownership: every authenticated read returns only the caller's own records; admin routes need `users.is_admin`. Admin routes are outside the contract's route groups (proposal pending).

### POST /auth/register
Body: `name` (2-80), `email` (rfc, unique), `password` (10+ chars, letters and numbers), `password_confirmation`, `device_name?` (max 60).
`201 {"token": "1|abc…", "user": {"name": "Ada Obi", "email": "ada@example.com", "is_admin": false}}`. `422` on validation errors.

### POST /auth/login
Body: `email`, `password`, `device_name?`. `200` same shape as register. Wrong password and unknown email give the same `422` message.

### GET /profile (alias GET /auth/me)
`200 {"user": {"name": "Ada Obi", "email": "ada@example.com", "is_admin": false, "profile": {"bio": null, "country_code": null, "portfolio_visibility": "private"}}, "certificates": ["cybersecurity-foundations"]}`; `certificates` lists programme keys currently held (valid only). A user who never edited the profile gets the private defaults.

### PATCH /profile
All fields optional; absent fields are unchanged. Body: `name` (2-80, cannot be empty), `bio` (null or up to 500 chars; HTML tags are stripped), `country_code` (null or two letters, stored upper-case), `portfolio_visibility` (`private` default | `public`). `null` clears `bio` and `country_code`. Email, password, admin status and the target user cannot be changed here. `200 {"user": {...same shape as GET...}}`; `422` with the standard error shape. Idempotent. Example: `{"bio": "Aspiring SOC analyst.", "country_code": "ng", "portfolio_visibility": "private"}`.
`portfolio_visibility` is a stored preference only: there is no public portfolio page or endpoint yet, so `public` currently exposes nothing.

### POST /auth/forgot-password and POST /auth/reset-password
`forgot-password` body `{"email"}` always returns `202 {"message": "If an account exists for that email, a reset link has been sent."}`, whether or not the account exists. The email contains a link to the website's reset page (single use, expires). `reset-password` body `{"token","email","password","password_confirmation"}`: `200` on success, which also **revokes every API token** (all devices must sign in again); `422` for an invalid or expired token or a weak password. In development mail is written to `storage/logs` (`MAIL_MAILER=log`).

### GET /courses
`200 {"courses": [{"key": "cybersecurity-foundations", "title": "Cybersecurity Foundations", "description": "...", "difficulty": "beginner", "skills": ["..."], "assessments": [{"key": "cybersecurity-foundations-final", "title": "...", "pass_percent": 70, "max_attempts": 3}]}]}`

### GET /assessments/{key}
`200 {"key", "title", "pass_percent", "max_attempts", "questions": [{"id": 1, "type": "single|multi|truefalse|short", "prompt": "...", "options": [...]|null, "points": 2}]}`. Correct answers are never included. `404` unknown key.

### POST /assessments/{key}/submit
Body: `{"answers": {"<question id>": <value>}}` (value: option index as string, list of indexes for `multi`, boolean for `truefalse`, text for `short`).
`200 {"score_percent": 80, "passed": true, "pass_percent": 70, "attempts_used": 1, "attempts_allowed": 3, "certificate": {"id": "ZD-…", "programme": "Cybersecurity Foundations"} | null}`.
`422 {"message": "..."}` when attempts are used up or the cooldown (default 30 s) has not passed. Per-question results are deliberately not returned. This is the only way a certificate is issued.

### GET /certificates
`200 {"certificates": [{"id": "ZD-…", "programme", "skills", "issued_at", "issuer", "version", "status": "active|revoked|superseded", "verify_url"}], "disclaimer": "..."}`.

### GET /certificates/verify/{publicId} (public)
`200 {"status": "valid|revoked|superseded|tampered", "valid": true, "certificate": {"id", "holder", "programme", "skills", "issued_at", "issuer", "version"}, "revoked_at"?, "disclaimer": "..."}`. `404 {"status": "unknown", "valid": false, "disclaimer": "..."}` for unknown or malformed ids. `certificate` is omitted when the record fails its signature check. Only the holder's display name is shown, never email or account id.

### Admin
`revoke` body `{"reason": "3-250 chars"}` returns the verify-shape body; `reissue` returns `201` verify-shape for the new certificate (old becomes `superseded`; a revoked certificate cannot be reissued). Every admin action is written to the audit log.

## Game and career (needs the .NET verifier)
On by default (`ZERODAY_GAME_API_ENABLED=true`). Full details are in "Stage 4" below and in `docs/GAME-INTEGRATION.md`.

## Academy, achievements and portfolio (added in Stage 3)
All examples fictional. Standard error shape applies; `403` not enrolled or lessons incomplete, `404` unknown or unpublished, `409` locked lesson, `422` rule violation.

### GET /courses/{key}
`200 {"course": {"key","title","description","difficulty","skills"}, "enrollment": null | {"status","enrolled_at","completed_at"}, "progress": {"required_total":28,"required_done":3,"percent":10,"all_required_done":false,"next_lesson_key":"fnd-confidentiality-integrity-availability"}, "modules": [{"key","title","summary","position","lessons":[{"key","title","kind":"reading|guided_exercise|knowledge_check","estimated_minutes","required","position","status":"not_started|in_progress|completed","assessment_key":null}]}], "final_assessment": null | {"key","title","pass_percent","max_attempts","unlocked":false,"passed":false}}`. Lesson bodies are not included.

### POST /academy/courses/{key}/enroll  ·  DELETE /academy/courses/{key}/enroll
Enrol (idempotent; reactivates a withdrawn enrolment) or withdraw (progress is kept; a completed enrolment cannot be withdrawn). `200 {"enrollment": {"status","enrolled_at","completed_at","last_activity_at"}, "progress": {...}}`.

### GET /academy/lessons/{key}
Requires enrolment. `200 {"lesson": {"key","title","kind","body","estimated_minutes","required","version","assessment_key"}, "status": "in_progress|completed", "module": {"key","title"}, "course_key", "previous_key", "next_key"}`. `body` is Markdown text: render it **as text with a safe Markdown renderer; never as raw HTML**.

### POST /academy/lessons/{key}/complete
Idempotent; the first completion time is kept. `200 {"status":"completed","enrollment":{...},"progress":{...}}`. A `knowledge_check` returns `422` ("completed automatically when you pass it").

### GET /academy/progress
`200 {"enrollments": [{"course_key","course_title","enrollment":{...},"progress":{...}}]}` for the caller only.

### GET /profile/achievements
`200 {"achievements": [{"key":"first-steps","title":"First steps","description":"Complete your first lesson.","awarded_at": null | "2026-03-02T09:15:00+00:00"}]}`. All active achievements are listed; `awarded_at` is set when held. There is no endpoint to claim one.

### GET /portfolio/{slug} (public)
`200 {"portfolio": {"name","bio","country_code","certificates":[{"id","programme","skills","issued_at"}],"completed_programmes":["..."],"achievements":[{"key","title","awarded_at"}],"disclaimer"}}`. `404` when the slug is unknown **or** the owner has set the portfolio to private (the two cannot be told apart). The slug is an opaque 12-character address created the first time the owner makes the portfolio public (`PATCH /profile {"portfolio_visibility":"public"}`; the address is returned as `user.profile.portfolio_path`). Email, account ids, attempts and scores are never included.


## Stage 4: verification, social sign-in, PDF, notifications, community, saves, career, staff
Same conventions. `403` also means "verify your email first" where noted. `503` means the game service (the .NET verifier) is not available; nothing else is affected.

### Email verification
Registration sends a signed link (`/email/verify/{id}/{hash}`, valid 60 minutes; opening it on any device verifies the address). `POST /auth/email/resend` (token, 3/min) sends another: `202`, or `200` if already verified. User objects now include `"email_verified": bool`. Verification is required to: take a **final** assessment, post in the community, and make a portfolio public (each returns `403` with a plain message otherwise).

### Social sign-in (Google, Facebook)
`GET /auth/social/providers` (public) lists the configured providers (empty until credentials are set). `POST /auth/social/{provider}` body `{"access_token", "device_name"?}` (10/min): the app obtains the provider token itself and exchanges it for a ZERO//DAY token: `200` (existing) or `201` (new account) `{"token", "user", "created"}`. `404` if the provider is not configured; `401` if the provider rejects the token; `422` if an account with that email exists and the provider did not verify the address (the person must sign in with their password and link from their profile). `POST /profile/social/{provider}` `{"access_token"}` links to the signed-in account; `DELETE /profile/social/{provider}` unlinks (refused if it would leave no way to sign in). Provider tokens are never stored. Browsers use `/auth/{provider}/redirect`.

### GET /certificates/{publicId}/pdf (token, holder only, 20/min)
`200 application/pdf` (A4 landscape, QR code to the public verification page) for the holder's own **active** certificate. `404` if not yours, `409` if revoked/superseded/failed integrity. `GET /certificates` now also returns `page_url` and `pdf_url` (null unless active). The PDF is a convenience copy; the QR leads to the server's verification, which is the proof.

### Notifications (token)
`GET /notifications?unread=1&page=&per_page=` returns the pagination envelope plus `"unread_count"`; items `{"id","type","title","body","data","read","created_at"}`. `POST /notifications/{id}/read` (404 if not yours), `POST /notifications/read-all`. Created by the server for certificates, achievements, promotions, moderation and staff announcements. Types: `certificate`, `achievement`, `promotion`, `moderation`, `announcement`.

### Community (token)
Plain text only (markup is stripped; render as text). `GET /community/posts` (topics, paginated, each with `reply_count`), `GET /community/posts/{id}` (`{"post","replies"}`), `POST /community/posts` `{"title" 3-120,"body" 2-2000}` (10/min, verified email), `POST /community/posts/{id}/replies` `{"body"}` (20/min), `DELETE /community/posts/{id}` (own post), `POST /community/posts/{id}/report` `{"reason"}` (`202`; three different reporters auto-hide a post until a moderator reviews it). 50 posts per account per day.

### Cloud saves (token; works without the verifier)
`GET /game/saves` (list, no payloads), `GET /game/saves/{slot}`, `PUT /game/saves/{slot}` `{"payload": "<JSON object as a string, max 256 KB>", "base_version"?, "device_name"?}`, `DELETE /game/saves/{slot}`. Slots match `[a-z0-9_-]{1,24}`, five per account. The server assigns `version` (1, 2, 3...). **Conflict rule:** to overwrite an existing save you must send the `base_version` you last downloaded; if it is not the current one the answer is `409` and the client must download, merge and retry. A save is client state only: it can never change rank, score, balance or certificates.

### Career and missions (token; need the verifier except where noted)
`GET /career` (verifier's career view plus `ladder` [ranks with salary and requirement text] and `history`), `GET /career/salary` (`salary_records`, `promotions`), `POST /career/promote` (10/min; the verifier decides eligibility), `GET /game/missions` (no verifier needed: M01-M06 with this player's server-recorded `passed`, `best_score`, `attempts`), `POST /game/attempts`, `POST /game/attempts/{id}/submit` (schemas in `ARCHIVE-API-ORIGINAL.md`, new paths). Ranks, salary records and mission results are written only from verifier answers.

### Staff area (token + role/permission)
`/admin/*` needs any staff role, then a specific permission. Roles: `admin` (all), `moderator` (`community.moderate`), `content-editor` (`content.manage`), `auditor` (`audit.view`). Permissions: `users.manage`, `content.manage`, `certificates.manage`, `community.moderate`, `audit.view`, `notifications.broadcast`.
`GET /admin/stats`; `GET /admin/users?q=` and `GET /admin/roles` (`users.manage`); `PUT /admin/users/{id}/roles` `{"roles": ["moderator"]}` (cannot remove your own admin role or the last admin); `GET /admin/courses`, `PUT /admin/courses/{key}/published` `{"published": true}` (a course with no lessons cannot be published) (`content.manage`); `GET /admin/certificates?q=`, `POST /admin/certificates/{id}/revoke|reissue` (`certificates.manage`); `GET /admin/audit-log` (**now paginated**; was `{"entries"}`) (`audit.view`); `POST /admin/notifications/broadcast` `{"title","body"}` (5/min); `GET /admin/community/reports`, `POST /admin/community/reports/{id}/resolve` `{"outcome":"actioned|dismissed"}`, `PUT /admin/community/posts/{id}/status` `{"status":"visible|hidden","reason"?}` (`community.moderate`). Every action is audit-logged. The first administrator is created on the server with `php artisan zeroday:make-admin you@example.com`.
