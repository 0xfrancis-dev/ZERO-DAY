# Mobile status (Agent 2)

Last updated: 31 December 2026 (third session). Branch `mobile-app`. Work is confined to `/mobile-app`; no changes to `main`, `/shared`, the website or the game.

## 1. What changed this session

The mobile client was **realigned to the real backend** that Agent 1 built on the `website` branch (`website/docs/API.md`). Before this, the app called archive-style routes (`/me`, `/academy/courses`, `/game/career`...) that the real backend does not serve.

| Area | Now uses (all under `/api/v1`) |
|---|---|
| Sign in / register / sign out | `auth/login`, `auth/register`, `auth/logout` |
| Identity | `GET /profile` (name, email, `email_verified`, profile, active certificate keys); `PATCH /profile` |
| Forgot password, resend verification | `auth/forgot-password`, `auth/email/resend` |
| Courses | `GET /courses`, `GET /courses/{key}` (modules, lessons, enrolment, progress, final assessment) |
| Enrolment | `POST` / `DELETE /academy/courses/{key}/enroll` |
| Lessons | `GET /academy/lessons/{key}` (Markdown body, rendered as safe native blocks), `POST .../complete` (idempotent, offline queue kept) |
| Progress | `GET /academy/progress` (Home card) |
| Assessments | `GET /assessments/{key}`, `POST /assessments/{key}/submit` (never auto-retried) |
| Certificates | `GET /certificates` (opens the website certificate page via `page_url`), `GET /certificates/verify/{id}` (public) |
| Achievements | `GET /profile/achievements` (earned and locked) |
| Portfolio | visibility via `PATCH /profile`; preview via public `GET /portfolio/{slug}` |
| Notifications | `GET /notifications` (page based), `POST .../read`, `POST /read-all` |
| Career and missions | `GET /career` (ladder, history), `POST /career/promote`, `GET /game/missions`; 503 = "game service unavailable" is shown plainly |
| Community | list, thread, new post, reply, report |

The server stays the only authority: the app never awards certificates, ranks, salary or scores. Lesson completion sends an empty body.

## 2. Verification evidence

### Verified by Agent 2 (commands actually run in the build sandbox)

| Check | Result |
|---|---|
| `tsx --test tests/*.test.ts` | **54 tests, 54 pass, 0 fail** (adds tests for real-API paths, Markdown safety, career/portfolio/community helpers, the revised retry table) |
| Strict `tsc` over tests + `src/api`, `src/logic`, `src/sync/idempotency.ts`, `src/sync/queue.ts`, `src/storage/cache.ts` | no errors |

### NOT verified by Agent 2

- Package installs are disabled in the sandbox, so the Expo/React Native tree was never installed: **no full `npm run typecheck`, no Expo or EAS build, no screen has been compiled by me.** All `.tsx` screens written this session (course, lesson, career, achievements, portfolio, notifications, profile, forgot password, community, Home) are untested until you run them.
- **The Laravel backend was never run by anyone** (Packagist is blocked in the sandboxes of both Agent 1 and Agent 2). So no request from the app has been checked against a live server. Expect small mismatches on the first real run; send me the screenshots or errors.
- Social sign-in (Google/Facebook) is **not in the app yet**: it needs native OAuth plus provider keys (see INTEGRATION-HANDOVER.md).
- Certificate PDF download is not in the app (the PDF needs a bearer token); the app opens the website certificate page instead.

## 3. Known limits / not done

- iPhone: cannot be installed from a website download without an Apple developer account. Android can (APK). See INTEGRATION-HANDOVER.md "Distribution".
- Community moderation and admin screens are not in the app (staff use the website).
- Offline: lesson completion is queued; everything else needs the server and shows saved data with a banner when offline.

## 4. How to run it

See `BACKEND-RUN-GUIDE.md` (server) and `TEST-CHECKLIST.md` (what to test).
