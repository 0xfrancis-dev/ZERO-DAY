# ZERO//DAY — INTEGRATION GUIDE

## Important status note
This guide defines the intended development setup and integration contract. It does not claim that every component currently builds. The audited source archive contains a substantial C# engine, partial Laravel components and a .NET verifier; the complete React website and React Native app were not present in that audit. Reconcile commands with the exact checked-out project and pinned package versions before treating setup as verified.

## Repository layout
- `website/`: Laravel + React + Inertia + Tailwind + Vite.
- `mobile-app/`: Expo React Native + TypeScript.
- `game/`: Unity project and game integration.
- `shared/`: locked cross-platform contracts.
- `docs/`: vision, status, agent instructions and operational documentation.
- Canonical engine source from the audited archive: `src/ZeroDay.Engine`; preserve this source and document any deliberate relocation before moving it.

## Windows prerequisites
Install only what the active phase needs:
- Git.
- PHP version required by the selected Laravel release, plus Composer.
- Node.js LTS version compatible with the selected Vite/React/Expo dependency versions, plus npm.
- Unity Hub and the Unity Editor version recorded by the game project.
- .NET SDK 8 for the audited verifier/engine projects.
- Android physical device and Expo Go or a development build for mobile testing.

Do not guess versions. First inspect `composer.json`, `package.json`, Unity `ProjectVersion.txt`, and .NET project target frameworks. Record exact versions in the relevant product README and lockfiles. No Node version or dependency set is certified by this guide until those manifests are present and tested.

## Website setup (once Laravel project is in /website)
From PowerShell:
```powershell
cd website
composer install
Copy-Item .env.example .env
php artisan key:generate
# Configure DB_CONNECTION=sqlite and DB_DATABASE to the absolute path of database/database.sqlite
New-Item -ItemType File -Force database/database.sqlite
php artisan migrate --seed
npm ci
npm run dev
```
Run the Laravel server in a separate terminal with `php artisan serve`. Use `npm run build` for a production asset build. These commands are a target workflow; verify available scripts, migrations, seeders and environment keys in the actual project before execution.

## Mobile setup (once Expo project is in /mobile-app)
```powershell
cd mobile-app
npm ci
npx expo start
```
Use the Expo Go app or a project-compatible development build on a physical device. Configure the API base URL to a reachable development host; `localhost` on a phone refers to the phone, not the PC. Record platform-specific network setup in `mobile-app/README.md`.

## Game setup
Open the Unity project in the exact editor version declared in `ProjectSettings/ProjectVersion.txt`. Restore/build the .NET verifier separately using the target framework recorded in its project file. For the audited verifier, inspect `backend/verifier/ZeroDay.Verifier` and canonical engine source before changing project references. Do not assume the full game can be built from the GitHub scaffold until the Unity assets and project settings are committed.

## Environment configuration
Never commit real secrets. Provide safe placeholders in `.env.example` and equivalent mobile/game configuration templates. Expected categories:
- Laravel app name, environment, URL, key.
- SQLite connection and database path.
- Session/cookie settings and trusted origins.
- Sanctum stateful domains / API settings as applicable.
- Google and Facebook OAuth client IDs/secrets only when configured.
- Mail transport settings for verification and recovery.
- Mobile API base URL and public client configuration only.
- Game API base URL and non-secret client identifiers only.
Keep private OAuth secrets, signing keys, production credentials and service-role keys server-side.

## Shared authentication and API flow
1. User registers/signs in through Laravel.
2. Laravel validates credentials and issues the configured secure web session or mobile/game API token flow.
3. Web uses Laravel session/CSRF protections; native clients use the documented token flow (e.g. Sanctum personal access tokens only if explicitly selected and securely implemented).
4. Every protected request is authenticated and authorised server-side.
5. Laravel owns learning progress, assessment scoring, certificates, mission records and promotion decisions.
6. Game/mobile clients submit evidence or activity; server validates and returns authoritative state.
7. Clients refresh state and handle expired credentials, offline mode, retries and conflict responses.

## Database and synchronisation
SQLite is the initial Laravel database. Use migrations, foreign keys, indexes, transactions and backups. Do not let Unity or the mobile app connect directly to the SQLite file. They communicate with Laravel over HTTPS/JSON. Use stable IDs, UTC ISO-8601 timestamps, idempotency for retryable writes, versioned saves and explicit conflict resolution.

## Verification checklist
- Inspect actual manifests and pin compatible versions.
- Install dependencies from lockfiles.
- Run Laravel migrations and tests.
- Run website production build.
- Run mobile typecheck/tests and launch on a physical device.
- Open Unity in the pinned editor; build and run the target platform.
- Run .NET engine/verifier tests.
- Test same-account sign-in and server-authoritative course/certificate/progression flows.
- Record exact commands, environment and pass/fail output in PROJECT-STATUS.md.
