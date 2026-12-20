# Proposed contract additions (for owner approval)

Status: PROPOSAL ONLY. The mobile app does not call any endpoint below. Nothing in `/shared` was edited.
Reason: the vision requires mobile lessons, progress, portfolio, achievements, notifications and offline learning, but the audited API has no endpoints for them.

All proposals follow existing conventions: `/api/v1`, Sanctum bearer, JSON, UTC ISO-8601, errors `{message, errors}`.

| # | Proposal | Shape (suggested) | Why |
|---|---|---|---|
| 1 | `GET /academy/courses/{key}` | course + ordered `modules[]` with `lessons[{id,title,duration_minutes}]` and per-user `progress{completed_lesson_ids[],percent,last_activity_at}` | Course detail with progress |
| 2 | `GET /academy/lessons/{id}` | `{id,title,body_markdown,course_key,next_lesson_id}` | Readable lessons, offline caching |
| 3 | `POST /academy/lessons/{id}/complete` | header `Idempotency-Key`; returns updated `progress` | Server-recorded progress; safe retries after offline |
| 4 | `GET /achievements` | `[{id,title,description,earned_at}]` | Achievements display |
| 5 | `GET /portfolio` | user-controlled public items | Portfolio |
| 6 | `GET /notifications`, `POST /notifications/{id}/read` | paged list | Notifications |
| 7 | Document `summary` for `/game/career` and `/game/promote` | typed fields: rank, salary, requirements met/missing | Structured career screen |
| 8 | Idempotency convention for all retryable POSTs | `Idempotency-Key` header, 24 h dedupe | Offline queue without double-counting attempts |

On approval the mobile change is small: new methods in `src/api/services.ts`, types in `src/api/types.ts`, a lesson screen, and cache keys.
