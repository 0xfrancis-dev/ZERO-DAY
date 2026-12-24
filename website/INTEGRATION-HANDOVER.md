# Integration handover: Agent 1 → Agents 2 and 3
**Read first:** the backend is not yet running anywhere. Nothing here is a tested, available service. Do not build against it as if live.

## What you can rely on
- Base path `/api/v1`, JSON, Sanctum bearer tokens for native clients (`Authorization: Bearer <token>`), UTC ISO-8601 timestamps.
- Paths follow `shared/SHARED-CONTRACT.md` groups; see `website/docs/ROUTE-MAPPING.md` for the exact current routes. Full request/response schemas, errors, rate limits and idempotency: `website/docs/API.md`.
- Errors: validation `422 {message, errors}`, rule violations `422 {message}`, `401`, `403`, `404`, `429`.
- Clients never send scores, ranks or certificates. Laravel computes them.

## Agent 2 (mobile)
Available once the backend is installed and seeded (`php artisan migrate --seed`): `POST /auth/register`, `POST /auth/login`, `POST /auth/logout`, `GET /profile`, `PATCH /profile` (name only), `GET /courses`, `GET /assessments/{key}`, `POST /assessments/{key}/submit`, `GET /certificates`, public `GET /certificates/verify/{publicId}`.
Also available: `GET /courses/{key}`, `POST/DELETE /academy/courses/{key}/enroll`, `GET /academy/lessons/{key}` (Markdown body; render as text, never raw HTML), `POST /academy/lessons/{key}/complete` (safe to replay offline: idempotent, server time is used), `GET /academy/progress`, `GET /profile/achievements`, public `GET /portfolio/{slug}`, `POST /auth/forgot-password`, `POST /auth/reset-password`. Complete schemas: `docs/API.md`.
Not available yet: notifications, community, offline sync endpoints, certificate PDF/QR. Set `SANCTUM_EXPIRATION`; after a password reset all tokens are revoked, so handle `401` by signing in again.
Use your development PC's LAN address as the API base URL, not `localhost`.

## Agent 3 (game)
The game/career endpoints (`GET /career`, `POST /career/promote`, `POST /game/attempts`, `POST /game/attempts/{id}/submit`) are **disabled by default** (404) and their .NET verifier integration is deferred by owner decision. The old paths `/game/career` and `/game/promote` in `BackendClient.cs` must change to `/career` and `/career/promote` when this stage opens. Do not rely on them yet. Cloud-save endpoints do not exist.

## Test accounts
None seeded. Register through `POST /auth/register` with fictional data. Sample assessment `cybersecurity-foundations-final` is placeholder content.

## Known limitations
See `website/STATUS.md`. Contract gaps and change proposals are listed in `website/docs/ROUTE-MAPPING.md` and await owner approval.


## Rules clients must not duplicate
Progress percentages, "unlocked" flags, achievements and course completion all come from the server; display them, do not recompute them. Quizzes: send answers, show only the score and verdict you receive (the server never returns which answers were right).
