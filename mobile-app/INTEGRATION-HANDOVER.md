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

## Endpoints consumed (all `/api/v1`)

| Method and path | Auth | Request | Response used | Mobile failure behaviour |
|---|---|---|---|---|
| `POST /auth/register` | none | `name,email,password,password_confirmation,device_name` | `{token,user:{name,email,is_admin}}` | 422 field errors shown under fields; 429 message; never retried |
| `POST /auth/login` | none | `email,password,device_name` | same | generic 422 shown on email field |
| `POST /auth/logout` | Bearer | none | `{message}` | best effort; local sign-out always happens |
| `GET /me` | Bearer | none | `{user, certificates:[programme keys]}` | cached for offline identity |
| `GET /academy/courses` | Bearer | none | `{courses:[{id,key,title,description,difficulty,skills,assessments[]}]}` | cached; stale banner offline |
| `GET /academy/assessments/{key}` | Bearer | none | `{key,title,pass_percent,max_attempts,questions[]}` | not cached |
| `POST /academy/assessments/{key}/submit` | Bearer | `{answers:{"<question id>": value}}` | `{score_percent,passed,pass_percent,attempts_used,attempts_allowed,certificate}` | 422 message (cooldown/attempt limit) shown; **no auto-retry** |
| `GET /certificates` | Bearer | none | `{certificates:[{id,programme,skills,issued_at,issuer,version,status,verify_url}],disclaimer}` | cached |
| `GET /verify/{publicId}` | none | none | `{status,valid,certificate?,disclaimer}`; 404 = unknown | 404 shown as "Not found" |
| `GET /game/career` | Bearer | none | `{career,summary,profile}` | cached |
| `POST /game/promote` | Bearer | none | `{message,summary,profile}` | 422 reason shown |

Answer value shapes sent: `single` = option index as string, `multi` = array of index strings, `truefalse` = boolean, `short` = trimmed string.

Authentication: Sanctum personal access token from login/register, sent as `Authorization: Bearer <token>`, stored in SecureStore.
Any authenticated 401 clears the session. Timeout 15 s; GET retried twice on network/timeout/5xx; POST never retried.

The `profile` envelope returned by the game endpoints is **never read, stored or edited** by the mobile app.

## Requests to Agent 1 (backend)

1. Publish the endpoint list above in `shared/API_CONTRACT.md` with the chosen token flow (Sanctum bearer) confirmed for mobile.
2. Lesson endpoints: lesson list/content per course, and lesson-complete progress writes (with an idempotency key), plus a course progress summary. Needed for the Academy and for offline learning.
3. Document the shape of `summary` in `/game/career` and `/game/promote` (rank, salary, requirements met/missing) so the app can show structured career status instead of generic rows.
4. Achievements, portfolio and notifications endpoints (vision lists them for mobile).
5. CORS is not needed for native, but the server must be reachable on the LAN (`--host=0.0.0.0`) for device testing.
6. A seeded non-sensitive test account for device testing.
7. Confirm assessment cooldown (30 s default) and attempt limits are acceptable UX; the app shows the server's message.

## Notes for Agent 3 (game)

The mobile career screen reads `GET /game/career` and requests promotion through `POST /game/promote`. It never submits attempts. Mission results written by the game will appear on mobile once the server records them. Please keep `summary` keys stable and document them.

## Device test results

None yet. The app has not been run in Expo Go (see `STATUS.md`).


## Approved additions the mobile client now calls (backend NOT yet providing them)

Owner approved the proposal on 21 Dec 2026; defaults from `PROPOSED-CONTRACT-ADDITIONS.md` section 10 were used (slug keys, implicit enrolment, server decides assessment lock, achievements as awarded rows, no Idempotency-Key on the existing assessment submit, Sanctum bearer tokens). The shared contracts have NOT been amended.

| Method and route | Used by | Notes |
|---|---|---|
| `GET /academy/courses/{courseKey}` | Course screen | Falls back to the basic course view on 404 |
| `GET /academy/courses/{courseKey}/lessons/{lessonKey}` | Lesson reader | Cached for offline reading |
| `POST /academy/courses/{courseKey}/lessons/{lessonKey}/complete` | Lesson reader, offline queue | Header `Idempotency-Key` (UUIDv4), body `{}`; queued offline; never retried with a new key |
| `GET /academy/progress` | (service defined; no screen yet) | |
| `GET /game/achievements` | Achievements screen | |
| `GET /portfolio`, `PATCH /portfolio/visibility` `{is_public}` | Portfolio screen | Switch changes only after the server confirms |
| `GET /notifications`, `POST /notifications/{id}/read`, `POST /notifications/read-all` | Notifications screen | Cursor paging `?limit=20&cursor=` |

Agent 1 must implement exactly these shapes (see the proposal for examples) or tell the owner what differs. A 404/405/501 is treated as "not available yet".
Idempotency handling the app expects: replay returns the stored response (200); `409` + `Retry-After` while in progress; `422` for key reuse with a different request; the app reuses the same key on every retry and honours `Retry-After` on 409/429.
