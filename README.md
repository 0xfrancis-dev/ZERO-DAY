# ZERO//DAY

**A first-person cybersecurity operations simulation.** You are a new analyst at the fictional NEXUS Security Operations Center. Investigate alerts, examine evidence, assess threats and make the call: block, allow or isolate. Every decision has consequences.

Built with **Unity 2021.3.45f2 LTS** and **C#** for Windows PC.

> **Project status:** all source code, mission data, tooling and documentation are complete. The game compiles without Console errors (reported by the developer). A full playtest pass, the Windows build, screenshots and a gameplay video still need to be produced on a machine with Unity. See [Documentation/TESTING_REPORT.md](Documentation/TESTING_REPORT.md) for exactly what has and has not been verified.

## Features

- **Five missions, one campaign:** suspicious login, phishing, endpoint malware, network intrusion and privilege escalation, all linked to a single fictional threat actor.
- **Investigation that matters:** analysis only sees evidence you have reviewed; decoy evidence of normal activity punishes false positives.
- **Consequence-based decisions:** Block Access, Allow Access or Isolate Device, each graded as correct, partial or incorrect with a dashboard impact and an explanation of why.
- **First-person SOC:** walk the room, use the workstation, inspect server racks whose LEDs reflect system status, watch live monitors.
- **Full terminal interface:** briefing, dashboard, investigation, evidence locker, threat analysis, decision console, results and an exportable incident report.
- **Persistent event log:** timestamped, newest first, de-duplicated, always available.
- **Scoring (100 points):** evidence reviewed, classification accuracy, investigation, decision, time, with ratings from Failed to Excellent.
- **Progression and saves:** progressive unlocks, best scores, replay, crash-safe JSON saves, full settings menu.
- **Safe and educational:** all incidents, IPs (RFC 5737 ranges) and domains (`.example`) are fictional. Nothing connects to a real network.

## Quick start (developers)

1. Install **Unity 2021.3.45f2** (with Windows Build Support if you want to build).
2. Open the `ZERO-DAY` folder in Unity Hub and wait for the first import.
3. Menu: **ZERO-DAY > Setup Project (Run This First)**.
4. With the `MainMenu` scene open, press **Play**.
5. To build: **ZERO-DAY > Build Windows Player** (outputs `Builds/Windows/ZERO-DAY.exe`).

No internet connection or external packages are needed beyond Unity's built-in ones.

## Controls

`WASD` move, `Shift` sprint, `Mouse` look, `E` interact, `Esc` close/pause, `L` toggle event log. Full list in [CONTROLS.md](Documentation/CONTROLS.md).

## Documentation

| Document | Contents |
|---|---|
| [GAME_DESIGN_DOCUMENT.md](Documentation/GAME_DESIGN_DOCUMENT.md) | Vision, loop, systems, scoring, narrative |
| [TECHNICAL_DOCUMENTATION.md](Documentation/TECHNICAL_DOCUMENTATION.md) | Architecture, data flow, events, saves, extending the game |
| [MISSION_GUIDE.md](Documentation/MISSION_GUIDE.md) | Every mission with evidence and answers (spoilers) |
| [CONTROLS.md](Documentation/CONTROLS.md) | Input reference |
| [TESTING_REPORT.md](Documentation/TESTING_REPORT.md) | Honest verification status and QA checklist |
| [SCREENSHOT_AND_VIDEO_GUIDE.md](Documentation/SCREENSHOT_AND_VIDEO_GUIDE.md) | How to capture portfolio media |
| [GITHUB_AND_LINKEDIN.md](Documentation/GITHUB_AND_LINKEDIN.md) | Repository setup and a post template |

## Known limitations

- The environment is built from primitives; there are no imported 3D models or animated characters (the supervisor and senior analyst appear as dialogue).
- Audio is synthesised placeholder sound. Drop real clips into `Assets/Resources/Audio/` named after each `SoundId` to replace them.
- Credits show a placeholder name: edit `DeveloperName` in `Assets/Scripts/UI/MainMenuController.cs`.
- Visual layout has been designed for 1920x1080 and scales with the canvas scaler, but other resolutions still need a visual check.

## Repository layout

```
Assets/Scripts/{Core,Player,Missions,Investigation,Evidence,Security,UI,SaveSystem,World}
Assets/Editor            generators and setup tools
Assets/Tests/EditMode    unit tests
Documentation/           design, technical docs, guides
```

Unity generates `.meta` files on first open. Commit them with the project.
