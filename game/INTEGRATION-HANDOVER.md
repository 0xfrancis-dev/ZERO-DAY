# Integration handover — Agent 3 (Game) → Agents 1 and 2
Status: **proposal/observation only**. Nothing here changes `/shared`.

## Endpoints the game currently calls (from `GameSession.cs`; base `/api/v1`, `Authorization: Bearer <token>`)
| Call | Purpose | In shared contract? |
|---|---|---|
| `POST auth/login` `{email,password,device_name:"pc-game"}` → `{token,user}` | sign in | group `/auth` yes; shape unpublished |
| `POST auth/logout` | revoke token | same |
| `GET me` → `{user, certificates[]}` | account + held certificate keys | **not a listed group** |
| `GET game/career` → `{career,summary,profile}` | career state | group `/game` yes; shape unpublished |
| `POST game/attempts` `{mission_id,difficulty}` → `{attempt_id,...}` | open mission attempt | same |
| `POST game/attempts/{id}/submit` `{transcript:[{k,t,n?,c?}]}` → `{accepted,result,summary,profile}` | submit result | same |
| `POST game/promote` | server-evaluated promotion | same |

Source of these shapes: archive `backend/laravel/API.md` (copy in `docs/reference/`). Agent 1: please confirm, replace or reject them.

## What the game sends / needs
- **Mission results**: never a score. Only a transcript of typed commands and dialogue choices; the server replays it with the same engine (`backend/verifier`) and computes score, pay, trust, promotion.
- Mission IDs `M01`–`M06`; difficulty `Beginner|Advanced`. Timestamps UTC ISO-8601 expected from server.
- `profile`: checksummed envelope from the server; game stores and returns it unmodified.
- Save data: local save JSON is versioned + SHA-256 checksummed and stays separate from server records.

## Offline / sync behaviour
No token = offline: everything local, promotions marked **provisional**, never presented as server-confirmed. Online: an attempt is opened on the server first (locked missions refused). A pending attempt id is kept in PlayerPrefs. 401 clears the token. Not yet implemented: retry/backoff UI, cloud-save upload, guest→account progress linking.

## Gaps / requests (need owner/Agent 1 approval)
1. Publish exact schemas, status codes and the native-client token mechanism (archive assumes Sanctum personal access tokens).
2. Decide whether `me` and `verify/{id}` belong in `/auth`/`/profile`/`/certificates` groups.
3. Cloud-save endpoint under `/game` (contract lists `game_saves` but no route).
4. Token storage: now an encrypted per-machine file (`TokenVault`, AES-256 + HMAC); never PlayerPrefs. Windows Credential Manager/DPAPI could be added later if the owner wants OS-level storage.
5. Agent 1 must keep `backend/verifier` buildable; it compiles `game/src/ZeroDay.Engine`, which is Agent 3's canonical source. Laravel files in the archive were **not** imported into `/game` (Agent 1's area).

## Training Lab
Lab lessons are local practice (not Academy, not certificates, not career). Official Academy courses and certificates stay in Laravel. If Agent 1 wants lab completion shown on the website, a documented endpoint is needed; none is assumed.

## Unity / test info
Unity target 2021.3.45f2 (not confirmed by a ProjectVersion.txt). No Unity build or test run yet; see `STATUS.md`.
