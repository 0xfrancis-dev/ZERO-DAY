# ZERO//DAY Mobile (Agent 2)

React Native + Expo (Expo Router) + TypeScript client for Android and iOS. It is a client of the shared Laravel API: it keeps no
competing user database and never awards certificates, ranks, scores or salary on the device.

**Status:** realigned (31 Dec 2026) to the real backend on the `website` branch. Unit tests pass; screens are untested until run on a device. Read `STATUS.md` for exactly what was and was not verified, and `BACKEND-RUN-GUIDE.md` to start the server.

## What is in the app

| Screen | Route | Endpoints used |
|---|---|---|
| Sign in / Create account / Forgot password | `app/(auth)/*` | `POST /auth/login`, `/auth/register`, `/auth/forgot-password` |
| Home dashboard | `app/(tabs)/index` | `GET /profile`, `GET /academy/progress`, `GET /career` |
| Academy catalogue | `app/(tabs)/academy` | `GET /courses` |
| Course (enrol, modules, final assessment) | `app/course/[key]` | `GET /courses/{key}`, `POST/DELETE /academy/courses/{key}/enroll` |
| Lesson reader | `app/lesson/[course]/[lesson]` | `GET /academy/lessons/{key}`, `POST .../complete` (offline queue) |
| Assessment | `app/assessment/[key]` | `GET /assessments/{key}`, `POST .../submit` |
| Certificates | `app/(tabs)/certificates` | `GET /certificates` |
| Public verification | `app/verify` | `GET /certificates/verify/{publicId}` (no auth) |
| Career, ladder, missions | `app/(tabs)/career` | `GET /career`, `POST /career/promote`, `GET /game/missions` |
| Profile (edit, email status) | `app/(tabs)/profile` | `GET/PATCH /profile`, `POST /auth/email/resend`, `POST /auth/logout` |
| Achievements | `app/achievements` | `GET /profile/achievements` |
| Portfolio | `app/portfolio` | `PATCH /profile`, `GET /portfolio/{slug}` |
| Notifications | `app/notifications` | `GET /notifications`, `POST .../read`, `POST /read-all` |
| Community | `app/community/*` | `GET/POST /community/posts`, replies, report |

All paths are under `/api/v1` and are defined once in `src/api/services.ts`. Models are in `src/api/types.ts`.

## Setup (Windows, physical Android phone, no emulator)

Prerequisites: Git, Node.js LTS + npm, the **Expo Go** app on your phone, and the Laravel backend running and reachable from your phone.

```powershell
cd mobile-app
npm install
npx expo install --fix      # aligns react-native and Expo packages to the exact SDK versions
Copy-Item .env.example .env
# edit .env: set EXPO_PUBLIC_API_BASE_URL to your PC's LAN address, e.g. http://192.168.1.20:8000
npx expo start
```

Scan the QR code with Expo Go. Phone and PC must be on the same Wi-Fi.

Notes:
- `localhost` on the phone is the phone itself. Use your PC's LAN IP (`ipconfig`).
- Start Laravel so the phone can reach it: `php artisan serve --host=0.0.0.0 --port=8000`. Allow it through Windows Firewall on private networks.
- Plain `http://` works for local development. Use `https://` for anything beyond that.
- Run one heavy process at a time on a 4 GB machine (Expo, Laravel and Unity together will struggle).
- `npm install` is needed once; `package.json` has not been installed or locked in this repository yet. Commit `package-lock.json` after your first successful install.
- No native module beyond Expo SDK packages is used, so Expo Go is enough. No Android Studio is required.

## Checks

```powershell
npm run typecheck   # tsc --noEmit over the whole app (needs npm install first)
npm test            # unit tests (44): API client, validation, assessment logic, cache
```

`npm test` only needs `tsx` (a dev dependency); the tests import no React Native code.

## Architecture

```
app/                 Expo Router screens (file-based routes)
src/api/             typed models, ApiClient (timeouts, GET-only retry, 401 handling), endpoint services
src/auth/            AuthContext: token in SecureStore, session restore, sign out
src/storage/         SecureStore token + offline read cache (replaced on every successful fetch)
src/hooks/           useResource: fetch -> cache; on network failure show cache flagged "stale"
src/logic/           pure, tested logic (validation, answer payloads, display formatting)
src/components/ui.tsx   shared UI (Screen, Card, Button, Field, state views)
tests/               node:test suites run through tsx
```

Behaviours that matter:
- **Authority:** scores, pass/fail, certificates, ranks and promotions come only from server responses. The app never sends a score, rank or certificate.
- **Token:** Sanctum bearer token stored with `expo-secure-store`. Never in source or `.env`.
- **Expired session:** any authenticated `401` clears the token and cache and returns to sign-in.
- **Offline:** reads fall back to the last cached server copy with a visible "Offline: showing saved data from …" banner. Writes (assessment submit, promotion request, sign-in) are never queued or faked; they show an error and the user presses again.
- **Retries:** GET requests retry twice on network/timeout/5xx. POST is never retried automatically, because the server counts assessment attempts.
- **Assessment papers are not cached**, so attempts stay server-controlled.
- **Sign out** removes the token and all cached data.

## Testing on a phone

iPhone: follow `IPHONE-DEV-GUIDE.md` (Expo Go from Windows, no Mac needed). Android: `TEST-CHECKLIST.md` section A. Test cases: `TEST-CHECKLIST.md` (dev server and throwaway account only). The sign-in and Profile screens have a **Test server connection** button.

## Contract documents (proposals only, shared contracts untouched)

- `RECONCILIATION-TABLE.md`: the 8 mismatches between the shared contracts and the archive's real routes, with a recommended authoritative route and the impact on each agent.
- `PROPOSED-CONTRACT-ADDITIONS.md`: superseded history; Agent 1's implemented API is authoritative.
- `BACKEND-RUN-GUIDE.md`: how to run the Laravel server for phone testing.

## Server support still needed

Lessons, progress, achievements, portfolio and notifications are implemented in the app (owner-approved additions) but the backend does not provide these routes yet. Until it does, those screens show "Not available yet" and the course screen uses the basic view. See `STATUS.md` and `INTEGRATION-HANDOVER.md`.

## Building installable apps (later)

Expo Go is the supported test path. A standalone build uses EAS Build (cloud, Expo account required). `eas.json` is provided: set `EXPO_PUBLIC_API_BASE_URL` in it to your real HTTPS API, then `npx eas build -p android --profile preview` produces an installable APK. This has not been run yet.
