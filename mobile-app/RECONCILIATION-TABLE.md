> **UPDATE (31 Dec 2026).** The owner approved mapping archive routes onto the contract groups, and Agent 1 built that mapping (`website/docs/ROUTE-MAPPING.md`). The mobile app now uses the REAL routes (`/profile`, `/courses`, `/certificates/verify/{id}`, `/career`, `/career/promote`, `/game/missions`, ...). The recommendation below to keep archive routes is overridden by what was built. Remaining action for Agent 3: change the Unity `BackendClient` paths `/game/career` and `/game/promote` to `/career` and `/career/promote`.

# Contract reconciliation table (for owner decision)

**Status: DRAFT FOR REVIEW. Nothing here changes `shared/SHARED-CONTRACT.md` or `shared/API_CONTRACT.md`.** Only the owner can amend them.
Author: Agent 2. Evidence: archive `zeroday-engine.zip` (`backend/laravel/routes/api.php`, controllers, `CertificateService`, Unity `GameSession.cs`).
"Archive" means the audited, partly-implemented Laravel code, not a verified running server.

## Key evidence that drives the recommendations

- The Unity game client already calls the archive routes: `auth/login`, `auth/logout`, `me`, `game/career`, `game/attempts`, `game/attempts/{id}/submit`, `game/promote` (`unity/Assets/Scripts/Game/GameSession.cs`). Renaming them to the contract's names would break the game.
- The archive's Laravel routes, controllers and tests are written against these paths; the mobile app is also built on them.
- Certificate `issued_at` is part of the **signed** certificate payload as a `Y-m-d` string (`CertificateService::signedFields`). Changing its format would invalidate every issued signature.

## The eight mismatches

| # | Topic | Existing contract says | Actual archive route / behaviour | Recommended authoritative | Impact: website (Agent 1) | Impact: game (Agent 3) | Impact: mobile (Agent 2) |
|---|---|---|---|---|---|---|---|
| 1 | Account/profile | Group `/api/v1/profile` | `GET /api/v1/me` returns `{user,certificates}` | **Keep `GET /me`** for identity + active programme keys. Reserve `/profile` for later editable profile fields (display name, headline). Amend contract to list `/me`. | Backend already implements `/me`. Add `/profile` only when profile editing is built. Web session UI is unaffected. | None. Already calls `me`. | None. Uses `/me`. |
| 2 | Courses and assessments | Groups `/api/v1/courses` and `/api/v1/assessments` | `GET /api/v1/academy/courses`; `GET /academy/assessments/{key}`; `POST /academy/assessments/{key}/submit` | **Keep everything under `/academy`.** Drop the standalone `/courses` and `/assessments` groups from the contract (or mark them reserved aliases). | None. Already implemented under `/academy`. | None. The game does not call courses or assessments. | None. Uses `/academy/...`. |
| 3 | Career | Group `/api/v1/career` | `GET /api/v1/game/career`; promotion `POST /game/promote` | **Keep `/game/career` and `/game/promote`.** Career is derived from game engine state, so it belongs in `game`. | Website career page should call `/game/career` (or share the same service class). | None. Already calls `game/career` and `game/promote`. Renaming would break the game. | None. Uses both. |
| 4 | Public verification | No group listed | `GET /api/v1/verify/{publicId}` (public, throttled 60/min) | **Keep `/verify/{publicId}`** and add it to the contract as the single public route. Keep minimal response (no email, no internal id). | Public verify page and QR codes should target this. No change. | None. | None. Uses it signed out. |
| 5 | Identifiers | "Use stable opaque IDs" | Courses/assessments: integer `id` + slug `key` (the `key` is what routes use). Certificates: opaque `public_id`. Game attempts: integer `attempt_id`. | **Amend wording**: externally, identify resources by slug `key` (courses, assessments, lessons) or opaque `public_id` (certificates). Integer IDs stay internal except game `attempt_id`, which is owner-scoped and only valid for its user. | Use `key` / `public_id` in web links and APIs; never expose integer course/user IDs in new endpoints. | None for now. `attempt_id` is already used by the game. | Uses `key` and `public_id`. Course list responses currently include integer `id`s; the app ignores them. |
| 6 | Timestamps | "ISO 8601 timestamps in UTC" | Certificate `issued_at` is date-only `Y-m-d` (signed payload); `revoked_at` is full ISO-8601; others not yet defined. | **Amend contract**: certificate `issued_at` is a UTC calendar date (`Y-m-d`) because it is signed; every other timestamp is full ISO-8601 UTC (`...Z`). Do **not** change the certificate format. | Format dates as dates on certificates. Use full timestamps in new tables/endpoints. | If game reads certificate dates, parse `Y-m-d`. | Already accepts both. |
| 7 | Error shape | "Proposed" `{message, errors}` | Validation (422) returns Laravel `{message, errors}`; rule violations return `{message}`; 401/403/404/429 return Laravel defaults `{message}` | **Adopt as final**: every error has `message`; `errors` (map of string arrays) only on 422. | Keep Laravel default handler; add tests that 4xx always include `message`. | `BackendClient` should read `message` and optional `errors`. | Already reads both. |
| 8 | Auth mechanism | "Native token mechanism must be explicitly selected" | Sanctum personal access tokens (`createToken`), `Authorization: Bearer` | **Confirm Sanctum bearer tokens** as the selected mobile and game mechanism. | Keep web on session/CSRF; token routes are separate. | Already uses bearer tokens. | Already uses; stores in SecureStore. |


## Summary of what the owner would need to amend (when ready)

1. `SHARED-CONTRACT.md` section 2: replace the planned group list with the implemented routes (`/auth`, `/me`, `/academy` (courses, assessments), `/certificates`, `/verify`, `/game` (career, attempts, promote), `/admin`), and keep `/portfolio`, `/notifications`, `/community` as planned.
2. Section 2 wording on identifiers: slug `key` or `public_id`, not "opaque ID" alone.
3. `API_CONTRACT.md`: state certificate `issued_at` is a signed date; adopt the error shape as final; name Sanctum bearer tokens for native clients.
4. `API_CONTRACT.md`: add the endpoint list that already exists (see `INTEGRATION-HANDOVER.md`) with request/response examples.

## Risk if the contract's names were enforced instead

Renaming the routes to the contract's names would require changes in the Laravel routes, the Unity `GameSession.cs`, and the mobile client, and gains nothing. Aligning the **contract** to the implementation is one document change.

## What I did not do
- No edit to `/shared`, `main`, `website` or `game`.
- No change to any route the app calls.
