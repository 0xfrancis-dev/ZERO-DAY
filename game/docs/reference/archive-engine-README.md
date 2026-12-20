# ZERO//DAY: GHOST PROTOCOL - Terminal & Simulation Engine (Phase 3 complete, plus the authoritative backend)

The heart of the game: a sandboxed, state-driven terminal simulation written as a plain C# library
with **no Unity dependency**. It runs on a 4 GB machine without opening the Unity editor.

## What is in this drop

| Path | Purpose |
|---|---|
| `src/ZeroDay.Engine/Core` | Parser, virtual file system, permissions, session, simulation state, command infrastructure |
| `src/ZeroDay.Engine/Commands` | Built-in commands (Linux-style) and investigation commands |
| `src/ZeroDay.Engine/Missions` | Missions 1-6: *The Unknown Login*, *The Perfect Email*, *Silent Execution*, *The Blind Spot*, *The Insider*, *Ghost Protocol* |
| `src/ZeroDay.Engine/Persistence` | JSON reader/writer, versioned save format, mission catalog, file save store |
| `tests/ZeroDay.Engine.Tests` | Dependency-free test runner (86 tests) |
| `tools/ZeroDay.Console` | Playable text front-end to try the engine without Unity |
| `src/ZeroDay.Engine/Presentation` | Terminal view-model: line editing, history, Tab, scrollback, colours, objectives panel (Unity-free, tested) |
| `src/ZeroDay.Engine/Server` | `ServerAuthority`: replays a player's transcript and computes result, pay, story and promotion (JSON in, JSON out) |
| `backend/` | Authoritative backend: .NET verifier + Laravel API (certificates, academy, game). **Start with `backend/README.md`** |
| `src/ZeroDay.Engine/Campaign` | Career ladder, promotion rules, campaign manager (unlocks, story carry-over, pay), profile save |
| `src/ZeroDay.Engine/Narrative` | Story state (flags, trust), dialogue engine and the authored conversations for Maya and Elias |
| `unity/` | **Unity shell**: first-person controller, workstation, terminal UI, menu, one-click scene builder. Start with `unity/UNITY-SETUP.md` |
| `tools/sync-unity.bat` / `.sh` | Copies the engine into `unity/Assets/Scripts/Engine` after engine changes |
| `tools/UnityApiStubCheck` | Compiles the Unity scripts against stubs of the Unity API (no Unity needed) |

## Run it

Requires the .NET 8 SDK only.

```
cd tests/ZeroDay.Engine.Tests && dotnet run      # run the tests (exit code 1 on failure)
cd tools/ZeroDay.Console    && dotnet run -- M02 # play a mission: M01 to M06 (add "advanced" for Advanced mode)
```

Each project ships a `nuget.config` with no sources, so builds work offline and download nothing.

## What works now

- **Parser:** quotes, escapes, `$VAR`, `~`, globbing (`*`, `?`), pipes `|`, redirection `>` / `>>`, error reporting.
- **Simulated file system:** directories, files, owner/group/mode permissions, `root` bypass, read/write checks.
- **Commands:** `pwd cd ls cat grep head tail wc sort uniq cut echo env export history clear help whoami`
  plus investigation commands `alerts briefing status objectives hint evidence report`.
- **Beginner vs Advanced (same simulation):** Beginner adds plain-language `help`, "Did you mean...?" and tips after errors.
  Advanced gives terse help and no hand-holding.
- **Tab completion** for commands and paths, **command history**.
- **State-bound output:** commands read the active mission's data; reading files, collecting evidence and filing a report
  change `SimulationState`, which drives objectives and grading.
- **Mission 1:** 69-line auth log with a 44-attempt brute-force burst, a no-MFA 03:12 login, privileged file access,
  address reputation data, a device inventory and badge records. The correct verdict is *credentials compromised*;
  accusing the employee ("insider") fails the mission. Scoring: verdict 40, account 10, address 10, response 20, evidence 20.
- **Save / load:** `SaveGame.Save(session)` / `SaveGame.Load(json, out error)`. Stores only what changed from the mission's
  pristine file system (files you created or edited, cwd, variables, history, evidence, events, objectives, hints, filed report),
  so a fresh save is tiny. Format is versioned and carries a SHA-256 checksum; damaged, edited, wrong-version or unknown-mission
  saves are rejected with a clear message and never throw. `FileSaveStore` writes via a temp file and keeps the previous
  save as `<slot>.bak`; `SaveGame.LoadFromStore` falls back to it automatically. Slot names cannot escape the save folder.
  In the playground: `:save [slot]` and `:load [slot]`.
