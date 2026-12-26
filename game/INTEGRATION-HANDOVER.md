# Integration handover — Agent 3 (Game) → Agents 1 and 2
Status: **proposal/observation only**. Nothing here changes `/shared`.

## Endpoints the game calls (from `ApiRoutes.cs`; base `/api/v1`, `Authorization: Bearer <token>`)
Aligned on 24 Dec 2026 with Agent 1's `website/docs/ROUTE-MAPPING.md` (read from the `website` branch; Agent 1 states none of it has run anywhere yet).
| Call | Purpose | Server status per Agent 1 |
|---|---|---|
| `POST auth/login` `{email,password,device_name}` -> `{token,user}` | sign in | implemented |
| `POST auth/logout` | revoke token | implemented |
| `GET auth/me` -> `{user, certificates[]}` | account + held certificate keys | implemented (also `GET profile`) |
| `GET career` -> `{career,summary,profile}` | career state | **disabled by default (404)**, needs `ZERODAY_GAME_API_ENABLED=true` |
| `POST game/attempts` `{mission_id,difficulty}` | open mission attempt | same |
| `POST game/attempts/{id}/submit` `{transcript:[{k,t,n?,c?}]}` | submit result | same |
| `POST career/promote` | server-evaluated promotion | same |

Game behaviour when the game service is off (404): the attempt is **local practice**, the terminal says so, nothing is recorded and promotions stay provisional. Never presented as official.
Cloud save and official achievements: **no server routes exist**; see `docs/PROPOSED-CLOUD-SAVE-API.md` (client is built but disabled).

## What the game sends / needs
- **Mission results**: never a score. Only a transcript of typed commands and dialogue choices; the server replays it with the same engine (`backend/verifier`) and computes score, pay, trust, promotion.
- Mission IDs `M01`–`M06`; difficulty `Beginner|Advanced`. Timestamps UTC ISO-8601 expected from server.
- `profile`: checksummed envelope from the server; game stores and returns it unmodified.
- Save data: local save JSON is versioned + SHA-256 checksummed and stays separate from server records.

## Offline / sync behaviour
No token = offline: everything local, promotions marked **provisional**, never presented as server-confirmed. Online: an attempt is opened on the server first (locked missions refused). A pending attempt id is kept in PlayerPrefs. 401 clears the token. Not yet implemented: retry/backoff UI, cloud-save upload, guest→account progress linking.

## Gaps / requests (need owner/Agent 1 approval)
1. Enable and document the game routes (`ZERODAY_GAME_API_ENABLED`) and the .NET verifier, which compiles `game/src/ZeroDay.Engine` (Agent 3's canonical source). Mission IDs `M01`-`M06` are used as-is.
2. Cloud-save routes: see the proposal. Official achievements route/table: needed.
3. New engine content is additive and replay-safe: characters `daniel` and `ghost` (dialogue only, no trust/flag effects), Training Lab (`LAB:` ids, never accepted as campaign missions).
4. Token storage is an encrypted per-machine file (`TokenVault`), never PlayerPrefs.

## Training Lab
Lab lessons are local practice (not Academy, not certificates, not career). Official Academy courses and certificates stay in Laravel. If Agent 1 wants lab completion shown on the website, a documented endpoint is needed; none is assumed.

## Unity / test info
Unity target 2021.3.45f2 (not confirmed by a ProjectVersion.txt). No Unity build or test run yet; see `STATUS.md`.


## Front end and account screens (added 26 Dec)
- Sign-in uses `auth/login`. **Registration** now uses `auth/register` with `name`, `email`, `password`, `password_confirmation` and `device_name` (`pc-game`); the returned token is stored encrypted exactly like a sign-in token. Server validation messages are shown to the player (first message).
- Client-side checks (`FormValidation`, tested) mirror Agent 1's rules for instant feedback only. If the server's rules change, update `FormValidation.cs`.
- **Social sign-in and password reset are shown as disabled and call nothing.** Proposal for Agent 1/owner: `docs/PROPOSED-AUTH-EXTENSIONS.md` (device-code handoff, `auth/forgot-password`).
- Server address: the player types it on the sign-in or register screen (https required except localhost). **A default production URL is needed from the owner** so players do not have to type it.
