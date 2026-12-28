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


## Stage 4 additions for the app and the game
- **Verified email** is returned as `user.email_verified`; final assessments, community posting and public portfolios need it. `POST /auth/email/resend`.
- **Social sign-in:** `GET /auth/social/providers`, then `POST /auth/social/{provider}` with the provider's access token. Show provider buttons only for providers listed.
- **Certificate PDF:** `GET /certificates/{id}/pdf` (bearer token) returns a file; `GET /certificates` gives `pdf_url` and `page_url`.
- **Notifications:** poll `GET /notifications?unread=1` (returns `unread_count`); mark with `POST /notifications/{id}/read`.
- **Community:** plain text only. Render with a text view, never HTML.
- **Cloud saves (game):** on load `GET /game/saves/main`; on save `PUT` with the `base_version` you downloaded. On `409`: download, merge, retry. Never put rank, score, money or certificates in a save expecting the server to honour them.
- **Career (game):** use `GET /career`, `POST /career/promote`, attempts as in `docs/GAME-INTEGRATION.md`. Treat `503` as "try again later", not as a failed mission. `GET /game/missions` works even when the verifier is down.
- **Pagination:** envelope `{data, meta}`; request `?page=`.
