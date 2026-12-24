# Website / backend status (Agent 1)
Branch `website`. Updated 2026-12-24. Legend: **checked** = verified in the authoring environment; **written** = code exists but has NOT been executed there.

## What was actually run (authoring environment)
| Check | Command | Result |
|---|---|---|
| PHP syntax, all PHP files | `php -l` on app, routes, bootstrap, database, tests | no errors |
| Framework-free domain tests | `php tests/Domain/run.php` (PHP 8.3) | **63 passed, 0 failed, 1 skipped** (the .NET round trip: no `dotnet` here) |
| Seed content structure | inside the domain tests: both programmes, 56 lessons, every question validated, perfect answers score 100, blank scores 0 | passed |
| Markdown renderer | rendered all 47 lesson bodies server-side; HTML in content stays escaped | passed |
| Frontend build | `npm run build` | passed |

## NOT run by the author
`composer install`, `php artisan migrate`, `php artisan test` (all Laravel feature tests), browser or visual checks, end-to-end flows, the C# engine tests. Packagist was blocked in the authoring environment for the whole project. The owner reported a green local build on 2026-12-20, before Stages 3 and later; **please run `php artisan migrate:fresh --seed` and `php artisan test` again and report failures.**

## Implemented (written; see "run" above for what was verified)
- **Identity:** website session + CSRF sign-in and registration; Sanctum tokens for the app and game; password recovery (web and API; reset revokes all tokens); profile (name, optional bio, country, visibility); public portfolio with opaque address, shown only when the owner sets it public.
- **Academy:** modules, lessons, enrolments, progress; server-decided completion; knowledge checks complete only on a recorded pass; final assessment gated behind required lessons; certificates only from a passing final; website pages for programmes, lessons, quizzes, certificates and public verification.
- **Achievements:** seven server-awarded achievements, evaluated after lesson, course and assessment events. No client can award one.
- **Content:** DRAFT lessons and questions for Cybersecurity Foundations and Linux and Command Line (28 lessons each, module checks, 20-question finals). Shown with a "draft content" notice until `ZERODAY_CONTENT_REVIEWED=true`. **A qualified person must review before this is presented as reliable teaching or certification content.**
- **Docs:** `README.md`, `docs/API.md` (all current endpoints), `docs/ROUTE-MAPPING.md`, `INTEGRATION-HANDOVER.md`, schema and content proposals.

## Partial
Admin is a boolean flag with three API actions and no website UI. Certificates are shown as text (no PDF or QR). Six further planned programmes are catalogued as unpublished placeholders. Email addresses are not verified at registration.

## Missing
Email verification; social login (Google, Facebook); certificate PDF and QR; admin and content-management UI; notifications; community; cloud saves and `game_missions`; roles and permissions tables; `career_ranks` and promotion tables (these depend on the game); pagination; question randomisation; automated browser tests; a security review.

## Blocked or deferred by owner decision
.NET verifier integration and the game and career routes (`ZERODAY_GAME_API_ENABLED`, off by default). Packagist access for installing Laravel here.
