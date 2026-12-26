# Proposed auth extensions: social sign-in and password reset

Status: **PROPOSAL for the owner and Agent 1. Nothing here exists on the server and the game calls none of it.**
The game's sign-in screen shows Google, Microsoft and GitHub buttons as disabled ("SOON") and a "Forgot password?" link that only explains it is unavailable. This document says what the server would need so those can be turned on.

## What exists today (Agent 1, `website` branch)
`POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/logout`, `GET /api/v1/auth/me`. Email and password only, Sanctum bearer tokens. The game uses all four.
Register rules (the game mirrors them for instant feedback; the server stays the authority): name 2-80, email valid and at most 190, password at least 10 with letters and numbers and a matching `password_confirmation`, optional `device_name` (max 60).

## Why social sign-in cannot be a game-only change
OAuth needs a registered application per provider (client id and secret, held only on the server) and a redirect. A desktop game must not hold a client secret. The safe pattern is a **device-code style handoff through the website**:

1. Game calls `POST /api/v1/auth/device` -> `{ device_code, user_code, verification_url, expires_in, interval }`.
2. Game shows the short `user_code` and opens `verification_url` in the player's browser.
3. On the website the player signs in with email or a social provider (Laravel Socialite) and approves the code.
4. Game polls `POST /api/v1/auth/device/token` with `device_code` until it receives `{ token, user }` (same shape as login) or `authorization_pending` / `expired`.

Benefits: no secret in the game, no embedded browser, the same flow works for any future provider, and the token is stored exactly as today (encrypted by `TokenVault`).

## Password reset
`POST /api/v1/auth/forgot-password` `{ email }` always answers 202 with the same text (no account probing), and the reset itself happens on a website page. The game only needs the first call.

## Decisions needed
- Which providers (the buttons currently say Google, Microsoft, GitHub).
- Whether the device-code flow is acceptable, or the owner prefers email and password only.
- Rate limits for the two new unauthenticated routes.

## Game work once approved
Add the two routes to `ApiRoutes.cs`, a "Continue with ..." code screen, and enable the buttons. Roughly one screen and one coroutine; the buttons, layout and error handling already exist.
