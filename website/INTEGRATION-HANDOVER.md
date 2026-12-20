# Integration handover: Agent 1 → Agents 2 and 3
**Read first:** the backend is not yet running anywhere. Nothing here is a tested, available service. Do not build against it as if live.

## What you can rely on
- Base path `/api/v1`, JSON, Sanctum bearer tokens for native clients (`Authorization: Bearer <token>`), UTC ISO-8601 timestamps.
- Paths follow `shared/SHARED-CONTRACT.md` groups; see `website/docs/ROUTE-MAPPING.md` for the exact current routes. Exact request/response schemas for existing endpoints are in `website/docs/ARCHIVE-API-ORIGINAL.md` (paths there are the OLD ones; use the mapping table).
- Errors: validation `422 {message, errors}`, rule violations `422 {message}`, `401`, `403`, `404`, `429`.
- Clients never send scores, ranks or certificates. Laravel computes them.

## Agent 2 (mobile)
Available once Stage 1 is installed: `POST /auth/register`, `POST /auth/login`, `POST /auth/logout`, `GET /profile`, `GET /courses`, `GET /assessments/{key}`, `POST /assessments/{key}/submit`, `GET /certificates`, public `GET /certificates/verify/{publicId}`.
Not available yet: lessons/progress, portfolio, notifications, offline sync endpoints, token expiry settings (set `SANCTUM_EXPIRATION`).
Use your development PC's LAN address as the API base URL, not `localhost`.

## Agent 3 (game)
The game/career endpoints (`GET /career`, `POST /career/promote`, `POST /game/attempts`, `POST /game/attempts/{id}/submit`) are **disabled by default** (404) and their .NET verifier integration is deferred by owner decision. The old paths `/game/career` and `/game/promote` in `BackendClient.cs` must change to `/career` and `/career/promote` when this stage opens. Do not rely on them yet. Cloud-save endpoints do not exist.

## Test accounts
None seeded. Register through `POST /auth/register` with fictional data. Sample assessment `cybersecurity-foundations-final` is placeholder content.

## Known limitations
See `website/STATUS.md`. Contract gaps and change proposals are listed in `website/docs/ROUTE-MAPPING.md` and await owner approval.