- **Mission 2 - The Perfect Email:** a convincing "password expires" phish lands in four inboxes next to a genuine IT notice.
  Tools: `headers` (header block only), `sha256sum` (real SHA-256 of simulated files), `intel` (threat-intel lookup),
  `urlcheck` (sandbox lookup; nothing is ever visited) and `quarantine` (moves mail out of the inbox inside the simulation).
  The player must prove the phish from SPF/DMARC failures and the look-alike domain, separate who is *actually compromised*
  (jlee submitted credentials, pnwosu enabled a macro) from who only clicked (tadeyemi) or reported (kbello), and contain it
  without quarantining the genuine notice. Grading: verdict 20, domain 15, users 25, response 15, containment 15, evidence 10.
- **Mission 3 - Silent Execution:** four simulated endpoints (two infected, one decoy, one clean). Tools: `ps --host H [--tree]`
  (process table and parent/child chain) and `edr hosts | preserve | isolate | release`. `edr preserve` writes a triage package
  into `/srv/evidence`; isolation is tracked and survives save/load. A harmless PC has a file with the SAME NAME as the malware
  but a different vendor-signed hash, so hunting by name gives a false positive and hunting by hash is correct
  (`grep <hash> /srv/edr/hosts/*/files.txt`). Isolating a healthy PC is penalised even if released; reimaging before preserving
  scores poorly. Grading: verdict 15, hosts 25, hash 10, C2 10, response 10, containment 15, preservation 5, evidence 10.
- **Mission 4 - The Blind Spot:** a generated 589-record edge capture hides a slow data theft among decoys. A host beacons to an
  unknown server every five minutes on port 8443, tunnels data through DNS, then uploads 48 MB, all through a legacy firewall rule
  (FW-117) that allows the port without logging. The loudest traffic (a 1 GB nightly backup) and a perfectly regular monitoring
  heartbeat are harmless and documented. Tools: `pcap summary|flows|beacons|list` (filters, size-class-aware beacon detection,
  jitter), `ss --host`, `ip addr --host`, and `netctl` (block, isolate, sinkhole, firewall rule disable, status). Blocking the
  backup, isolating DNS or disabling the web rule is penalised even if undone. Grading: verdict 10, host 15, server 15, timeline
  start 10, rule 10, response 10, containment 15, evidence 15. Elias leads.
- **Campaign and career:** `CampaignManager` runs the missions in order (pass one to unlock the next) and carries the story and trust
  forward. Each attempt plays on a copy of the story that is committed until the mission is first passed, so failing has lasting
  consequences, but replays are practice: no pay and no trust farming. Only a first pass pays (salary, +10% for a score of 90+).
  The six-rank ladder (Trainee to Security Operations Manager) needs Academy certificates AND passed missions AND average score
  AND colleague trust AND clean conduct. Conduct problems (an unsupported accusation, wiped evidence, a production outage) block
  promotion until redeemed by later good work. Money never affects promotion. Type `career` for the full record and `career promote`.
  **Offline promotions are explicitly PROVISIONAL**: certificates cannot be verified without the backend, so `IQualificationProvider`
  is a seam (`OfflineQualifications` for development, never authoritative). The profile saves separately (`profile` slot,
  checksummed, with backup) and a crash between a filed report and the profile save is recovered exactly once.
- **Mission 5 - The Insider:** three people look guilty; the records clear two and convict the third (Kemi Bello). Tools: `timeline`
  (merge logs by time, filter by person and window) and `iam` (preserve, suspend, revoke, status). The player must cross-check a badge
  log, a session log, a group-change log and the permissions file, clear Daniel Carter and Maya Okafor, and do it by the book. Accusing
  the wrong person sets a flag that matters again in the finale; suspending an innocent colleague is penalised even if undone. Elias leads.
- **Mission 6 - Ghost Protocol (finale):** the four incidents share one actor cluster (`pivot`), two of four partner organisations are
  genuinely affected (`notify`; false alarms cost), the insider handed over LANTERN's signing key, and the actor is the former LANTERN
  lead Idris Vale. Director Shaw wants LANTERN kept secret; the player chooses `lantern disclose | conceal | purge` (purging destroys the evidence archive).
  The case notes file adapts to your decisions in Missions 1-5 (`Personalize` hook). **Five endings** resolve from what you did, in
  this order: FALSE ACCUSATION (an innocent blamed, now or in Mission 5), GHOST WINS (failed finale), THE INSIDER (traitor caught, mastermind not named),
  PERFECT DEFENCE (everything right, 90+, disclosed, no collateral) and CONTROLLED COMPROMISE (anything else that passed). Director Shaw delivers the ending.
- **Authoritative server logic:** the game records a **transcript** (commands and dialogue replies). `ServerAuthority` replays it on its own copy of
  the deterministic engine and computes the result itself, so a client can never send a score, rank, pay or certificate. Tested: a replayed
  attempt gives a profile **byte-identical** to the client's; forged, repeated, out-of-order and malformed submissions are rejected.
  Cannot prevent a player scripting a perfect run from a walkthrough. See `backend/README.md`.
