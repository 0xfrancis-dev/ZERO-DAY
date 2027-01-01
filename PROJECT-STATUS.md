# ZERO//DAY — PROJECT STATUS
**Updated 2027-01-01 on branch `integration`** (website + mobile-app + game merged, no conflicts). Supersedes the 2026-12-20 audit snapshot. Only checks marked "run" were actually executed. Everything else is unverified.

## Website / Laravel backend (Agent 1)  — code complete, Laravel suite NOT run by me
**Present:** Academy (programmes, lessons, quizzes, assessments), certificates with PDF + QR and public verification, achievements, public portfolio, community with moderation, notifications, cloud saves (versioned, 409 on conflict), career/mission/promotion/salary records, roles and permissions, admin UI, password reset, email verification, Google/Facebook login, Sanctum API for apps, game routes (`routes/game.php`, need the .NET verifier), encrypted **Integrations settings in the database** (Google/Facebook keys, SMTP, download links; `docs/KEYS-GUIDE.md`), cinematic public site (Home, Game, Download, Academy, Verify), installable web app (manifest, service worker, offline page), Netlify proxy config and `docs/DEPLOYMENT.md`.
**Run:** `php tests/Domain/run.php` → 105 passed, 0 failed, 1 skipped (.NET round trip). `php -l` on all PHP. `npm run build`. Certificate PDF passes `qpdf --check`; its QR decoded from the rendered page. Home, Game and Download pages screenshotted at 1440 and 390 px: no horizontal scroll, no console errors.
**NOT run by me:** `composer install`, `php artisan migrate`, `php artisan test` (Packagist is unreachable in my sandbox; the owner ran install and migrate locally with a green build), feature tests for the new settings endpoints (none written yet), real OAuth, real email, the PHP-to-.NET round trip.
**Needs the owner:** keys (see `docs/KEYS-GUIDE.md`), a PHP host (Netlify cannot run PHP), first admin via `php artisan zeroday:make-admin`.

## Mobile app (Agent 2)  — code complete, never run on a device
Expo / React Native, 84 files. Run: `npm run check` (type-check clean after Agent 1 fixed 21 type errors) and 54/54 tests. No APK has been built, no device test. Build steps in `mobile-app/BACKEND-RUN-GUIDE.md` and `docs/KEYS-GUIDE.md`. iPhone: web app only (no Apple developer account).

## Game (Agent 3)  — engine verified, Unity never opened
Run (per `game/STATUS.md`, Agent 3): engine tests 110/0. Run by Agent 1: `game/tools/check-sync.sh` OK. **No Unity compile, no scene seen on screen, no player build.** Music, voices, models are code-generated stand-ins. The game says social sign-in and cloud save are disabled because the server lacked those routes; the website now provides social login (web redirect flow), cloud saves and game routes, so the game side needs to be reconciled and switched on by Agent 3 or the owner (`game/docs/PROPOSED-*.md`).
**Download:** Windows ZIP only, and only after someone builds it in Unity 2021.3 LTS.

## Shared integration
Laravel is authoritative for identity, learning, certificates, achievements, career and cloud saves. The .NET verifier is authoritative for score, rank and promotion. End-to-end (app or game against a running server) has NOT been tested.

## Known gaps, in priority order
1. Run `php artisan test` locally and fix anything it finds.
2. Build the Android APK (EAS) and the Windows game; publish as GitHub Releases; paste links in Admin > Integrations.
3. Enter Google, Facebook and SMTP keys; test register, verify and social login on the deployed address.
4. Unity first-open fixes and a visual pass (Agent 3).
5. Qualified review of lesson content before the "reviewed" banner is removed.

## Definition of done
A feature is DONE only when its implementation exists, configuration is documented, relevant automated/manual tests pass, and evidence is recorded. Mark items PARTIAL when code exists but integration or testing is incomplete. Mark NOT STARTED when no implementation is present. Update this file with commit references and actual test commands/results after each milestone.
