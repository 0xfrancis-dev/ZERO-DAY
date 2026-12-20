# ZERO//DAY backend: how certificates, scores and promotions are made trustworthy

## The problem
The game runs on the player's PC. A cheater could edit it, or send the server a made-up request saying "I scored 100 and I am
Security Operations Manager". Your design says that must be impossible: *the game and mobile clients must not be able to
award themselves official credentials or promotions.*

## The design
```
 Unity game ──(transcript of what the player DID)──▶ Laravel API ──(JSON on stdin)──▶ ZeroDay.Verifier (.NET)
                                                       │  stores whatever the verifier computes            │
                                                       ▼                                                   ▼
                                  users, certificates, attempts, audit log        the SAME deterministic engine as the game:
                                  (SQLite now, PostgreSQL later)                  replays commands + dialogue choices, grades,
                                                                                  pays, commits story, evaluates promotion
```
* The client never sends a score, rank, balance or certificate. It sends a **transcript**: the commands it typed and the dialogue
  replies it chose. The server replays them on its own copy of the engine and computes everything itself.
* **One source of truth.** The grading, pay, trust and promotion rules live only in the C# engine (`src/ZeroDay.Engine`). The
  verifier is that engine behind a JSON door, so game and server cannot drift apart. Laravel only handles accounts, storage,
  academy assessments, certificates and the HTTP API.
* **Certificates** are signed with Ed25519. Editing a database row by hand makes it verify as `tampered`. Public ids are
  unguessable (80 random bits). Verification always carries the honesty disclaimer: these are platform-issued learning credentials,
  not government-recognised or externally accredited qualifications.
* **Promotions** use the certificates the *server* holds. A server-granted promotion is confirmed (not provisional).

### What this prevents, and what it cannot
Prevents: fabricated scores, ranks, pay, certificates and promotions; replaying an attempt; submitting out of order; skipping locked missions;
tampering with a stored profile (checksummed); reading assessment answers from the API.
Cannot prevent: a player who already knows the answers and sends a perfect, valid transcript (a walkthrough). That is true of every
client-side game; the transcript still has to be a sequence of real, valid actions.

## What is in this folder
| Path | What |
|---|---|
| `verifier/ZeroDay.Verifier` | The .NET command-line host of the authoritative logic (compiles the engine sources directly) |
| `laravel/` | Files to drop into a current Laravel project (13, or 12 on PHP 8.2): migrations, models, services, controllers, routes, tests, seeder, config |
| `laravel/app/Domain` | Framework-free PHP (signing, ids, scoring, verifier client). **Tested here.** |
| `laravel/tests/Domain/run.php` | 44 dependency-free tests, including a real PHP to .NET round trip |
| `laravel/API.md` | Endpoint contract |

## Verification status (honest)
| Part | Status |
|---|---|
| Engine, server authority, replay, forgery rejection | **86 engine tests pass** (net8.0) |
| Verifier CLI | Built and exercised from PHP |
| PHP domain code (signer, ids, scorer, verifier client) | **44 tests pass** on PHP 8.3, including the round trip |
| Laravel controllers, services, migrations, routes | Pass `php -l` (syntax) only. **Never executed**: Composer/Packagist were unreachable where this was written. |
| `tests/Feature/*` (Laravel) | Written, **not run**. Expect to fix small things on first run; the logic they cover is thin and delegates to the tested code. |
| Website (Inertia/React), mobile app, Socialite login, email-verification wiring, certificate PDF/QR, admin UI | **Not built** |
