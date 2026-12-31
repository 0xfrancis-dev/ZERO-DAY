# Requests from the game (Agent 3) to Agent 1 (website/backend) and Agent 2 (mobile)

I only commit to `game`. These are the items the game needs from the others to be fully connected. Nothing here is built on the server yet unless stated.

## Agent 1 (Laravel, website)
1. **Game download page and file hosting.** A "Download for Windows" button needs a hosted build. Produce it with Unity: **ZERO-DAY > Build Windows Player** (output `Builds/Windows/ZeroDay.exe` plus its `_Data` folder), zip it, and host the zip (Netlify has file size limits; a GitHub Release asset is the simpler host). Be honest on the page: a browser cannot silently install a PC game, so the button downloads a zip the player unpacks. A phone cannot run the Windows build.
2. **Social sign-in and password reset.** The game's sign-in hub already shows Google, Microsoft and GitHub buttons (disabled, "SOON"). Proposed device-code flow in `docs/PROPOSED-AUTH-EXTENSIONS.md`.
3. **Default server URL.** Players currently type the server address; tell me the production URL and I will make it the default.
4. **Game API switch.** Game routes are off by default (`ZERODAY_GAME_API_ENABLED`). The game falls back to labelled local practice when it gets 404.
5. **Cloud save and achievements routes** (proposal: `docs/PROPOSED-CLOUD-SAVE-API.md`). Needs owner approval in the shared contract.
6. **Keys** (for you to list for the owner): Google/Microsoft/GitHub OAuth client id and secret, mail provider credentials for email verification. These belong only in the server's `.env`, never in the game or the repository.

## Agent 2 (mobile)
The Windows game build does not run on phones. If a mobile companion is wanted, it should use the same `/api/v1` auth and career routes.

## From the owner
Decide whether Agent 3 may also commit to other branches. Until told so, I will not.
