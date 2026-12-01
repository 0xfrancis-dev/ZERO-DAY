# ZERO//DAY - Stage 1: Core Systems and Mission Data

**Status: source code generated, NOT compiled, NOT run, NOT tested in Unity.**
Only a static check (balanced braces, class/file names) was done. Expect a few compile errors on first open.

## What is in this stage

| Area | Files |
|---|---|
| Startup | `GameBootstrap` creates a persistent `[ZeroDay Systems]` object with every manager before the first scene loads. No Inspector wiring needed. |
| Data | `MissionData`, `EvidenceData`, `MissionDatabase` (ScriptableObjects) |
| Flow | `MissionManager` runs Briefing > Alert > Investigation > Analysis > Decision > Report. UI calls it. |
| Logic | `ThreatAnalyzer`, `DecisionEvaluator`, `ScoreCalculator` (pure C#, unit-tested) |
| Managers | `EvidenceManager`, `InvestigationManager`, `ThreatAnalysisManager`, `SecurityDecisionManager`, `ScoreManager`, `IncidentReportManager`, `SecurityEventLogger` |
| Persistence | `SaveManager` (progress.json), `SettingsManager` (settings.json), crash-safe `JsonFile` with .bak fallback |
| Audio | `AudioManager` + `PlaceholderAudio` (synthesised tones; drop real clips in `Assets/Resources/Audio/` named after the `SoundId`) |
| Editor | `ZERO-DAY > Generate Mission Data` builds all 5 missions, 25 evidence items and the database. `ZERO-DAY > Validate Mission Data` checks them. |
| Tests | `Assets/Tests/EditMode/CoreLogicTests.cs` (scoring, analysis, evaluation, save round-trip, data validation) |

## How to open it

1. Install **Unity 2021.3.45f2** (Hub > Installs). Add Windows Build Support if you plan to build.
2. Unity Hub > Add > select the `ZERO-DAY` folder. First import takes a few minutes.
3. If the Console shows compile errors, copy them back to Claude and they will be fixed.
4. Menu: **ZERO-DAY > Generate Mission Data**. The Console should say validation passed.
5. **Window > General > Test Runner > EditMode > Run All**. Report any failures.

## Design decisions worth knowing

- **Investigation matters.** Threat analysis only sees evidence the player has reviewed. With fewer than 60% of key indicators it is INCONCLUSIVE and recommends nothing.
- **Decoy evidence.** Each mission has 3 real indicators and 2 normal-activity items. Players flag each item Suspicious or Benign; false positives cost points.
- **Gating.** Decision console needs an analysis; analysis needs at least one evidence item reviewed.
- **Scoring (100):** evidence 25, classification 20, investigation 5, decision 40 (20 if partial), time 10, minus 15 for allowing a real threat. Pass mark 70 with a non-incorrect decision.
- **Partial credit** exists where a response contains part of the incident (missions 2 to 5).
- **Event log** is newest-first, de-duplicated (`LogOnce` keys), and kept until the next mission starts, so the completion screen can still show it.
- **Story:** the five missions are one campaign by a fictional actor, NIGHTJAR, at the fictional company NEXUS. All IPs use RFC 5737 documentation ranges and domains use the reserved `.example` TLD, so nothing refers to real infrastructure.

## Not done yet (later stages)

- Main menu, SOC 3D scene, player controller, interaction system, all UI panels, scene transitions (`GameFlowManager`, `SceneTransitionManager`, `SOCUIManager`) - Stage 2
- Project settings (quality, resolution, build scenes), screenshots, README, GDD, technical docs, controls, mission guide, final ZIP - Stage 3
- Windows build, real screenshots, gameplay video, and a real TESTING_REPORT can only come from running Unity on your machine.

## Known limitations

- Unity `.meta` files are generated on first open; commit them to Git afterwards.
- `ProjectSettings/` currently holds only `ProjectVersion.txt`; Unity fills in the rest on first open.
- Audio is placeholder synthesis, not final sound design.
