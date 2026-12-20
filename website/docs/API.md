# ZERO//DAY API v1 reference (current implementation)

**Status:** documents what the code defines. It has **not been run end to end** by the author; the feature tests that cover it were written but not executed in the authoring environment. All data in examples is fictional.
Paths are relative to `/api/v1`. Route groups follow `shared/SHARED-CONTRACT.md`; see `ROUTE-MAPPING.md` for gaps.

## Conventions
- JSON in and out. Send `Accept: application/json`; `/api/*` answers JSON regardless.
- **Auth for native clients:** `Authorization: Bearer <token>` (Laravel Sanctum personal access token from `auth/login` or `auth/register`). Browsers use the website's session + CSRF routes instead (`/login`, `/register`, `/logout`; not part of this API).
- Token lifetime: set `SANCTUM_EXPIRATION` (minutes). An expired or revoked token returns `401`; the client must sign in again.
- **Error shape:** `{"message": "...", "errors": {"field": ["..."]}}` (`errors` only for validation). Statuses: `401` not signed in, `403` not allowed, `404` not found, `422` validation or rule violation, `429` rate limited (retry after the `Retry-After` header), `5xx` server fault (retry later; safe to retry only idempotent calls).
- Timestamps: ISO-8601 UTC. Certificate `issued_at` is a date (`YYYY-MM-DD`).
- IDs: certificates use opaque public IDs like `ZD-7K2M-Q9XH-4TBD-R8WN`. Courses and assessments use string `key`s. Database ids are never exposed for certificates. No pagination exists yet (lists are small); it will be added before lists grow, with notice.
- Clients can never send scores, ranks, certificate status or promotion data; any such field is ignored.

## Endpoints
| Method and path | Auth | Rate limit | Idempotent |
|---|---|---|---|
| `POST /auth/register` | none | 5/min | no |
| `POST /auth/login` | none | 10/min | no (creates a new token each call) |
| `POST /auth/logout` | token | none | yes (revokes current token) |
| `GET /auth/me`, `GET /profile` | token | none | yes |
| `PATCH /profile` | token | 20/min | yes |
| `GET /courses` | token | none | yes |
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

## Disabled by default: game/career
`GET /career`, `POST /career/promote`, `POST /game/attempts`, `POST /game/attempts/{id}/submit` exist only when `ZERODAY_GAME_API_ENABLED=true` and need the deferred .NET verifier. Their schemas are in `ARCHIVE-API-ORIGINAL.md` (use the new paths). Do not integrate yet.
