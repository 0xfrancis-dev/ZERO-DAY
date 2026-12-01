# ZERO//DAY - Stage 2: Menu, SOC Scene, Player and UI

**Status: source generated, NOT compiled or run.** Static checks only (balanced braces, class/file names).

## First run (3 steps)

1. Delete the `com.unity.textmeshpro` line from `Packages/manifest.json` if it is still there (not needed; works offline).
2. Menu **ZERO-DAY > Setup Project (Run This First)**. This generates mission data, creates the materials in `Assets/Resources/Materials`, creates the `MainMenu` and `SOC` scenes, adds them to Build Settings and sets player settings.
3. With the `MainMenu` scene open, press **Play**.

Other menu items: *Create Materials*, *Create Scenes*, *Configure Player Settings*, *Build Windows Player* (outputs `Builds/Windows/ZERO-DAY.exe`).

## Controls

| Key | Action |
|---|---|
| W A S D | Move (Shift to sprint) |
| Mouse | Look |
| E | Interact (terminal, server racks) |
| Esc | Close terminal / pause menu / close dialog |
| L | Show or hide the event log (while in the terminal) |

## Game flow

Main Menu > mission starts in the SOC > briefing on the terminal > BEGIN SHIFT fires the alert > **INVESTIGATE** > review evidence (flag each item Suspicious or Benign) > run threat analysis > open decision console > execute BLOCK / ALLOW / ISOLATE > mission results (score, rating, feedback, debrief) > incident report (exportable) > next mission / replay / menu.

## Architecture added

- `UIFactory`, `ButtonFx`, `PanelFade`, `UIPulse`: the whole interface is generated in code (no prefab or font dependencies; built-in Arial and an OS monospace font). Hover glow, button scale, panel fades, pulsing alert highlight, title glow.
- `SOCUIManager` + `TerminalView` subclasses (Briefing, Dashboard, Investigation, Evidence, Analysis, Decision, Completion, Report). Only one view is visible at a time, so panels cannot overlap. The event log is a separate dock that toggles without blocking the dashboard.
- `PlayerController` (CharacterController, mouse-look, head bob), `PlayerInteraction` + reusable `Interactable`.
- `SOCEnvironmentBuilder` builds the room at runtime: dark navy shell, cyan lighting, workstation with three live monitors, five server racks whose LEDs change colour with system status, wall displays, furniture. `WorldMonitor` draws live dashboard, event log and network data on the monitors.
- `SceneTransitionManager` (fade) and `GameFlowManager` (menu, mission start, continue, replay).
- `MainMenuController`: New Game, Continue, Mission Selection (locked/available/completed, best score), Settings, Credits, Exit, with an animated fictional live feed.

## Known limitations / placeholders

- No 3D characters; the supervisor and senior analyst appear as dialogue in briefings and debriefs.
- Environment is built from primitives (no imported models). Replacing racks, desks and chairs with real models is a later polish step.
- Audio is synthesised placeholder tones.
- Credits show `YOUR NAME HERE`; edit `DeveloperName` in `MainMenuController.cs`.
- Pause-menu "Return to main menu" and settings dialogs do not stack perfectly with Esc if two modals are open at once.
- Resolution cycling uses the monitor's supported list; not tested on multi-monitor setups.
- Nothing here has been run, so layout spacing at 1920x1080 and other resolutions still needs your visual check.
