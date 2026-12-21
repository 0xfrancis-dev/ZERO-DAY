# Phone test checklist (development server only)

Rules: use a **development** Laravel server and a **throwaway** test account. No production data, no real credentials, no personal passwords.
Run one heavy process at a time (Laravel or Expo, not Unity and a build at once) on a 4 GB laptop.

## A. How to get the app on the phone

**iPhone:** use `IPHONE-DEV-GUIDE.md` (Expo Go; the APK path below is Android only).

**Path 1 (recommended): Expo Go dev server.** No build needed.
```powershell
cd mobile-app
npm install
npx expo install --fix
Copy-Item .env.example .env      # set EXPO_PUBLIC_API_BASE_URL=http://<PC LAN IP>:8000
npx expo start --clear
```
Scan the QR with Expo Go (same Wi-Fi). `--clear` makes sure the new `.env` is picked up.

**Path 2: installable test APK (EAS cloud build).** Needs a free Expo account; not yet run by Agent 2.
1. Edit `eas.json` > `build.test.env.EXPO_PUBLIC_API_BASE_URL` to `http://<PC LAN IP>:8000`.
2. `npx eas login` then `npx eas build -p android --profile test`.
3. Install the APK from the link EAS prints.
The `test` profile (only) allows plain-HTTP traffic so the APK can reach a LAN server. `preview` and `production` do not, and need `https://`.

## B. Prepare the dev server (Agent 1 side)
```powershell
php artisan migrate
php artisan db:seed --class=AcademySeeder      # sample programmes + one SAMPLE assessment (placeholder content)
php artisan serve --host=0.0.0.0 --port=8000
```
Allow port 8000 on Windows Firewall (Private network). The archive seeder content is placeholder only; certificates earned in testing are test data.

## C. Test cases

Mark each **Pass / Fail** and attach a screenshot for every Fail.

| # | Area | Steps | Expected |
|---|---|---|---|
| 1 | Connection | Open app (signed out) > **Test server connection** | "ZERO//DAY API reachable" with ms. If not: message explains what to check |
| 2 | Wrong address | Temporarily set a wrong IP, restart | Connection check says unreachable; no crash |
| 3 | Register | Create account with a test email (e.g. `tester1@example.test`) and a throwaway 10+ char password | Lands on Home. Short/letters-only password is rejected with a clear message first |
| 4 | Duplicate email | Register the same email again (after sign-out) | Server error shown under the email field |
| 5 | Sign out / in | Profile > Sign out > sign in | Works; wrong password shows an error |
| 6 | Session restore | Close and reopen the app | Still signed in |
| 7 | Expired session | Revoke the token (delete from `personal_access_tokens` on the dev DB), then pull to refresh | Returned to sign-in, no crash |
| 8 | Academy list | Academy tab | Courses from the seeder, difficulty badges |
| 9 | Course detail | Open a course | Description, skills, assessment card, note that lessons are not available yet |
| 10 | Assessment | Open the SAMPLE assessment, leave one question blank, Submit | Blank question highlighted, nothing sent |
| 11 | Assessment fail | Answer wrongly, submit | Score %, "Not passed", attempts used; no per-question answers revealed |
| 12 | Cooldown | Submit again immediately | Server message about waiting (30 s default) is shown |
| 13 | Assessment pass | Wait, answer correctly (answers are in the seeder file) | "Passed", score, certificate notice |
| 14 | Certificates | Certificates tab | New certificate, status Valid, ID, issued date, disclaimer text |
| 15 | Verify (own) | Tap Verify another certificate, paste the certificate ID | Valid, holder, programme |
| 16 | Verify unknown | Enter `ZD-NOTREAL` | "Not found", no crash |
| 17 | Verify signed out | Sign out, use Verify a certificate on the sign-in screen | Works without login |
| 18 | Revoke | On the server, revoke it (admin endpoint), refresh | Status shows Revoked |
| 19 | Career | Career tab | Server data or the empty "No career record yet" message |
| 20 | Promotion | Request promotion review | Confirm dialog; server message shown whether granted or refused |
| 21 | Offline read | Open Academy and Certificates online, then enable airplane mode, reopen | Saved data with amber "Offline: showing saved data" banner |
| 22 | Offline write | Airplane mode, submit an assessment | Clear error, answers kept, **no** false "submitted" message |
| 23 | Back online | Disable airplane mode, pull down | Banner disappears, fresh data |
| 24 | Cache on sign-out | Sign out, sign in as a different test user, go offline | Previous user's data is **not** shown |
| 25 | Rotation/small phone | Rotate; use a small-screen phone if available | No cut-off buttons, scrolling works |
| 26 | Accessibility | Larger system font size; TalkBack on | Text readable; buttons announced with names |
| 27 | Startup | Cold start | Loading screen then content in a few seconds |

## C2. Approved additions (the server may not provide these yet)

On a server WITHOUT the new routes the expected result is a friendly "Not available yet" and the old basic course view. On a server WITH them, check the real behaviour.

| # | Area | Steps | Expected |
|---|---|---|---|
| 28 | Course detail fallback | Open a course on a server without course-detail | Basic view + note "Lessons ... not available yet"; assessments still work |
| 29 | Lessons | (new server) open a course > lesson | Headings, text, lists, code blocks (display only), callouts render; unknown blocks ignored |
| 30 | Complete lesson | Tap Mark lesson complete | "Progress saved on the server"; course % comes from the server |
| 31 | Complete twice | Complete the same lesson again (reload and retry) | "Already completed"; progress unchanged |
| 32 | Offline completion | Airplane mode > Mark complete | Badge/notice "Pending sync", not counted in the server % |
| 33 | Sync on reconnect | Turn airplane mode off, wait or tap Sync now | Pending clears; progress increases once (not twice) |
| 34 | Lost response | (server dev) complete a lesson while killing the connection after the server processed it, then retry | Same Idempotency-Key replayed; progress increases once |
| 35 | Sign-out clears queue | With a pending item, Sign out | Queue removed; signing in as another account shows no pending item |
| 36 | Expired token with pending item | Revoke the token, open app | Sign-in screen; after signing in as the SAME user the item syncs |
| 37 | Achievements | Home > Achievements | List, or "Not available yet" / "No achievements yet" |
| 38 | Portfolio | Home > Portfolio, toggle public | Switch changes only after server confirms; offline: toggle disabled |
| 39 | Notifications | Home > Notifications, tap one, Mark all read | Marked only after server confirms; Load more works |

## D. What to send back
For each failure: test number, a screenshot, phone model + Android version, Expo Go or APK, and any red error text. Do not include passwords or tokens in screenshots.
