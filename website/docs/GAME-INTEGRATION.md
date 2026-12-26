# Game integration (.NET verifier)

Owner decision 2026-12-25: the verifier integration is in scope. **Status: PHP side complete and lint-checked; the end-to-end round trip has NOT been run** (no `dotnet` where this was authored).

## What is authoritative
The C# engine (`ZeroDay.Verifier`) replays a player's transcript and decides score, pass, rank, promotion and balance. Laravel never recomputes these (no PHP copy of the rules). Laravel stores the verifier's signed profile envelope in `game_profiles` and mirrors its summary into columns (`rank_index`, `rank_provisional`, `balance`), plus `game_missions`, `promotion_history` and `salary_records`, written only from verifier answers.

## Setup on the server
1. Publish the verifier from the game project (`dotnet publish` of `ZeroDay.Verifier`) to e.g. `/opt/zeroday/` (Windows: any folder).
2. `.env`: `ZERODAY_GAME_API_ENABLED=true`, `ZERODAY_VERIFIER_COMMAND=dotnet|/opt/zeroday/ZeroDay.Verifier.dll`, `ZERODAY_VERIFIER_TIMEOUT=20`.
3. Run the round trip: `ZERODAY_VERIFIER_DLL=/opt/zeroday/ZeroDay.Verifier.dll php tests/Domain/run.php` (the skipped "PHP -> .NET round trip" test then runs), then `php artisan test`.
4. If the verifier is missing the game endpoints answer `503` and the rest of the site is unaffected.

## Not covered (needs engine changes in the game folder, not this one)
- `story_decisions` (contract table): the verifier summary does not expose story flags, so no table or endpoint exists. If the engine adds them to `summary`, add a table and one `syncSummary` line.
- The ladder in `database/seeders/Content/career-ladder.php` is a display copy of `CareerLadder.cs`; update both together.
- Mission titles in `GameService::MISSIONS` mirror the engine's six missions (M01-M06).
