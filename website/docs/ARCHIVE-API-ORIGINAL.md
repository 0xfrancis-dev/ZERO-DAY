# ZERO//DAY API v1

Base path `/api/v1`. JSON in, JSON out. Private routes need `Authorization: Bearer <token>`. Errors: `422` (validation or rule broken),
`401` (no/invalid token), `403` (not an admin), `404`, `429` (rate limited).

## Auth
| Method and path | Body | Notes |
|---|---|---|
| `POST /auth/register` | `name, email, password, password_confirmation, device_name?` | password: 10+ chars, letters and numbers. Returns `{token, user}` |
| `POST /auth/login` | `email, password, device_name?` | Same error for unknown email and wrong password |
| `POST /auth/logout` | | Revokes the current token |
| `GET /me` | | `{user, certificates:[programme keys currently held]}` |

## Game (the only way to change official progress)
| Method and path | Body | Result |
|---|---|---|
| `GET /game/career` | | `{career: "text", summary, profile}` |
| `POST /game/attempts` | `mission_id` (`M01`..), `difficulty` (`Beginner`/`Advanced`) | `201 {attempt_id, attempt_no, mission_id, profile, summary}`. 422 if the mission is locked. Opening a new attempt abandons the previous open one |
| `POST /game/attempts/{attempt_id}/submit` | `transcript: [{k:"cmd"\|"talk", t, n?, c?}]` (1..3000 entries, `t` <= 600 chars) | `200 {accepted:true, result:{passed,score,rating,feedback[]}, summary, profile}` or `422 {message}` and the attempt is closed |
| `POST /game/promote` | | `{message, summary, profile}` using the certificates the server holds |

Transcript entries: a command is `{"k":"cmd","t":"grep FAILED /var/log/auth.log"}`; a dialogue reply is
`{"k":"talk","n":"maya","c":1,"t":"Could I get a hint?"}` where `c` groups the replies of one conversation and `t` is the exact reply text.
**There is no field for a score, rank, balance or certificate**; any such field is ignored. `profile` is the engine's checksummed envelope: store it,
send it back unchanged, never edit it.

## Academy
| Method and path | Notes |
|---|---|
| `GET /academy/courses` | Published courses and their assessments |
| `GET /academy/assessments/{key}` | The paper. Correct answers are never included |
| `POST /academy/assessments/{key}/submit` | `{answers: {"<question id>": value}}` -> `{score_percent, passed, pass_percent, attempts_used, attempts_allowed, certificate}`. Per-question results are deliberately not returned |

## Certificates
| Method and path | Notes |
|---|---|
| `GET /certificates` | Your certificates, any status |
| `GET /verify/{publicId}` | **Public.** `{status: valid\|revoked\|superseded\|tampered\|unknown, valid, certificate?, disclaimer}`. 404 for unknown ids |
| `POST /admin/certificates/{publicId}/revoke` | Admin. `{reason}` |
| `POST /admin/certificates/{publicId}/reissue` | Admin. Old becomes `superseded`; new id and `version + 1` |
| `GET /admin/audit-log?limit=50` | Admin |
