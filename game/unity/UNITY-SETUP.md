# ZERO//DAY - Unity shell setup (Windows, low-memory friendly)

This folder contains only `Assets/Scripts`. You create the Unity project, drop the scripts in, and one
menu click builds the whole scene. **No art, audio or scene files are needed.**

## 1. Create the project (about 10 minutes)

1. This guide targets **Unity 2021.3 LTS (tested target: 2021.3.45f2)**. Newer versions also work, but 2021.3 is lighter on a 4 GB machine.
   If you installed it with Unity Hub, make sure only **Windows Build Support (Mono)** is ticked for modules.
   Do NOT add Android, iOS, WebGL or IL2CPP modules; they cost gigabytes and RAM you do not have.
2. Hub > New project > template **3D** (the plain built-in render pipeline; shown as "3D Core" or "3D" depending on the Hub).
   It is the lightest option, and the scene builder automatically uses the Standard shader. A URP template also works.
   Name it `ZeroDay`, keep it on an SSD if you can.
3. Wait for the editor to open, then **Window > Package Manager > Unity Registry > Input System > Install**.
   In 2021.3 this installs version 1.7.x, which is the one this project expects. Accept the "enable new input backend / restart editor" prompt.
4. **Edit > Project Settings > Player > Other Settings > Active Input Handling = Input System Package (New)** (or *Both*). Restart if asked.

## 2. Add the scripts

1. Close Unity (saves RAM while copying).
2. Copy this folder's `Assets/Scripts` into your project's `Assets` folder, so you have `Assets/Scripts/Game`, `Assets/Scripts/Editor` and `Assets/Scripts/Engine`.
3. Reopen the project and wait for compilation. The Console (Ctrl+Shift+C) should show **no red errors**.

## 3. Build the scene and play

1. Menu **ZERO-DAY > Build SOC Scene** > Build.
2. Press **Play**. The start menu appears. Type your name, pick **Beginner** or **Advanced**, then an assignment.
   Missions unlock in order (M01 to M06): pass one to unlock the next. Passing earns salary credits; replays are practice.
3. Walk to the desk in front of you, look at the monitor, press **E** to sit, and use the terminal.
4. Three colleagues stand in the room. **Maya Okafor** (left), **Elias Reed** (right) and **Director Evelyn Shaw** (back right corner): look at one and press **E** to talk.
   Whoever leads the current mission briefs you and debriefs you after your report. They react to your real progress,
   hints, evidence and report, and their trust in you (shown in the side panel) goes up or down with your choices.
   Try asking Maya whether Daniel did it before you have read the badge log, then again after.

**Updating from an earlier version:** replace the whole `Assets/Scripts` folder (it gained `Engine/Server`, `Game/BackendClient.cs`, a new `GameSession` and
start menu), then run **ZERO-DAY > Build SOC Scene** again. That rebuilds the room with the colleagues in it.
Your old mission autosave still loads, but it is not part of the new career (no pay or unlocks). Start an assignment from the menu to begin the career.

## Controls

| Key | Action |
|---|---|
| W A S D / mouse | move / look |
| Shift | run |
| C or Ctrl | crouch |
| E | interact: sit at the workstation, or talk to a colleague |
| Esc | stand up (when seated) / leave a conversation / open the menu (when walking) |
| 1-9, or Up/Down then Enter | choose a dialogue reply |
| Tab | complete a command or path (press twice to list options) |
| Up / Down | command history |
| Left / Right / Home / End / Delete | edit the line |
| PageUp / PageDown / mouse wheel | scroll back |
| Ctrl+L / Ctrl+C / Ctrl+V | clear screen / cancel line / paste |

In the terminal, type **`career`** for your rank, pay, mission results and exactly what you still need for the next promotion,
and `career promote` when you meet it. Promotion needs Academy certificates, passed missions, score, trust and clean conduct.
Because the Academy backend does not exist yet, certificates cannot be verified: the menu has a clearly labelled **DEVELOPER** toggle
that pretends you hold them, and any promotion is marked **provisional**.

The right-hand panel of the terminal shows your objectives, rank, balance and trust. Progress autosaves after every command
(in Unity's persistent data folder, `saves/autosave.zdsave`) and "Continue" restores it.

## Optional: play online (official progress)
The menu has an **Account** section. With a server running (`backend/README.md`), enter its address (must be `https://`, or `http://localhost` while
developing), your email and password, and **Sign in**. Online, the game never decides official progress: it opens each attempt on the server, and when you
file your report it uploads a transcript of what you did, the server replays it and sends back your verified record. Promotions are requested from the server
and use the certificates it holds. Offline play still works without an account. The sign-in token is kept in Unity's PlayerPrefs (not encrypted) and can be revoked on the server.
This online code has only been compile-checked against stubs, like the rest of the Unity scripts.

## Keeping 4 GB of RAM alive

- Close the browser and chat apps while Unity is open. Unity alone wants 2-3 GB.
- Windows: raise the page file (System > Advanced > Performance > Virtual memory) to 8-12 GB on the SSD.
- **Edit > Preferences > Asset Pipeline > Auto Refresh**: turn it off (in 2021.3 it is a checkbox), then press **Ctrl+R** after editing scripts.
  This stops constant recompiles.
- Turn off **Gizmos** in the Scene and Game views, keep only the Game view visible while playing, and use a small Game window.
- Use Unity's default **.NET Standard 2.1** API Compatibility Level (Project Settings > Player > Other Settings). The scripts need nothing more.
- Prefer Scripting Backend **Mono** (Project Settings > Player). Do not use IL2CPP until you ship.
- Build the website, mobile app and game one at a time, never together.

## When the engine changes

The engine lives in `src/ZeroDay.Engine` (tested outside Unity). After changing it, run `tools\sync-unity.bat`
(or `tools/sync-unity.sh`) to refresh `unity/Assets/Scripts/Engine`, then press Ctrl+R in Unity.

## Troubleshooting

| Symptom | Fix |
|---|---|
| Red compile errors | Copy the **first** error line and send it to me (include the Unity version, 2021.3.45f2). |
| "Assembly has reference to non-existent assembly" | The Input System package is not installed yet (step 1.3). Install it and wait for the recompile. |
| Everything pink | Materials were made for a different render pipeline than the project uses. Delete the `Assets/Materials` folder and run **ZERO-DAY > Build SOC Scene** again. |
| Keys do nothing | Step 1.4: Active Input Handling must be *Input System Package* or *Both*. |
| Terminal text misaligned | The monospace font was not found; Consolas ships with Windows, so this is rare. Tell me your OS. |
| `ZERO-DAY` menu missing | Scripts failed to compile; fix the Console errors first. |

## What is verified, and what is not (honest status)

- The engine and the terminal view-model (line editing, history, Tab, scrollback, colour/escaping, objectives panel) are covered by **86 automated tests that pass** (including dialogue, story, the campaign, six missions and the server replay logic).
- The Unity scripts compile cleanly at C# 8 against **hand-written stubs** of the Unity API (`tools/UnityApiStubCheck`).
  That catches mistakes in our own code, but **it has not been run inside the real Unity editor**. Treat the first run as a
  test: if something fails, send me the Console message and I will fix it.
- Not built yet: audio, proper character models/animation (the colleagues are simple capsule figures), voice acting, startup/splash/login sequence, elevators/doors,
  additional rooms, gamepad support, a proper (non-IMGUI) menu.
