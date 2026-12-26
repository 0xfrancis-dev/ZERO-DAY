# ZERO//DAY website and Laravel backend (Agent 1)

Laravel + Inertia + React + Tailwind CSS + Vite + SQLite. Laravel is the authoritative backend for the website, mobile app and game.

> **The Laravel side has not been executed by its author.** It was written without Composer access (Packagist was blocked in the authoring
> environment). Dependency versions in `composer.json` and every PHP feature test are therefore **unverified** until you run the steps below.
> See `STATUS.md` for exactly what has and has not been checked.

## Requirements
PHP 8.2+ (8.3 also fine) with `sodium`, `pdo_sqlite`, `sqlite3`, `mbstring`, `openssl`, `fileinfo`, `curl`, `zip`; Composer; Node.js LTS + npm. No Docker, WSL or database server.
On Windows keep the project in a short plain path such as `C:\dev\zeroday` (not Downloads/OneDrive, no spaces or brackets), and enable the extensions above in `php.ini` (`php -m` to check).

## Setup (PowerShell, from this `website` folder)
```powershell
composer install
Copy-Item .env.example .env
php artisan key:generate
New-Item -ItemType File -Force database/database.sqlite
php artisan zeroday:keys          # prints two lines: paste them into .env (never commit them)
php artisan migrate --seed     # seeds the two draft programmes and the achievements
npm ci
```
If `composer install` reports that a constraint cannot be resolved (for example `inertiajs/inertia-laravel` for your Laravel version), tell the owner/agent the exact message; do not force-ignore advisories.

## Run
```powershell
php artisan serve        # terminal 1: http://localhost:8000
npm run dev              # terminal 2: Vite dev server
```
One major process at a time is fine on 4 GB RAM; `npm run build` replaces `npm run dev` for a production asset build.

## Test
```powershell
php tests/Domain/run.php   # dependency-free domain and content tests (no Composer needed)
php artisan test           # Laravel feature tests (need composer install)
npm run build              # production frontend build
```
The .NET verifier round-trip test is skipped unless `ZERODAY_VERIFIER_DLL` points to a built verifier.

## First administrator, social sign-in, game
`php artisan zeroday:make-admin you@example.com` (after registering that account). Social sign-in stays off until `GOOGLE_*`/`FACEBOOK_*` values are set in `.env`. The game and career endpoints need the .NET verifier: see `docs/GAME-INTEGRATION.md`.

## Content and review
Lesson text and questions live in `database/seeders/Content/`. They are **drafts** until a qualified person reviews them; the site shows a notice until `ZERODAY_CONTENT_REVIEWED=true` in `.env`. Re-running `php artisan db:seed` is safe: it updates content in place and never touches users, progress, attempts or certificates.
Academy switches in `.env`: `ZERODAY_REQUIRE_LESSONS` (default true: lessons before the final assessment) and `ZERODAY_SEQUENTIAL_LESSONS` (default false).
Password-reset emails are written to `storage/logs/laravel.log` while `MAIL_MAILER=log`; configure real SMTP before going public.

## Windows / XAMPP setup notes
- XAMPP ships PHP with `sodium` switched off. Open the `php.ini` that `php --ini` prints, remove the `;` before `extension=sodium` (also check `extension=pdo_sqlite`, `extension=sqlite3`, `extension=mbstring`, `extension=openssl`, `extension=fileinfo`, `extension=zip`), save, then confirm with `php -m | findstr sodium`. Sodium signs the certificates, so it is required (do not bypass it with `--ignore-platform-req`).
- Run the setup commands one at a time and stop at the first error: if `composer install` fails, nothing after it can work (every later `php artisan` error is just the missing `vendor` folder).

## Layout
- `app/Domain` framework-free code (certificate signing, public IDs, assessment scoring, verifier client).
- `app/Services`, `app/Http/Controllers/Api/V1`, `app/Models`, `database/`, `routes/api.php` the API.
- `routes/game.php` game/career routes (on by default; need the .NET verifier, 503 if absent).
- `resources/js` React + Inertia pages (`Pages/Home.jsx`), `resources/css/app.css` design tokens.
- `docs/ROUTE-MAPPING.md` archive-to-contract route map, gaps and proposals. `docs/ARCHIVE-API-ORIGINAL.md` the original archive API notes.

## Security notes
Secrets live only in `.env` (git-ignored). `ZERODAY_CERT_SECRET_KEY` stays on the issuing server. Certificates are platform-issued learning credentials,
not government-recognised or externally accredited. Sample assessment questions are placeholders and must be replaced with reviewed content.
