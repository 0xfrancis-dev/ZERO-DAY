# ZERO//DAY — PROJECT VISION
**Game:** ZERO//DAY: GHOST PROTOCOL  
**Tagline:** LEARN. INVESTIGATE. DEFEND. ADVANCE.

## Purpose
ZERO//DAY is one connected cybersecurity learning and entertainment ecosystem made of (1) a first-person Unity cybersecurity thriller, (2) ZERO//DAY Academy, a Laravel-powered learning and portfolio website, and (3) ZERO//DAY Mobile, a React Native application. It helps beginners and advancing learners study cybersecurity, practise in safe simulations, demonstrate assessed skills, earn transparently described platform credentials, and build evidence of learning.

## Audience
Cybersecurity beginners, students, aspiring SOC analysts, gamers, technology enthusiasts, cybersecurity communities, educators, and organisations interested in security awareness and training. Beginner-friendly guidance must coexist with meaningful advanced challenges.

## Product responsibilities
- **Game:** First-person NEXUS Security experience; exploration, characters, story, investigations, simulated terminal/Cyber Range, evidence, decisions, mission performance, fictional career ranks and salary.
- **Website / Academy:** Public information, account management, courses, lessons, assessments, platform-issued certificates and verification, portfolio, community, and administration.
- **Mobile:** Android/iOS access to the same account, Academy learning, quizzes, progress, certificates, portfolio, career status, notifications, and supported offline learning.

## Shared experience
Laravel is the authoritative backend for identity, learning records, assessments, certificates, achievements, career progression, mission records, and cloud-save metadata. All products use the same account identity. Clients may cache data but cannot award official credentials or promotions. Game career advancement combines Academy requirements, practical assessments, mission performance, and professional decisions.

## Story and game direction
The player joins fictional NEXUS Security as a trainee. ACT I — THE FIRST BREACH introduces suspicious logins, phishing, endpoint and network incidents. ACT II — THE INSIDE THREAT exposes conflicting evidence and possible insider activity. ACT III — GHOST PROTOCOL reveals a wider conspiracy. Character relationships and evidence-based decisions influence outcomes. Planned endings include PERFECT DEFENCE, CONTROLLED COMPROMISE, FALSE ACCUSATION, THE INSIDER, and GHOST WINS.

Initial characters: Maya Okafor (mentor), Daniel Carter (systems administrator under suspicion), Elias Reed (incident response lead), Director Evelyn Shaw, and GHOST. Initial incident set: UNKNOWN LOGIN, PERFECT EMAIL, SILENT EXECUTION, THE BLIND SPOT, THE INSIDER, and GHOST PROTOCOL.

## Technology decisions — authoritative
- Game: Unity, C#, Input System, URP where appropriate.
- Website/backend: PHP, Laravel, React, Inertia, Tailwind CSS, Vite, SQLite, Eloquent; Sanctum/Socialite where appropriate.
- Mobile: React Native, Expo, TypeScript, Expo Router; React Query/Zustand where justified; SecureStore and Expo services where appropriate.
- Tests: PHPUnit or Pest for Laravel; suitable Unity/C# and mobile tests.
- SQLite is the initial database. Design migrations and data access for a future PostgreSQL migration.
- Do not use Next.js, ASP.NET Core, or a separate Node backend for this project.

## Hardware constraint
Development must be practical on Windows with approximately 4 GB RAM and limited storage. Avoid requiring Docker, WSL, multiple database servers, heavy emulators, or unnecessary dependencies. Prefer physical-device testing and one major build process at a time. Check disk space before large installs. Never delete or overwrite user data without explicit approval.

## Design and experience
Use a consistent professional identity: dark navy/black foundations, cyan accents, restrained green, amber and red status colours, readable typography, accessible forms and clear navigation. The game may be cinematic and immersive; the website and mobile app must remain professional, legible, responsive and usable. Avoid gratuitous sci-fi styling, excessive motion, fake progress, and decorative controls that do nothing.

## Required capabilities
- Shared identity, profiles and secure authentication.
- Guest game progress with safe account-link migration.
- First-person exploration and contextual interactions.
- Functional simulated terminal with parser, command registry, simulated filesystem, history, completion, permissions, help, beginner guidance and advanced workflows.
- Safe Cyber Range, incident response and evidence-based investigations.
- Academy courses, lessons, assessments and server-recorded progress.
- Backend-issued certificates with unique IDs, PDF/QR where implemented, public verification and revocation.
- User-controlled professional portfolio.
- Career ranks and promotions based on combined learning, credentials, practical assessments, mission performance and professional decisions.
- Mobile learning, certificates, account management and supported offline sync.
- Admin permissions, moderation, audit logs, backups, tests and release documentation.

## Explicit exclusions and guardrails
- No real-world attacks, unauthorised access, unrestricted shell, host command execution, or malicious code execution. Terminal commands operate only on fictional simulated data.
- No fake buttons, fabricated data presented as real, fabricated test results, or claims of production readiness without evidence.
- No self-awarded certificates, scores, salary, ranks or promotions from clients.
- No claims that platform certificates are government-recognised or equivalent to external industry qualifications without verified accreditation.
- No pay-to-win bypass of competency requirements.
- No unapproved change to this vision, shared API/auth/database contracts, or product ownership boundaries.
- Do not add major product features or change the agreed stack without the project owner's approval.

## Delivery target
The first integrated public-quality milestone is one complete vertical slice: shared account/profile; two introductory programmes; lessons and assessments; verified platform certificate; portfolio basics; one polished NEXUS location, one or two characters, a working simulated terminal and one complete incident; mobile dashboard, course access, quizzes and certificate viewing; and verified cross-product progression. Expand toward the complete product only after this slice is tested.

## Change control
This file is the master product vision. Agents must read it first and follow it. Any change to scope, stack, product responsibilities, safety boundaries, or core experience requires explicit approval from the project owner. Record approved changes with a dated decision note; do not silently rewrite this file.
