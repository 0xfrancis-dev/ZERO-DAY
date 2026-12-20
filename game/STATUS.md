# Game status (Agent 3)
Basis: audit of `zeroday-engine.zip` (found on `main` as `zeroday-engine.zip`, not `zeroday-engine(5).zip`) on 20 Dec 2026, plus code inspection.
**Nothing below was compiled or run in this session**: the audit environment has no .NET SDK or Unity and cannot download them. "Present" means code exists, not that it passes.

## Done this milestone (verified by actually running it)
- Imported game-owned archive content into `/game` unchanged (byte-for-byte diff against the archive: identical).
- Canonical engine (`src/ZeroDay.Engine`) and Unity copy were **identical** at import (checked with `diff -r`).
- Replaced destructive sync scripts with non-destructive ones + drift checkers (`sync-unity.sh/.bat`, `check-sync.sh/.ps1`). Shell versions exercised: clean=exit 0, deliberate drift=exit 1, resync=exit 0. The `.bat`/`.ps1` versions were **not** run (no Windows/PowerShell here).

## Present in code, unverified
- Engine: parser (quotes, pipes, redirection, globbing), simulated filesystem + permissions, history/tab completion, Beginner/Advanced modes, six missions (M01–M06), scoring/evidence, dialogue + story state + endings, career ladder/promotion, versioned checksummed saves with `.bak` fallback, `ServerAuthority` transcript replay. ~6,100 lines.
- Unity shell (~1,190 lines): first-person controller, interactables, NPC dialogue UI (Maya, Elias, Director Shaw), workstation terminal UI, start menu, settings, `GameSession`, `BackendClient`, scene builder.
- Tests: archive reports 86 engine tests; **not rerun**.

## Partial
- Backend integration (archive endpoints: login, `me`, `game/career`, `game/attempts`, submit, promote). Offline mode exists with provisional promotions. Not tested against a live Laravel.
- Unity project: scripts only; no scenes, ProjectSettings or package manifest committed.
- Characters: Daniel Carter and GHOST appear in missions/dialogue text; only Maya, Elias and Director Shaw are physical NPCs in the scene builder.

## Missing / not evidenced
- Open-world exploration beyond the single SOC room; audio/art polish; cloud-save sync; account linking for guest progress; token expiry UX beyond clearing on 401; Unity build; performance measurements on 4 GB hardware.

## Blocked
- **Cross-agent**: the shared contract lists route *groups* only; Agent 1 has not published exact endpoints. Archive endpoints are treated as unconfirmed.
- **Environment**: .NET SDK/Unity unavailable here, so no tests or builds could run.
- No `PROJECT-STATUS.md` edits made (owner-controlled).

## Next milestones (proposed, no design/story change)
1. On a machine with .NET 8: run tests, console, verifier; record results here.
2. Build a real Unity project from the scripts; commit `ProjectSettings` + `Packages/manifest.json` + scene; record a build.
3. Align `BackendClient`/`GameSession` to Agent 1's published endpoints; add timeout/retry/expiry UI states.
4. Cloud-save metadata once a contract endpoint exists.