- **Globbing** now works in every path segment (`/srv/edr/hosts/*/files.txt`, `/var/*/auth.l?g`).
- **Report fields are per-mission:** `report` asks each mission for its own options (M01: `--account --ip`; M02: `--domain --users`; M03: `--hosts --hash --c2`; M04: `--host --c2 --start --rule`; M05: `--suspect --cleared --asset`; M06: `--ghost --insider --affected`).
- **Story and dialogue:** `StoryState` (player name, flags, per-character trust -5..+5) is saved with the game. Dialogue graphs
  are validated when built and every line can react to live state (objectives done, evidence, hints, whether you read the badge
  log, the filed report, story flags, trust). The mission's lead colleague briefs and debriefs (Maya: M01, M03; Elias: M02) and the
  other gives short trust-aware advice. Filing a report adjusts trust and sets flags (e.g. accusing Daniel without proof costs
  Maya 2 trust and changes her debrief; quarantining the genuine notice or wiping before preserving costs Elias's trust).
  `{hint}`, `{next}`, `{done}`, `{score}` and similar tokens are filled from the real state.
- **Safety:** there is no path from the terminal to the real OS, network or disk. Real commands (`bash`, `curl`, `rm`,
  `python3`...) simply do not exist and return "command not found" (covered by a test).

## Using it in Unity

See **`unity/UNITY-SETUP.md`** for the full walkthrough. In short: create a 3D project on Unity 2021.3 LTS (tested target 2021.3.45f2), install the
Input System package, copy `unity/Assets/Scripts` into the project, run **ZERO-DAY > Build SOC Scene**, press Play,
walk to the desk and press E. The Unity scripts are thin: all terminal behaviour lives in `TerminalViewModel` and
`TerminalSession`, which are tested outside Unity.

## Design notes

- **Output convention:** command output has no trailing newline; line helpers live in `TextUtil`.
- **Adding a command:** `registry.Register(new DelegateCommand(name, category, summary, usage, beginnerHelp, (ctx, args) => ...))`.
  Use `ctx.Stdin` for piped input and `ctx.Session.TryReadFile(...)` so permissions and events apply.
- **Adding a mission:** subclass `MissionDefinition` (file system, objectives, alerts, grading). No engine changes needed.
- **Backend seam (planned):** the engine knows nothing about Laravel. Scores and mission results will be handed to an
  `IMissionResultSink` implementation; the server stays authoritative for promotions and certificates.

## Known limitations (honest list)

- Only six missions exist; the Incident Response Specialist rank needs 8 and the top rank needs 12, so those ranks cannot be earned yet. No Windows/PowerShell, `ps`, `ip`, `ss`, `awk`, packet-analysis or Python layers yet.
- No `&&`, `;`, subshells, here-docs or stdin redirection (`<`). No brace expansion or `**`.
- Permissions model is owner/group/other with r/w/x; no ACLs, no `sudo`, no directory-traversal checks on parent paths.
- The save checksum detects corruption and casual edits only; a determined player can forge a local save. That is by design:
  official progress, certificates and promotions will be validated by the Laravel backend, never trusted from a local file.
- Guest-to-account save migration and cloud sync are not implemented yet (they need the backend). Planned rule: server wins
  unless the local save is newer and the player confirms.
- The Unity scripts compile against hand-written API stubs but have **not been run in the real Unity editor** (I cannot run Unity here).
  First run is a test; report any Console error. Not built yet in Unity: audio, character models and NPC dialogue, startup/login
  sequence, doors/elevators, more rooms, gamepad support, a polished (non-IMGUI) menu.
- Tests use a custom minimal runner (no xunit) so they run offline; migrating to xunit later is mechanical.
- The `netstandard2.1` engine project was **not** compiled in my sandbox (NuGet unreachable there). The same sources are
  compiled and tested on net8.0 via the test project. If `dotnet build` of `ZeroDay.Engine.csproj` complains on your
  machine, tell me the error; the code deliberately avoids anything beyond C# 8.

## Next steps

1. **Run the Laravel backend for real** (`backend/laravel/README.md`): install, migrate, run `php artisan test`, and fix what the first run reveals.
   The Laravel layer has only been syntax-checked; the logic underneath it is tested.
2. The website (Laravel + Inertia + React): landing page, dashboard, Academy lessons, certificate pages with QR and PDF, portfolio.
3. The mobile app (Expo) against the same API.
4. Real Academy content: the seeded assessment questions are placeholders.
5. Unity polish: startup/login flow, doors and more rooms, audio, real character models.
6. More missions (7-12) so the top ranks become earnable; salary spending (cosmetic only).
