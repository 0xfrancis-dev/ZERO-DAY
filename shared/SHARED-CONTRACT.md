# ZERO//DAY — SHARED CONTRACT
**Control:** This contract is locked. No agent may change API routes, authentication design, database ownership/schema, or folder ownership here without explicit written approval from the project owner. Propose changes separately; do not silently edit this file.

## 1. Product and folder ownership
```text
/website       Agent 1 — Laravel + React + Inertia + Tailwind + Vite
/mobile-app    Agent 2 — React Native + Expo + TypeScript
/game          Agent 3 — Unity + C# game
/shared        Shared contracts; read-only without owner approval
/docs          Project vision, status, integration and agent instructions
```
Canonical engine source from the audited archive is `src/ZeroDay.Engine`. Its relocation or duplication policy must be approved and documented; do not create competing canonical implementations.

## 2. API route groups
The following are planned route groups, not a claim that all endpoints currently exist:
- `/api/v1/auth`
- `/api/v1/profile`
- `/api/v1/academy`
- `/api/v1/courses`
- `/api/v1/assessments`
- `/api/v1/certificates`
- `/api/v1/portfolio`
- `/api/v1/game`
- `/api/v1/career`
- `/api/v1/notifications`
- `/api/v1/community`

Agent 1 must publish exact methods, request/response schemas, status codes, validation errors, pagination, authentication requirements and rate limits before other agents integrate. Use JSON, stable opaque IDs and UTC ISO-8601 timestamps. Breaking changes require owner approval and a migration plan.

## 3. Authentication contract
- Laravel is the sole identity authority.
- Browser experience uses Laravel's secure session and CSRF protections.
- Native mobile/game token mechanism must be explicitly selected, documented and securely implemented (Sanctum where appropriate).
- Passwords are hashed; secrets never enter source control or client bundles.
- Social sign-in (Google/Facebook) is optional until credentials and provider configuration are supplied.
- Guest game progress remains local until safe account linking and conflict resolution are implemented.
- All protected operations require server-side authentication and authorisation.

## 4. Database ownership and planned entities
SQLite is the initial database; Laravel/Eloquent and migrations own all authoritative records. Clients never access the database file directly.

Planned tables/entities:
- Identity/access: `users`, `user_profiles`, `social_accounts`, `roles`, `permissions`.
- Game: `game_profiles`, `game_saves`, `game_missions`, `story_decisions`, `achievements`.
- Career: `career_ranks`, `promotion_requirements`, `promotion_history`, `salary_records`.
- Academy: `courses`, `course_modules`, `lessons`, `enrollments`, `lesson_progress`, `assessments`, `assessment_questions`, `assessment_attempts`.
- Credentials/portfolio: `certificates`, `certificate_verifications`, `portfolio_projects`, `user_skills`.
- Platform operations: `notifications`, `community_posts`, `community_reports`, `audit_logs`.

This is a logical inventory, not an approved final migration specification. Exact columns, constraints and relationships require schema design and owner approval before contract changes.

## 5. Authority rules
Laravel alone validates assessment scores, course completion, certificate issuance/revocation, official achievements, career rank, promotion eligibility, salary records and cloud-save versions. Client-submitted scores or ranks are untrusted. Certificates must be honestly represented as ZERO//DAY platform-issued learning credentials unless external accreditation is independently obtained.

## 6. Safety rules
The game terminal and Cyber Range operate only on fictional simulated systems and data. Never execute arbitrary host commands, attack real systems, or allow unauthorised network access. Do not expose private user data through public certificate verification.

## 7. Change procedure
An agent proposing a change must create a separate proposal describing reason, impact on all three products, migration/compatibility plan, security implications and tests. Wait for explicit project-owner approval before modifying this contract or implementing a breaking change.
