# PROPOSAL (not approved, not in /shared): cloud-save API for the game
Status: **proposal for the owner and Agent 1.** The shared contract lists a `game_saves` entity and a `/game` route group but no cloud-save route, and Agent 1's handover says cloud-save endpoints do not exist. The game ships the client side **switched off** (`GameConfig.CloudSaveApproved = false`) so nothing depends on this until approved.

## What is stored
Only the in-progress mission autosave (the engine's checksummed `SaveGame` JSON). **Never** rank, pay, scores, certificates or achievements: Laravel owns those and the client must not be able to upload them. A downloaded save is validated by the engine (`SaveGame.Load`) before it replaces anything.

## Proposed routes (under `/api/v1`, Sanctum bearer token, inside the game-API flag)
| Method and path | Body | Result |
|---|---|---|
| `GET /game/cloud-save` | | `200 {save: {version, device_id, updated_at, checksum, payload}}` or `404` if none |
| `PUT /game/cloud-save` | `{version, device_id, updated_at, checksum, payload, base_version}` | `200 {save: {...new version}}`; `409 {message}` if `base_version` is older than the stored version; `422` if `checksum` != SHA-256(`payload`) |

Rules: server assigns `version` (+1 per accepted write); max payload size to be set by Agent 1 (autosaves are small); timestamps UTC ISO-8601; rate-limit writes; one slot per user to start. Client conflict policy (implemented and tested in `CloudSaveSync`): if both sides changed, nothing is overwritten until the player chooses.

## Achievements
The game shows **local, unofficial badges** derived from real progress. Official achievements need a Laravel route and table (`achievements` is listed in the contract without a schema). No endpoint is assumed.

## To enable
1. Owner approves routes. 2. Agent 1 implements and documents them. 3. Flip `GameConfig.CloudSaveApproved` and adjust `GameConfig.CloudSavePath`. 4. Test against a live server.
