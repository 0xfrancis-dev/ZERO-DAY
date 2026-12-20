# ZERO//DAY — PROJECT STATUS
**Status basis:** source archive audit recorded 20 December 2026. This is an audit snapshot, not a claim that the current GitHub scaffold contains the audited source. Re-audit the exact source tree before release.

## Website / Laravel backend
### Confirmed present in audited source
- Partial Laravel integration/backend components exist under `backend/laravel`.
- Laravel-side components are not a complete public website or complete production backend.
### Partially done / needs verification
- Backend integration and domain components exist, but full authentication, API completeness, authorisation, persistence, deployment and cross-product flows have not been verified end-to-end.
- Social login/email verification and certificate PDF/QR were identified as unfinished.
### Not complete / not evidenced
- Complete React + Inertia + Tailwind website UI and responsive public pages.
- Complete Academy LMS, assessments, certificate lifecycle, public portfolio, community and admin experience.
- Full API documentation, security review, deployment and production operations.
### Testing
- No full Laravel build, full website build, or end-to-end integration test was confirmed by the audit.

## Mobile application
### Confirmed present
- No completed React Native / Expo mobile application was found in the audited source.
### Partially done
- Shared product concepts and integration expectations are documented; these do not constitute a working app.
### Not started / not evidenced
- Expo app structure, navigation, authentication, dashboard, Academy screens, quizzes, certificate views, portfolio, notifications, offline support, EAS configuration and device tests.
### Testing
- No mobile build or device test was confirmed.

## Game / C# engine
### Confirmed present in audited source
- Substantial canonical C# engine under `src/ZeroDay.Engine`.
- Unity project includes a synchronized engine copy under `Assets/Scripts/Engine`.
- .NET 8 verifier project under `backend/verifier/ZeroDay.Verifier`, referencing the canonical engine source.
- Engine includes command parsing, simulated filesystem, beginner/advanced modes, history/tab completion, six missions, scoring/evidence, dialogue/story state, career rank/salary/promotion logic, and local save/load.
### Partially done / needs verification
- Unity integration, scene/gameplay completeness, API connectivity, cloud saves, authentication, visual/audio polish, performance and full campaign integration require fresh verification.
- Keep `src/ZeroDay.Engine` canonical; prevent drift with the Unity copy.
### Not complete / not evidenced
- Fully integrated public release build, complete open world/campaign, all planned locations and characters, full cross-platform account/progression sync, production deployment and release validation.
### Testing
- The archive README reports 86 engine tests and PHP domain tests. These claims were not independently executed during the audit and must be rerun before being marked verified. No complete Unity build or end-to-end ecosystem test was confirmed.

## Shared integration
- Intended architecture: Laravel is authoritative for identity, learning, assessments, certificates, achievements, career progression and cloud-save records.
- Cross-platform account flow and full website/mobile/game synchronisation are not verified as complete.
- The current GitHub repository was scaffolded with README, architecture, agent instructions, API contract and product folders. Do not confuse this documentation scaffold with the audited source archive.

## Definition of done
A feature is DONE only when its implementation exists, configuration is documented, relevant automated/manual tests pass, and evidence is recorded. Mark items PARTIAL when code exists but integration or testing is incomplete. Mark NOT STARTED when no implementation is present. Update this file with commit references and actual test commands/results after each milestone.
