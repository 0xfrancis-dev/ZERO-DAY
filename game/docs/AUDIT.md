# Source audit (20 Dec 2026)
- Archive: `zeroday-engine.zip` on `main` root (147 files). The `game` branch did not contain it; read via `git show main:zeroday-engine.zip`. Original left untouched.
- Archive top folder: `zeroday-game/`. Stray empty directories named `{src...` (a shell brace-expansion leftover) (shell brace-expansion leftover) exists in the archive; **not imported**.
- Imported to `/game`: `src/`, `tests/`, `tools/`, `unity/`, `backend/verifier/`; reference docs to `docs/reference/`. Not imported: `backend/laravel/` (Agent 1).
- Duplicates: `unity/Assets/Scripts/Engine` mirrors `src/ZeroDay.Engine` except `.csproj` (Unity doesn't need it). Identical at import.
- Verifier and tests reference canonical sources by relative path (`..\..\..\src\ZeroDay.Engine\**\*.cs`); paths still resolve in the `/game` layout.
- Risks: no `.meta` files/scenes committed yet (good: nothing to break), but original sync script deleted the engine folder (would orphan GUIDs) — replaced. `SocSceneBuilder` regenerates the scene, so scene edits made by hand can be overwritten on rebuild.
- Unrun: .NET tests, console, verifier, UnityApiStubCheck, any Unity build.
