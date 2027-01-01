# Game status (Agent 3)
Last updated: 31 Dec 2026. Environment: Linux container, **.NET SDK 8.0.134**. **Unity is NOT available here** (not installed, download blocked), so **no Unity compile, scene build, play test or player build has been run.** The game is therefore **not verified as a complete, playable product**.

## Verified by running
| Check | Result |
|---|---|
| `tests/ZeroDay.Engine.Tests` (`dotnet run`) | **110 passed, 0 failed** (86 original + 24 new) |
| `tools/UnityApiStubCheck` (`dotnet build`): all 86 Unity-side scripts vs hand-written API stubs | 0 errors, 0 warnings. Catches typos and wrong engine calls (it found a real missing `using`), but **not** real Unity behaviour or signatures the stubs got wrong |
| Verifier and console builds | 0 errors, 0 warnings |
| `sh tools/check-sync.sh` | Unity engine copy identical to `src/ZeroDay.Engine` |
| `Packages/manifest.json` | valid JSON (package resolution not tested) |

## Built (code complete, tested where engine logic; Unity parts compile-checked only)
- Engine: sandboxed Python (`python`), simulated PowerShell (11 cmdlets), Training Lab (9 lessons: Linux 3, PowerShell 2, Networking 1, Python 3; every lesson has a test that plays its real solution), objective teaching notes.
- Characters: Daniel Carter (Systems Administrator) and GHOST (terminal presence) with dialogue in every mission; no trust/story/grading effects; GHOST never reveals an identity (tested).
- Achievements: 17 local badges derived from real progress (unofficial; platform owns official ones). Toast + sound on unlock.
- Cloud save: full client flow and conflict logic (tested: integrity, versions, never overwrites silently). **Disabled** (`GameConfig.CloudSaveApproved=false`) because no server route exists; proposal in `docs/PROPOSED-CLOUD-SAVE-API.md`.
- Secure token storage (AES-256 + HMAC, per machine); plaintext PlayerPrefs token removed and wiped.
- Audio: all sounds generated from maths (`ToneSynth`, tested) + ambient hum + UI sounds + volume setting. No audio files.
- Animation: breathing/sway/turn-to-face NPCs, sliding doors, flickering GHOST screen; "Reduce motion" setting.
- World (scene builder): SOC, corridor, atrium (reception, Daniel), night plaza with towers/fountain/lamps, server room with racks and GHOST's screen; area-name banners.
- Backend alignment: routes now follow Agent 1's `ROUTE-MAPPING.md` via `ApiRoutes.cs`; when the server's game service is off (404, its default) the game plays as clearly-labelled local practice.
- Unity project files: `ProjectSettings/ProjectVersion.txt` (2021.3.45f2), `Packages/manifest.json`, input-backend check, `ZERO-DAY > Build SOC Scene`, `ZERO-DAY > Build Windows Player`, and a command-line build entry point.
- **Front end (26 Dec), replaces the IMGUI start menu**, drawn from code with uGUI: splash cards, first-launch notice, loading screen (real progress, rotating tips, "press any key"), animated title screen (grid, light beams, drifting nodes, glitching logo, vignette, scanlines), main menu with keyboard and mouse, operative card and next-assignment tile, **sign in**, **create account** (live password-strength meter, inline validation), account, assignments (6 cards), Training Lab (4 tracks), badges, settings (gameplay, three volume sliders, reset with confirm), credits, in-game pause menu. Flow, form rules, tips and splash timing are engine logic with tests.
- **Layout redo (31 Dec, after the owner's first Unity run):** the game name is removed from the lobby. After loading there is a **sign-in hub** (Guest / Sign in / Create account, then Google / Microsoft / GitHub disabled, terms link) like a shooter's login screen, then a **lobby**: profile chip with progress bar, credit and badge chips, quick buttons top-right, left tiles (next assignment, Training Lab, Assignments, Profile), a right-hand vertical mode list with diamond markers, status bar, big DEPLOY button. The account screen is now a "Player Profile" with tabs. Not seen on screen by me; layout may need tuning. There is no hero character in the lobby centre (would need a 3D render in the UI).
- **Social sign-in** (Google, Microsoft, GitHub) and **Forgot password** are visible but **disabled**: the server has no such routes. Proposal: `docs/PROPOSED-AUTH-EXTENSIONS.md`.
- Registration through Agent 1's existing `auth/register`.
- **Music**: three original procedural loops (menu, investigation, tension), about 30 s each, seamless, crossfaded. **Voice**: per-character speech blips (distinct pitch and timbre) that play with each dialogue line. Both are tested for range, determinism and loop seam.
- **Characters**: Maya, Elias, Director Shaw, Daniel each have a distinct low-poly design (clothes, hair, glasses, headset, lanyard, tie, jacket); a hooded GHOST design exists in data but GHOST remains a screen presence. Idle animation (breathing, arm sway, head follows you).
- **City district** (about 140 x 150 m): avenue, three cross streets, zebra crossings, 40-60 seeded buildings with lit-window textures, street lights, moving cars that stop for you, walking pedestrians, fog while outside, invisible boundaries; reached through a new gate in the plaza's west wall. Layout is tested engine data (no overlaps, roads clear, inside bounds).
- Drop-in replacement for any generated audio or model: `docs/ASSET-OVERRIDES.md`.

## NOT verified / NOT done (be honest)
- **Never opened in Unity.** Expect some first-open fixes (e.g. an API detail the stubs mis-modelled, missing `ProjectSettings` assets Unity regenerates, scene layout tuning). The scene is generated by code; nobody has looked at it.
- **No player build exists.** `BuildScript` has never run.
- **Not real, and I will not call it real:** there is **no recorded music, no voice acting and no artist-made character models**. Music and effects are synthesised in code; "voices" are pitched blips, not speech; characters are low-poly figures built from simple shapes; the city is generated boxes with window textures. These are working stand-ins with a drop-in path for the real thing (`docs/ASSET-OVERRIDES.md`). I cannot record actors or sculpt models here.
- **The new UI, characters and city have never been seen on a screen.** I cannot say how they look, whether the layout fits every resolution, or that it compares with any commercial game. Expect spacing, font and colour tuning on first run. Text uses OS fonts (Bahnschrift on Windows 10+, with fallbacks).
- Not in the game: a vast open world (the world is the SOC, 4 connected areas and one city district), skeletal animation, localisation, gamepad support (the new UI is mouse and keyboard).
- UI quirks I know of: text boxes support typing, Backspace, paste and Tab but not moving the caret inside the text; mouse-wheel scrolling only (no drag bar).
- The server address must be typed on the sign-in screen until the owner supplies a default production URL.
- Daniel and GHOST exist and talk, but are not part of mission objectives or the ending logic (deliberately: no story or grading change without owner approval).
- Backend: Agent 1 states nothing has run yet and the game routes are off by default; **nothing was tested against a live Laravel**. Cloud save and official achievements have no server routes.
- No performance measurement on 4 GB hardware. No Unity PlayMode/EditMode tests.

## Next steps (need a machine with Unity 2021.3 LTS)
1. Open `game/unity` in Unity Hub, fix any compile errors, set Active Input Handling, run **ZERO-DAY > Build SOC Scene**, play through M01 and a lab lesson.
2. **ZERO-DAY > Build Windows Player**; record the result here.
3. With Agent 1: enable the game API on a dev server and test login, attempt, submit, promote end to end.
4. Owner decisions: cloud-save routes, official achievements, art/audio direction.
