# Integration handover: mobile app (Agent 2) to Agents 1 and 3

Branch `mobile-app`, folder `/mobile-app`. Nothing outside it was changed.

## Source archive audit

`zeroday-engine.zip` (the repo root file is named `zeroday-engine.zip`, not `(5)`) was extracted to a temporary folder only and left intact.
It contains the C# engine, a .NET verifier, Unity scripts and **partial Laravel code** (`backend/laravel`: routes, controllers, models,
migrations, services, `API.md`). It contains **no mobile code**. Reused: the endpoint list, request/response shapes and validation rules from
`backend/laravel/API.md`, `routes/api.php` and the controllers/`AssessmentScorer`. New: the entire Expo app. Nothing was copied from the archive into the repository.

## Contract conflict (needs owner decision)

See `RECONCILIATION-TABLE.md` for the full table (existing contract route, archive route, recommended authoritative route, impact on Agents 1 and 3). Summary below.

`shared/API_CONTRACT.md` lists no endpoints. `shared/SHARED-CONTRACT.md` lists route *groups* (`/api/v1/profile`, `/api/v1/courses`, ...) that
do not match the archive's actual routes (`/api/v1/me`, `/api/v1/academy/courses`, ...). The mobile app follows the **archive routes** because they are the only
concrete, implemented definition. If Agent 1 publishes different paths, only `src/api/services.ts` (`endpoints`) and `src/api/types.ts` change.
These endpoints need to be published in `shared/API_CONTRACT.md` by the owner/Agent 1.

## Endpoints consumed (all `/api/v1`, matching `website/docs/API.md`)

Public: `auth/register`, `auth/login`, `auth/forgot-password`, `certificates/verify/{publicId}`, `portfolio/{slug}`.
Bearer: `auth/logout`, `auth/email/resend`, `profile` (GET, PATCH), `profile/achievements`, `courses`, `courses/{key}`, `academy/progress`,
`academy/courses/{key}/enroll` (POST, DELETE), `academy/lessons/{key}` (+`/complete`), `assessments/{key}` (+`/submit`), `certificates`,
`notifications` (+`/{id}/read`, `/read-all`), `career`, `career/promote`, `game/missions`, `community/posts` (+ thread, replies, report).

Error handling: 401 signs out; 403 on a lesson = not enrolled; 409 = locked lesson; 422 shows the server message; 503 on career = game service down.
POST and PATCH are never auto-retried. The only queued write is lesson completion (idempotent on the server).

## Requests to Agent 1 (backend)

1. Please run `composer install && php artisan migrate:fresh --seed && php artisan test` on a machine with Packagist and send failures (nobody has run the backend yet).
2. A seeder for **development only** with one throwaway verified test user and a few missions/achievements would speed up phone testing. No real data.
3. The app cannot do social sign-in yet. It needs the provider token on the device (Google/Facebook native SDK or Expo AuthSession) and keys in `.env`; tell the owner which redirect URIs/bundle ids to register.
4. Distribution (no Apple/Google developer accounts): the website "Download" button for the app can serve an **Android APK** built with `eas build --profile preview` (or a local build). iOS cannot be installed from a web link without an Apple developer account; offer Expo Go instructions or TestFlight later. Link the APK from the website once the owner has built it.
5. Netlify only hosts static files; the Laravel API needs a PHP host (any VPS or PHP platform). The app's `EXPO_PUBLIC_API_BASE_URL` must point to that host over `https://` for release builds.
6. Optional later: endpoints for the certificate PDF with a short-lived link so the app can open it, and push notifications.

## Notes for Agent 3 (game)

- Renamed routes: use `GET /career` and `POST /career/promote` (not `/game/career`, `/game/promote`). Mission results: `GET /game/missions`.
- The game and the app share one account and one server-held career; neither client computes ranks.

## Device test results

None reported yet for the realigned build. The owner saw the earlier build running in Expo Go (sign-in screen looked correct).
