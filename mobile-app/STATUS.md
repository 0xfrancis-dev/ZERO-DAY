# Mobile status (Agent 2)

Last updated: 21 December 2026 (second session). Branch `mobile-app` (only branch/folder touched: `/mobile-app`).

## 1. Verification evidence

### Verified by Agent 2 (commands actually run in the build sandbox)

| Check | How | Result |
|---|---|---|
| Unit tests | `tsx --test tests/*.test.ts` (tsx 4.23.12, Node 22) | **47 tests, 47 pass, 0 fail** (includes sync queue, idempotency keys, retry table, and regression tests for the lost-update race and malformed verify links) |
| Strict type check: tests + `src/api`, `src/logic`, `src/sync/idempotency.ts`, `src/sync/queue.ts`, `src/storage/cache.ts` | `tsc` 6.0.3 with real `@types/node` 22.20.8 / `@types/react` 19.3.4 | **no errors** |
| `app.config.js` logic | 3 unit tests (`tests/buildconfig.test.ts`) | no cleartext plugin by default; added only when `ZD_ALLOW_CLEARTEXT=1`; input config not mutated |
| `eas.json` / `app.json` content | unit tests | only the `test` profile allows cleartext; `preview`/`production` use `https://`; referenced asset files exist; no secret-like strings |
| Cleartext option name | downloaded the `expo-build-properties@58.0.12` tarball and read its type definitions | `android.usesCleartextTraffic?: boolean` exists, and `app.plugin.js` is present, so the option name in `app.config.js` is correct |
| JSON validity | parsed `package.json`, `app.json`, `eas.json` | valid |

### Independent code review (read-only, no compiler)
A separate reviewer read every `.tsx`/`.ts` file against Expo SDK 58 / expo-router / React Native APIs. It found: (1) deprecated `baseUrl` in `tsconfig.json`; (2) a lost-update race in the offline queue; (3) concurrent sync passes; (4) a possible "navigate before mount" crash when the API URL is unset; (5) an uncaught `decodeURIComponent` error on malformed verify links; (6) a stale-data edge case in `useResource` when its key changes. **All six were fixed** and (2), (3), (5) have regression tests. It found no route-name mismatches, bad imports or hook-rule violations. This is a read-through, not a compile.

### NOT verified by Agent 2 (cannot be done in the sandbox)

Package installs are disabled here, so the React Native / Expo dependency tree was never installed.

