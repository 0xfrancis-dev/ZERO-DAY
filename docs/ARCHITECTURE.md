# ZERO//DAY Architecture

## Products and ownership

| Area | Owner | Stack | Responsibility |
|---|---|---|---|
| `website/` | Agent 1 | Laravel, React, Inertia, Tailwind, Vite, SQLite | Backend/API, identity, Academy, assessments, certificates, portfolio, administration |
| `mobile-app/` | Agent 2 | React Native, Expo, TypeScript | Mobile learning, quizzes, profile, certificates, portfolio, offline-friendly experience |
| `game/` | Agent 3 | Unity, C# | First-person game, missions, simulated terminal, story, game progression |

## Shared services

Laravel is the authoritative backend. It owns user identity and cross-platform records, including course progress, assessment outcomes, certificates, achievements, and career progression. The website is the initial administrative and public-facing interface to this backend; the mobile app and game consume documented APIs.

Clients may cache data for usability but must not be trusted to award certificates, promotions, salary changes, or other authoritative rewards.

## Core flow

1. A user creates or signs into an account.
2. The user studies a course or completes a learning activity.
3. The backend records progress and validates assessment submissions.
4. The backend issues a certificate only after its configured requirements are met.
5. The mobile app and game retrieve verified progress and eligible rewards.
6. Game progression combines Academy credentials, mission performance, and in-game decisions according to server-approved rules.

## Security boundaries

- Never store plaintext passwords.
- Validate authorization on every protected API operation.
- Keep secrets out of source control and client bundles.
- Use server-side validation for certificates and progression.
- The in-game terminal must be simulated and sandboxed in application logic; never pass player input to a real shell.
- Do not expose private user records through public certificate verification.

## Integration rules

- Treat `shared/API_CONTRACT.md` as the initial cross-platform contract.
- Version breaking API changes and document migrations.
- Use stable IDs and UTC timestamps for shared records.
- Handle offline states and API failures explicitly in mobile and game clients.
- Do not duplicate backend business rules in clients where server validation is required.

## Delivery approach

Build one complete vertical slice before expanding scope: account/profile, one learning course, one assessment, verified certificate, one connected game mission, and mobile access to the same learning record.

Keep the first milestone small enough for low-memory hardware. Avoid unnecessary containers, multiple databases, and heavyweight local services.
