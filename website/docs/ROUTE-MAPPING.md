# Route mapping: archive → `shared/SHARED-CONTRACT.md` route groups

Owner-approved on 2026-12-20: map the archive's routes onto the contract's route groups. **The shared contract has not been modified.**
All paths below are under `/api/v1`. Schemas, errors, rate limits and examples: `docs/API.md`.

| Archive path | New path | Contract group | Notes |
|---|---|---|---|
| `POST /auth/register` | `POST /auth/register` | `/auth` | unchanged |
| `POST /auth/login` | `POST /auth/login` | `/auth` | unchanged |
| `POST /auth/logout` | `POST /auth/logout` | `/auth` | unchanged |
| `GET /me` | `GET /profile` (and `GET /auth/me`) | `/profile`, `/auth` | `/me` removed; same response |
| (new) | `PATCH /profile` | `/profile` | optional profile fields (bio, country, visibility); Stage 2-3 |
| `GET /academy/courses` | `GET /courses` | `/courses` | `/academy` group reserved for lessons/progress (Stage 3) |
| `GET /academy/assessments/{key}` | `GET /assessments/{key}` | `/assessments` | |
| `POST /academy/assessments/{key}/submit` | `POST /assessments/{key}/submit` | `/assessments` | |
| `GET /certificates` | `GET /certificates` | `/certificates` | `verify_url` now points to the new verify path |
| `GET /verify/{publicId}` (public) | `GET /certificates/verify/{publicId}` (public) | `/certificates` | |
| `GET /game/career` | `GET /career` | `/career` | **isolated**, see below |
| `POST /game/promote` | `POST /career/promote` | `/career` | **isolated** |
| `POST /game/attempts` | `POST /game/attempts` | `/game` | **isolated** |
| `POST /game/attempts/{id}/submit` | `POST /game/attempts/{id}/submit` | `/game` | **isolated** |

## Isolated game routes (owner decision)
`routes/game.php` is loaded **only** when `ZERODAY_GAME_API_ENABLED=true` (default `false`). It depends on the .NET verifier, whose integration is deferred; the verifier is preserved, not replaced.
With the flag off these endpoints return 404, and nothing else in the application depends on them. The feature tests set the flag on in `phpunit.xml`.

## Mismatches and gaps (proposals; need owner approval before any contract change)
1. **Admin routes** (`/admin/certificates/{id}/revoke`, `/admin/certificates/{id}/reissue`, `/admin/audit-log`) have no route group in the contract. Proposal: add `/api/v1/admin`.
2. **Contract groups with no implementation yet:** `/academy` (lessons, progress), `/portfolio`, `/notifications`, `/community`. Planned for later stages.
3. **Contract entities with no tables yet:** `user_profiles`, `roles`, `permissions`, `course_modules`, `lessons`, `enrollments`, `lesson_progress`, `game_saves`, `game_missions`, `story_decisions`, `achievements`, `career_ranks`, `promotion_requirements`, `promotion_history`, `salary_records`, `certificate_verifications`, `portfolio_projects`, `user_skills`, `notifications`, `community_*`. Exact columns need owner-approved schema design. The archive has `game_profiles` and `game_attempts` (not named in the contract).
4. **Admin flag:** the archive uses `users.is_admin`; the contract lists `roles`/`permissions`. Interim only.
5. **Error shape:** the contract proposes `{message, errors}`. Laravel validation errors already match; rule violations return `{message}`. Full conformance will be checked in Stage 2.
6. **Pagination and rate-limit documentation** are required by the contract and are not yet written.
7. **Mission IDs** in the engine are `M01`..`M06`; the contract says "stable opaque IDs". Needs a decision when game integration starts.
8. **Auth for browsers:** now implemented with session + CSRF (`/login`, `/register`, `/logout`, `/dashboard`). These web routes are not in the contract's API route groups (they are website pages).
9. **`user_profiles`:** see `PROPOSAL-user-profiles.md`.
