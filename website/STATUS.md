# Website / backend status (Agent 1)
Branch `website`. Updated 2026-12-20. Legend: DONE = implemented and verified here; WRITTEN = code exists, not executed here; MISSING; BLOCKED.

## Verified in the authoring environment (exact commands)
| Check | Command | Result |
|---|---|---|
| PHP syntax, all PHP files | `php -l` on every file under app, routes, bootstrap, config, database, tests, public | no errors |
| Framework-free domain tests | `php tests/Domain/run.php` (PHP 8.3.6) | 36 passed, 0 failed, 1 skipped (.NET round trip: no `dotnet` here) |
| Frontend production build | `npm run build` (Vite 8, React 19, Tailwind 4, Inertia client 2.x) | built OK, ~146 kB gzip JS, 3.6 kB gzip CSS |

## NOT run
`composer install`, `php artisan migrate`, `php artisan test` (all Laravel feature tests), the C# engine tests, any browser/visual check, any end-to-end test.
Reason: Packagist was blocked in the authoring environment and Bash package installs were restricted.

## Stage 3 preparation (2026-12-20)
- WRITTEN, not executed: approved `user_profiles` (migration, `UserProfile`, `ProfileService`, shared `UpdateProfileRequest`, `PATCH /api/v1/profile` fields, website `/profile` page, tests). `npm run build` and `php -l` pass.
- PROPOSED, awaiting approval, **not implemented**: `docs/PROPOSAL-academy-schema.md` (`course_modules`, `lessons`, `enrollments`, `lesson_progress`).
- DRAFT: `docs/CONTENT-OUTLINES-intro-programmes.md` (outlines only; no lesson text or questions).

## Stage 2 (identity and API conventions)
- WRITTEN, not executed: browser session + CSRF auth (`/login`, `/register`, `/logout`), dashboard page, `PATCH /profile` (name only), JSON-always error rendering for `/api/*`, feature tests `WebAuthTest` and `ProfileApiTest`.
- DONE (built): React pages Login, Register, Dashboard, shared layout; `npm run build` passes.
- DONE: full API reference `docs/API.md`; `docs/PROPOSAL-user-profiles.md` awaiting approval.
- Owner reported the local build green on 2026-12-20; the author has not seen the output, so the Laravel checks above remain unverified by the author.

## Stage 1 (foundation)
- WRITTEN: hand-built Laravel skeleton (`composer.json`, `artisan`, `bootstrap`, routes, `User` model/factory, base + Sanctum migrations, `.env.example`, `phpunit.xml`). Dependency constraints are **unresolved guesses** until `composer install` succeeds.
- WRITTEN (adapted from archive): auth (Sanctum tokens), courses, assessments, certificates (Ed25519, revoke/reissue, public verify), audit log, admin actions, migrations (dates renamed from 2031 to 2026-12-20), sample seeder, feature tests (paths updated).
- WRITTEN: routes mapped to contract groups (`docs/ROUTE-MAPPING.md`); game/career routes isolated behind `ZERODAY_GAME_API_ENABLED` (default off).
- DONE: React/Inertia/Tailwind/Vite build; landing page (`Home`) and a public certificate-verify widget calling the real API (widget untested against a running Laravel).

## Partial
Sample assessment content is placeholder. `admin` is a boolean flag, not roles/permissions.

## Missing
Email verification, password recovery, social login; `user_profiles` storage (proposal pending); Academy lessons/progress; certificate PDF/QR; dashboard, profile and admin UI; achievements; career/promotion tables; portfolio; notifications; community; cloud saves; full endpoint documentation; pagination; security review.

## Blocked / awaiting owner
Packagist access in the authoring environment (owner will run `composer install` locally). Contract changes listed in `docs/ROUTE-MAPPING.md`. .NET verifier integration (deferred by owner).