| Item | State |
|---|---|
| Full-project `tsc --noEmit` (`npm run typecheck`) | **Not run.** All `.tsx` screens and `src/auth`, `src/hooks`, `src/storage/native.ts`, `src/components/*` have never been compiled by Agent 2 |
| `ConnectionCheck.tsx` and its use on the sign-in and Profile screens | **Untested.** Its logic (`src/logic/connection.ts`) is unit-tested and type-checked; the React Native component is not compiled or run |
| **New screens and providers: lesson reader, upgraded course screen, achievements, portfolio, notifications, `SyncProvider`, `PendingSync`, Home "More" card** | **Untested.** Written against the approved proposal; never compiled or run. Their logic (queue, keys, retries) is unit-tested |
| Tab icons (`@expo/vector-icons`) and `ErrorBoundary` in `app/_layout.tsx` | **Untested** (added after the owner's first run) |
| `app.config.js` + `expo-build-properties` inside a real Expo/EAS build | **Untested.** Only the config logic and option name are verified |
| EAS `test` / `preview` / `production` builds | **Not run** (needs an Expo account and network) |
| Any run in Expo Go, on Android or iPhone, and any live call to Laravel | **Not done by Agent 2** |
| Dependency versions in `package.json` | Registry "latest" tags; never resolved together. Run `npx expo install --fix` after `npm install` |
| `IPHONE-DEV-GUIDE.md` steps | Written from known Expo/Windows/iOS behaviour; never run on an iPhone |

### Reported by owner
- After milestone 1 the owner reported the app compiled and ran in Expo. Not independently reproduced. No device results for the later additions (icons, error boundary, connection check, build config) have been reported yet.

## 2. Completed (code written; see section 1 for what is verified)

- Typed API client (timeout, GET-only retry, 401 handling), endpoint services and models.
- Sign in, create account (server-matching password rules), SecureStore session, session restore, sign out (clears token and cache).
- Academy catalogue, course detail, assessment player (single, multi, true/false, short) and result screen. Server scores everything.
- Certificates list, share verification link, public verification screen (works signed out).
- Career view and promotion-review request (server decides).
- Profile, offline read cache with a stale-data banner, loading / empty / error states, router `ErrorBoundary`.
- Placeholder icon, adaptive icon, splash; Ionicons tab bar.
- Server connection diagnostic (sign-in and Profile screens).
- Documentation: `README.md`, `INTEGRATION-HANDOVER.md`, `TEST-CHECKLIST.md` (27 cases), `IPHONE-DEV-GUIDE.md`, `RECONCILIATION-TABLE.md`, `PROPOSED-CONTRACT-ADDITIONS.md`.

## 2b. Implemented in this session (owner approved the additions; mobile client only)

- Lesson reader (heading/paragraph/list/code/callout blocks; code is display-only, never executed), course detail with server progress and modules, Continue button.
- Offline completion queue: per-user, ordered, persisted, one Idempotency-Key per action reused on retries, backoff 5 s / 30 s / 2 min / 10 min, honours Retry-After, pauses on 401, drops on 404/422, "needs attention" after 20 tries, cleared on explicit sign-out (kept on forced expiry for the same account).
- Honest offline UI: "Pending sync" badges and banner; server progress is never merged with pending items.
- Achievements, portfolio (visibility switch changes only after server confirms), notifications (read/mark-all/load more) screens.
- All new calls treat 404/405/501 as "Not available yet"; the course screen falls back to the old basic view. Against the CURRENT backend (no such routes) nothing new works yet, by design.

## 3. Partial

- Career `summary` and `career` text render generically because their shape is not documented in the shared contract.
- Dashboard shows certificate count and career summary only (no learning progress).
- Course detail shows description, skills and assessments; it says lessons are not available yet.
- Brand assets are generated placeholders, not final art.
- Test builds: `eas.json` has `test` (Android APK, cleartext HTTP allowed), `preview` and `production` (https only), each with a **placeholder API URL** that must be edited. No iPhone installable build exists or can be made without an Apple Developer account; iPhone testing uses Expo Go.

## 4. Blocked on backend / owner decisions (not faked, not implemented)

| Feature | Blocker |
|---|---|
| Lessons, lesson progress, course progress %, enrolment | **Client done; backend missing.** Owner approved the proposal; Agent 1 must implement A1-A4. Not published into `/shared` |
| Offline lesson reading and queued sync | Client done; needs the lesson endpoints and server-side `Idempotency-Key` handling (Agent 1) |
| Achievements | Client done; `GET /game/achievements` missing on backend |
| Portfolio | Client done; endpoints missing on backend |
| Notifications | Client done; endpoints missing on backend. Push notifications not proposed |
| Structured career screen | `summary` shape undocumented |
| Profile editing, password reset, email verification, social sign-in, community | No endpoint |
| Certificate PDF/QR | Backend marks as unfinished |
| Per-question assessment feedback | Server deliberately withholds it |
| Runnable development API | Archive has only partial Laravel files; a runnable server must come from Agent 1 (`/website`). Not verified to exist |
| Route-name reconciliation | `RECONCILIATION-TABLE.md` awaits owner decision. Shared contracts untouched. Owner has not yet amended `/shared` for the approved additions |

## 5. Other gaps
- `GET /academy/progress` has a typed service but no screen yet (not needed until the dashboard shows learning progress).
- No screen-reader / TalkBack / VoiceOver audit; no tests for React Native screens.
- Missing `package-lock.json` (generate with the first `npm install` and commit it).

## 6. Rules followed
- All changes on `mobile-app`, inside `/mobile-app`. No change to `main`, `website`, `game` or `/shared`.
- No endpoint beyond the documented ones is called by the app.
