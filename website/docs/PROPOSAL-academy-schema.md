# PROPOSAL (awaiting owner approval): Academy schema, Stage 3

**Status:** design only. **No migration, model or route for these four tables exists.** Nothing is built until the owner approves (or amends) this document.
**Contract fit:** `shared/SHARED-CONTRACT.md` section 4 lists `course_modules`, `lessons`, `enrollments`, `lesson_progress` as planned entities and section 5 gives Laravel sole authority over course completion and certificate issuance. This proposal adds exactly those four tables (columns are the part the contract leaves for approval) plus two small optional additions to the existing `assessments` table (section 6). The contract file is not changed. API paths stay inside the contract's `/academy` and `/courses` groups.

## 1. Relationships

```
users 1 ──< enrollments >── 1 courses 1 ──< course_modules 1 ──< lessons
              │ 1                 │ 1                                 │ 1
              └──< lesson_progress >───────────────────────────────────┘
courses 1 ──< assessments (existing)          certificates (existing) ── programme_key = courses.certificate_key
```
- A **course** has many **modules**; a module has many **lessons**. (Existing `courses` table is unchanged.)
- A user **enrols** in a course (one enrolment per user per course).
- **lesson_progress** records one row per (enrolment, lesson). Ownership of a progress row always comes from its enrolment's `user_id`, so there is no second copy of the user id to drift.

## 2. Tables

All tables: `id` (auto-increment, internal only, never exposed in the API), `created_at`, `updated_at` (UTC). Public references use the string `key`. SQLite today; every definition is portable to PostgreSQL (no SQLite-only features; no `ENUM` types, string columns validated in application code, optional DB-level `CHECK` constraints noted).

### 2.1 `course_modules`
| Column | Type | Null | Notes |
|---|---|---|---|
| `id` | bigint PK | no | |
| `course_id` | FK → `courses.id` | no | `restrictOnDelete` (see section 4) |
| `key` | string(64) | no | slug, unique **within** a course |
| `title` | string(160) | no | |
| `summary` | string(500) | yes | |
| `position` | unsigned smallint | no | 1-based order inside the course |
| `published` | boolean | no | default `false` |
| timestamps | | | |

Constraints and indexes: `UNIQUE(course_id, key)`, `UNIQUE(course_id, position)`, `INDEX(course_id, published, position)`. `CHECK(position >= 1)`.

### 2.2 `lessons`
| Column | Type | Null | Notes |
|---|---|---|---|
| `id` | bigint PK | no | |
| `course_module_id` | FK → `course_modules.id` | no | `restrictOnDelete` |
| `key` | string(96) | no | slug, **globally unique** so mobile can cache and address a lesson by key alone |
| `title` | string(160) | no | |
| `kind` | string(24) | no | `reading` \| `guided_exercise` \| `knowledge_check` (validated in code) |
| `body` | longText | yes | Markdown, rendered with a safe renderer that does not allow raw HTML or scripts. Null for `knowledge_check` |
| `estimated_minutes` | unsigned smallint | no | default 5; display only |
| `position` | unsigned smallint | no | 1-based order inside the module |
| `required` | boolean | no | default `true`; optional lessons do not block completion |
| `assessment_id` | FK → `assessments.id` | yes | only for `knowledge_check`; `restrictOnDelete` |
| `version` | unsigned int | no | default 1; incremented when the content materially changes |
| `published` | boolean | no | default `false` |
| timestamps | | | |

Constraints and indexes: `UNIQUE(key)`, `UNIQUE(course_module_id, position)`, `INDEX(course_module_id, published, position)`, `INDEX(assessment_id)`. Application rule: `assessment_id` is required when `kind = knowledge_check` and null otherwise.

