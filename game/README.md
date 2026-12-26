# ZERO//DAY: GHOST PROTOCOL — Game (Agent 3)

Unity + C# first-person cybersecurity thriller with a **fictional, simulated** learning terminal.
Owner: Agent 3, branch `game`, folder `/game` only. Laravel (Agent 1) is the authority for identity, certificates and official progression.

## Layout
| Path | Purpose |
|---|---|
| `src/ZeroDay.Engine/` | **Canonical** engine (plain C#, no Unity dependency): parser, simulated filesystem, commands, 6 missions, narrative, campaign/career, saves, `ServerAuthority` |
| `unity/Assets/Scripts/Engine/` | **Generated copy** of the engine for Unity. Never edit by hand |
| `unity/Assets/Scripts/Game/` | Unity shell: first-person controller, interaction, NPC dialogue UI, workstation terminal UI, start menu, `GameSession`, `BackendClient` |
| `unity/Assets/Scripts/Editor/` | `SocSceneBuilder` (menu **ZERO-DAY > Build SOC Scene**) |
| `tests/ZeroDay.Engine.Tests/` | Dependency-free test runner |
| `tools/ZeroDay.Console/` | Playable text front-end for the engine (no Unity needed) |
| `tools/UnityApiStubCheck/` | Compiles Unity scripts against API stubs (no Unity needed) |
| `src/ZeroDay.Engine/Training/` | Training Lab lessons (Linux, PowerShell, networking, Python) |
| `backend/verifier/` | .NET host of the engine used by Laravel to replay/grade transcripts |
| `docs/reference/` | Archive docs kept for reference (not contract) |

## Engine source of truth (important)
Edit only `src/ZeroDay.Engine`. Then run:
- Windows: `tools\sync-unity.bat`
- macOS/Linux: `sh tools/sync-unity.sh`

Both copy the engine into Unity **without deleting the folder** (so Unity `.meta` GUIDs survive), remove stale files, and run the drift check.
Check only: `sh tools/check-sync.sh` or `powershell -File tools\check-sync.ps1` (exit code 1 on drift). Run it before every commit.
The tests and verifier compile `src/ZeroDay.Engine` directly, so they always use the canonical copy.

## Requirements
- .NET SDK 8 (tests, console, verifier). Each project has an offline `nuget.config`.
- Unity **2021.3 LTS (target 2021.3.45f2)** per `unity/UNITY-SETUP.md`. This repo holds only `Assets/Scripts`, **not** a full Unity project (no `ProjectSettings/` or `Packages/manifest.json` yet) — create the project, add the scripts, then use the scene builder. Required package: **Input System 1.7.x**; Active Input Handling = Input System (or Both).
- Low-memory notes: install only Windows Build Support (Mono); no Android/iOS/WebGL/IL2CPP modules.

## Commands
```
cd tests/ZeroDay.Engine.Tests && dotnet run          # engine tests
cd tools/UnityApiStubCheck && dotnet build           # compile Unity scripts against stubs
cd tools/ZeroDay.Console && dotnet run -- M01        # play a mission in text mode (M01..M06, add "advanced")
sh tools/check-sync.sh                               # engine/Unity drift check
```

## Open it in Unity
`game/unity` is a Unity project folder (Unity 2021.3.45f2 declared in `ProjectSettings/ProjectVersion.txt`; manifest pins Input System 1.7.0). In Unity Hub choose **Add project from disk** and pick `game/unity`. Set Active Input Handling to the Input System package, then **ZERO-DAY > Build SOC Scene**. This has not yet been opened in Unity by the author (see `STATUS.md`).

## Build steps
No Unity build has been produced or verified yet (Unity is not installed in the authoring environment). Planned steps on a Windows PC:
1. Open `game/unity` (see above; `unity/UNITY-SETUP.md` has the low-memory install notes).
2. Menu **ZERO-DAY > Build SOC Scene**, then Play to test.
3. Menu **ZERO-DAY > Build Windows Player** (output `Builds/Windows/ZeroDay.exe`), or from a command line:
   `Unity.exe -batchmode -nographics -quit -projectPath game/unity -executeMethod ZeroDay.EditorTools.BuildScript.BuildWindows -logFile build.log`
4. Record the result in `STATUS.md`.

## Safety
The terminal never executes host commands and never touches a network. All systems, hosts, logs and hashes are fictional data inside the engine.

## Backend
See `INTEGRATION-HANDOVER.md`. Do not put secrets in the build; the game stores only a revocable user token.

## Front end, audio and art
The menu is code-drawn uGUI (`FrontEnd*.cs`, `Ui*.cs`); its flow and validation logic live in the engine and are unit-tested. Music, sounds, voice blips, characters and the city are generated in code; see `docs/ASSET-OVERRIDES.md` to replace them with real recordings and models, and `docs/PROPOSED-AUTH-EXTENSIONS.md` for social sign-in.
