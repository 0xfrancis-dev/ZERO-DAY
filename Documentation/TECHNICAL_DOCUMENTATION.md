# ZERO//DAY: Technical Documentation

**Engine:** Unity 2021.3.45f2 LTS, built-in render pipeline, Standard shader. **Language:** C# (namespace `ZeroDay`). **Input:** legacy Input Manager. **UI:** uGUI generated entirely from code. **Packages:** only built-in modules, `com.unity.ugui` and `com.unity.test-framework`.

## 1. Assemblies

| Assembly | Folder | Purpose |
|---|---|---|
| `ZeroDay.Runtime` | `Assets/Scripts` | All game code |
| `ZeroDay.Editor` | `Assets/Editor` | Generators and setup menu items (Editor only) |
| `ZeroDay.Tests.EditMode` | `Assets/Tests/EditMode` | NUnit tests |

## 2. Startup

`GameBootstrap` runs before the first scene loads and creates one persistent object, `[ZeroDay Systems]`, carrying every manager. `GameManager.Initialize()` then performs an explicit ordered start-up: settings, save data, audio, mission database. Any scene can therefore be played directly in the Editor without Inspector wiring.

Scenes are tiny: `MainMenu` holds one `MainMenuController`; `SOC` holds one `SOCSceneController`. Each builds its own UI and world at runtime.

## 3. Systems

```
                         GameEvents (static event hub)
                                   ^   |
        publishes                  |   v                subscribes
 +--------------------+     +--------------+     +------------------+
 | MissionManager     |---->| managers     |---->| UI (SOCUIManager |
 | (orchestrates one  |     | Evidence     |     |  views, event    |
 |  mission)          |     | Investigation|     |  log, monitors)  |
 +--------------------+     | ThreatAnalysis|    +------------------+
        |                    | Decision     |
        v                    | Score        |
  MissionDatabase            | IncidentReport|
  (ScriptableObjects)        +--------------+
        |                           |
        v                           v
  MissionData / EvidenceData   SaveManager (progress.json)
```

| System | Responsibility |
|---|---|
| `GameManager` | Start-up order, game state, quit |
| `GameFlowManager` | Start mission, continue, return to menu |
| `SceneTransitionManager` | Fade and async scene load |
| `MissionManager` | Mission phases, timer, orchestration, `SubmitDecision` |
| `MissionDatabase`, `MissionData`, `EvidenceData` | Data-driven missions (ScriptableObjects) |
| `EvidenceManager` | Reviewed evidence and player classifications |
| `InvestigationManager` | Investigation gating and option availability |
| `ThreatAnalysisManager` + `ThreatAnalyzer` | Analysis from reviewed evidence |
| `SecurityDecisionManager` + `DecisionEvaluator` | Grades and applies the response |
| `ScoreManager` + `ScoreCalculator` | Score, rating, feedback |
| `IncidentReportManager` | Report generation and export |
| `SecurityEventLogger` | Timestamped, de-duplicated log |
| `SaveManager`, `SettingsManager`, `JsonFile` | Persistence |
| `AudioManager`, `PlaceholderAudio` | Music, effects, synthesised stand-ins |
| `SOCUIManager`, `TerminalView` subclasses | Terminal interface |
| `SOCEnvironmentBuilder`, `WorldMonitor`, `MaterialLibrary` | The 3D room |
| `PlayerController`, `PlayerInteraction`, `Interactable` | Player and interaction |

Decision-making logic (`ThreatAnalyzer`, `DecisionEvaluator`, `ScoreCalculator`) is deliberately pure C# with no scene dependencies, so it is unit-tested directly.

## 4. Mission flow

`MissionPhase` only moves forward within a mission:

`None > Briefing > AlertActive > Investigating > Analysed > Decided > Reported`

1. `StartMission(id)` resets all managers, clears the log, sets the SOC clock and enters **Briefing**.
2. `AcknowledgeBriefing()` jumps the clock to the alert's detection time, raises the alert, logs it and enters **AlertActive**.
3. `BeginInvestigation()` enters **Investigating** (from the INVESTIGATE button).
4. Reviewing and classifying evidence goes through `EvidenceManager`. `RunAnalysis()` enters **Analysed**.
5. `SubmitDecision(decision)` validates, grades, applies the dashboard outcome, scores, generates the report, saves, unlocks the next mission and enters **Reported**.

