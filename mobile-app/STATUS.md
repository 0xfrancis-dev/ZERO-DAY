# Mobile status (Agent 2)

Date: 20 December 2026. Branch `mobile-app`.

## Verified (commands actually run)

| Check | Command | Result |
|---|---|---|
| Unit tests | `tsx --test tests/*.test.ts` (tsx 4.23.12, Node v22.23.5) | 20 passed, 0 failed |
| Type check of logic layer | `tsc` 6.0.3 over `src/api/services.ts`, `src/logic/*`, `src/storage/cache.ts` (strict, noUncheckedIndexedAccess) | no errors |

## Reported by owner

- After the first milestone the owner reported the app compiled and ran (Expo). Not independently reproduced here; no device-test notes were supplied.

## NOT verified

- `npm install`, `expo start`, the full-project `tsc --noEmit`, and any run in Expo Go or on a device. The build sandbox has package installs disabled, so React Native / Expo dependencies were never installed. All `.tsx` screens and `src/auth`, `src/hooks`, `src/storage/native.ts` are therefore **unchecked by a compiler and untested on a device**.
- Dependency versions in `package.json` are the registry's latest tags at time of writing (Expo 58.1.4 line). They have not been resolved together. Run `npx expo install --fix` after `npm install`.
- No live call was made to a Laravel server. Request/response shapes come from the archive's `API.md`, routes and controllers.

## Complete (code written)

- Typed API client with timeout, GET retry, 401 handling; typed endpoint services and models.
- Sign in, account creation with server-matching password rules, SecureStore session, session restore, sign out.
- Academy catalogue, course detail, assessment player (single, multi, true/false, short), result screen.
- Certificates list, share verification link, public verification screen.
- Career view and promotion-review request (server decides).
- Profile, offline cache with stale banner, loading/empty/error states.

## Partial

- Career `summary` and `career` text are rendered generically because their shape is not in the shared contract.
- Dashboard shows certificate count and career summary only.

## Missing / blocked on backend (not faked)

| Feature | Blocker |
|---|---|
| Lessons and lesson progress | No lesson or progress endpoint in the audited API (course has title, description, skills, assessments only) |
| Course progress percentage / enrolment | Same |
| Achievements | No endpoint |
| Portfolio | No endpoint |
| Notifications, community | No endpoint |
| Profile editing, password reset, email verification, social sign-in | No endpoint |
| Certificate PDF/QR | Backend marks as unfinished |
| Per-question assessment feedback | Server deliberately withholds it |
| Offline lesson reading and queued sync | Needs lesson endpoints and an idempotency contract |

## Other gaps

- App icon, adaptive icon and splash are simple generated placeholders (`assets/`), not final brand art.
- `eas.json` has `preview` (APK) and `production` profiles with a placeholder API URL; no EAS build has been run.
- Tab icons use Ionicons; error boundary added.
- No accessibility audit with a screen reader; no tests for screens.
- Contract proposals for the blocked features are in `PROPOSED-CONTRACT-ADDITIONS.md`.