### 2.3 `enrollments`
| Column | Type | Null | Notes |
|---|---|---|---|
| `id` | bigint PK | no | |
| `user_id` | FK → `users.id` | no | `cascadeOnDelete` (account deletion removes the learner's own records) |
| `course_id` | FK → `courses.id` | no | `restrictOnDelete` |
| `status` | string(16) | no | `active` \| `completed` \| `withdrawn`, default `active`. `CHECK` optional |
| `enrolled_at` | timestamp | no | server time |
| `completed_at` | timestamp | yes | set **only by the server** when the completion rule (section 3) is met |
| `last_activity_at` | timestamp | yes | updated on each accepted progress write |
| timestamps | | | |

Constraints and indexes: `UNIQUE(user_id, course_id)`, `INDEX(user_id, status)`, `INDEX(course_id)`.
No stored percentage or counters: progress is **computed** from `lesson_progress` against the published required lessons, so it can never disagree with the underlying rows.

### 2.4 `lesson_progress`
| Column | Type | Null | Notes |
|---|---|---|---|
| `id` | bigint PK | no | |
| `enrollment_id` | FK → `enrollments.id` | no | `cascadeOnDelete` |
| `lesson_id` | FK → `lessons.id` | no | `restrictOnDelete` |
| `status` | string(16) | no | `in_progress` \| `completed` |
| `lesson_version` | unsigned int | no | the lesson `version` the learner completed (lets the server show "updated since you finished" without invalidating a credential) |
| `started_at` | timestamp | no | server time |
| `completed_at` | timestamp | yes | server time, set when `status` becomes `completed` |
| timestamps | | | |

Constraints and indexes: `UNIQUE(enrollment_id, lesson_id)`, `INDEX(lesson_id)`.
Deliberately **not stored**: time spent, scroll position, or any client-supplied score. They are trivially forgeable and are not needed for any authoritative decision.

## 3. Business rules (all enforced server-side)
1. **Enrol:** allowed only for published courses; idempotent (second call returns the existing enrolment). Withdrawing sets `withdrawn`; re-enrolling reactivates the same row, keeping history.
2. **Complete a `reading` or `guided_exercise` lesson:** requires an `active` enrolment, a published lesson in a published module of that course, and (if sequential unlock is on, see Q2) all earlier required lessons of the course completed. Idempotent: repeating it changes nothing and keeps the first `completed_at`.
3. **`knowledge_check` lessons cannot be completed by a client call.** They become `completed` only when the server records a passing `assessment_attempts` row for the linked assessment. Clients never send "I passed".
4. **Course completion:** the server sets `enrollments.status = completed` and `completed_at` when (a) every published `required` lesson has a `completed` progress row **and** (b) if the course has a final assessment, the user has a passing attempt for it. Evaluated inside a database transaction after each progress write or assessment submission.
5. **Certificates:** unchanged and still issued only by `CertificateService::issue()` after a passing final assessment. New rule proposed (Q1): the final assessment endpoint additionally requires an active or completed enrolment whose required lessons are all complete, so a certificate cannot be earned without doing the learning. `certificates.programme_key` still equals `courses.certificate_key`; a certificate is **not** deleted or altered if lessons are later added, edited or unpublished (credentials are point-in-time records; `lesson_version` exists to make that visible).
6. **Content changes:** adding a lesson to a published course does not revoke completion. The enrolment stays `completed`; `GET progress` shows `new_content_available: true`. Unpublishing hides content but never deletes progress.
7. **Ownership:** every progress and enrolment query is scoped to `request->user()`; another user's id or lesson row is never accepted from the client.
8. **Rate limits:** progress writes 60 per minute per user; enrol 20 per minute.

## 4. Deletion policy (to protect learners' records)
Courses, modules and lessons use `restrictOnDelete` for everything that references them: **a course or lesson that anyone has progress on cannot be hard-deleted**, only unpublished (`published = false`). This avoids silently destroying learning records and certificates' source data. The only cascade is from a **user** (account deletion) to that user's enrolments and progress. Note for the owner: existing `certificates.user_id` already cascades on user deletion; whether certificates should survive account deletion (for verification) is a separate privacy decision I am not changing.

## 5. How progress connects to certificates, achievements and careers
- **Certificates:** certificate eligibility = enrolment requirements (rule 5) + passing final assessment. `GET /courses` already exposes `certificate_key`; the dashboard and mobile show "N of M lessons complete" and "final assessment unlocked" from the computed progress. The same `programme_key` the certificate carries is what the existing promotion logic reads, so no promotion code changes.
- **Achievements (`achievements` table is a separate proposal, not part of this approval):** progress writes emit server-side domain events in the same transaction: `LessonCompleted(enrollment, lesson)`, `CourseCompleted(enrollment)`, `AssessmentPassed(attempt)`. In Stage 3 these events exist and have **no listeners**; the later Achievements proposal will add `achievements` (definitions: key, title, rule type and parameters) and `user_achievements` (user, achievement, `awarded_at`, source reference, `UNIQUE(user_id, achievement_id)`), awarded only by listeners running server-side rules. A client can never award an achievement.
- **Career progression:** `promotion_requirements` (a later proposal) will be able to reference "course completed" (an `enrollments` row with `status = completed`) or "certificate held" (an active certificate with that `programme_key`), alongside game mission performance, matching the approved combined-requirement approach. No progression rule is invented here.
- **Game and mobile:** both read the same computed progress through the API. Offline mobile clients may queue "complete lesson" calls; replaying one is safe because rule 2 is idempotent and the server records its own timestamp.

## 6. Small additions to the existing `assessments` table (optional, included in this approval request)
- `course_module_id` nullable FK → `course_modules.id` (`restrictOnDelete`): lets a module have its own knowledge check. Null means the course's final assessment.
- `kind` string(16), default `final`: `final` \| `module_check`.
Existing rows keep working (`kind = final`, module null). One course may have only one `final` (application rule plus `UNIQUE(course_id)` partial index when moving to PostgreSQL; enforced in code on SQLite).

## 7. Proposed API (inside the contract's `/academy` and `/courses` groups; schemas to be documented in `API.md` on implementation)
| Method and path | Auth | Idempotent | Purpose |
|---|---|---|---|
| `GET /courses/{key}` | token | yes | outline: modules and lessons (no bodies) plus the caller's progress |
| `POST /academy/courses/{key}/enroll` | token | yes | enrol |
| `DELETE /academy/courses/{key}/enroll` | token | yes | withdraw (keeps history) |
| `GET /academy/lessons/{key}` | token + enrolled | yes | lesson body, only if enrolled and unlocked |
| `POST /academy/lessons/{key}/complete` | token + enrolled | yes | complete a non-check lesson |
| `GET /academy/progress` | token | yes | all the caller's enrolments with computed progress |
Errors use the standard shape: `403` not enrolled, `404` unknown or unpublished, `409` lesson locked by sequential unlock, `422` rule violation, `429` rate limit.

## 8. Decisions I need from the owner
- **Q1.** Require completed lessons before the final assessment can be submitted (recommended: yes).
- **Q2.** Sequential unlock of lessons within a course (recommended: **off** for beginners' freedom, switchable per course later; the schema supports either, API returns `409` only when on).
- **Q3.** Lesson content stored as Markdown in the database (recommended) versus files in the repository.
- **Q4.** Approve the delete-restrict policy in section 4.
- **Q5.** Approve the two `assessments` additions in section 6.
- **Q6.** Confirm achievements and promotion requirements stay as separate later proposals with Stage 3 only emitting events.

## 9. Test plan on approval
Migration up/down on SQLite; unique/FK constraint tests; ownership (user A cannot read or write user B's progress); idempotent complete; check-lesson cannot be client-completed; course completion transaction; final-assessment gating; unpublished content hidden; restrict-delete behaviour; existing certificate and assessment tests still pass.