The mission timer and SOC clock run only between AlertActive and Analysed, and respect `Time.timeScale` (pausing stops them).

## 5. Events

`GameEvents` is a static hub. Subscribers must unsubscribe in `OnDisable` or `OnDestroy`; all events are cleared on entering Play Mode so domain-reload-disabled workflows stay clean.

`LogEntryAdded`, `LogCleared`, `MissionStarted`, `AlertRaised`, `InvestigationStarted`, `EvidenceReviewed`, `EvidenceFlagged`, `AnalysisCompleted`, `DecisionMade`, `MissionCompleted`, `PhaseChanged`, `DashboardChanged`, `ProgressChanged`, `SettingsChanged`, `GameStateChanged`.

## 6. Save data

Files live in `Application.persistentDataPath` (on Windows: `%USERPROFILE%\AppData\LocalLow\ZERO-DAY\ZERO-DAY\`).

| File | Content |
|---|---|
| `progress.json` | unlocked missions, per-mission best score, rating, attempts, completion, last played |
| `settings.json` | volumes, mouse sensitivity, quality, resolution, fullscreen |
| `Reports/*.txt` | exported incident reports |

`JsonFile.Write` writes to a temp file then swaps it in with `File.Replace`, keeping a `.bak` copy. `TryRead` falls back to the `.bak` if the main file is missing or corrupt. Settings are written when a settings screen closes and on quit or pause; progress is written on every meaningful change.

## 7. Data authoring

All five missions are generated by `Assets/Editor/MissionAssetGenerator.cs` (menu: **ZERO-DAY > Generate Mission Data**). It is idempotent: it updates existing assets in place. Output is in `Assets/ScriptableObjects/` plus `Assets/Resources/MissionDatabase.asset`. `MissionDatabase.Validate()` checks ids, titles, evidence counts, indicator counts and that every decision has an outcome (menu: **ZERO-DAY > Validate Mission Data**).

**Adding a mission:** add a `BuildMissionN()` method to the generator (copy an existing one), add it to the list in `Generate()`, run the menu item. The menu, scoring, progression and UI pick it up automatically. Alternatively create `MissionData` and `EvidenceData` assets by hand (`Assets > Create > ZERO-DAY`) and add them to the database.

## 8. UI approach

`UIFactory` builds canvases, panels, labels, buttons (with `ButtonFx` hover and click sounds), scroll views, sliders and modal dialogs. No prefabs, TextMeshPro or external fonts are needed. Canvases use `ScaleWithScreenSize` at 1920x1080 reference, match 0.5. Views derive from `TerminalView`; `SOCUIManager.Navigate(id)` hides the current view before showing the next, which guarantees non-overlapping panels. `PanelFade` provides transitions.

## 9. 3D environment

`SOCEnvironmentBuilder` creates the room from Unity primitives at runtime and applies materials through `MaterialLibrary`. Materials are real assets in `Assets/Resources/Materials` (created by **ZERO-DAY > Create Materials**) so their shaders are guaranteed to be in builds; a runtime fallback exists. Rack LEDs use a `MaterialPropertyBlock` to follow system status. `WorldMonitor` renders world-space canvases and refreshes twice a second.

## 10. Tests

`Assets/Tests/EditMode/CoreLogicTests.cs`, 14 tests: scoring (5), decision evaluation and threat analysis (6), save persistence including corrupt-file recovery (2), and generated mission-data validation (1). Run via **Window > General > Test Runner > EditMode**. The data-validation test is ignored until mission data has been generated.

## 11. Extending

- **Real audio:** put clips in `Assets/Resources/Audio/` named exactly like the `SoundId` (for example `ButtonClick.wav`).
- **Real 3D models:** replace the primitive builders in `SOCEnvironmentBuilder` with prefab instantiation; keep the `Interactable` components.
- **New decisions or evidence categories:** extend the enums in `Enums.cs`; `MissionDatabase.Validate()` will flag missing outcomes.

## 12. Known technical limitations

- Legacy Input Manager only; the new Input System is not used.
- Layout was authored for 1920x1080 and scales through the canvas scaler; unusual aspect ratios are untested.
- Environment lighting is real-time only (no baked lightmaps).
- The SOC scene is rebuilt from code on every load (fast, but not editable in the Scene view).
