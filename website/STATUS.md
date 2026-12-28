# Website / backend status (Agent 1)
Branch `website`. Updated 2026-12-26. Legend: **checked** = verified in the authoring environment; **written** = code exists but has NOT been executed there.

## What was actually run (authoring environment)
| Check | Command | Result |
|---|---|---|
| PHP syntax, all PHP files | `php -l` on app, routes, bootstrap, database, tests, config | no errors |
| Framework-free domain tests | `php tests/Domain/run.php` (PHP 8.3) | **91 passed, 0 failed, 1 skipped** (.NET round trip: no `dotnet` here) |
| QR encoder | decoded with OpenCV's QR reader for 54 sizes (v1-v10) | 53 decode; the 1 miss also failed on OpenCV's own reference encoder (detector quirk). A golden hash of the verified verification-URL matrix is in the domain tests |
| Certificate PDF | `qpdf --check`, rendered with `pdftoppm`, QR decoded **from the rendered page** back to the verification URL | passed |
| Seed content, Markdown renderer | domain tests; all 47 lesson bodies rendered safely | passed |
| Frontend build | `npm run build` | passed |

## NOT run by the author
`composer install`, `php artisan migrate`, `php artisan test` (every Laravel feature test, including `PlatformTest`), the PHP-to-.NET round trip, browser or visual checks of the pages, the C# engine tests, real Google/Facebook sign-in, real email delivery. Packagist was blocked in the authoring environment for the whole project. **Run `composer install && php artisan migrate:fresh --seed && php artisan test` and send me the failures.** Expect some: roughly 3,000 lines of Laravel code have only been syntax-checked.

## Implemented (written unless stated)
- **Identity:** session + CSRF website sign-in; Sanctum tokens for app/game; password recovery; **email verification** (signed link, resend; required for final assessments, community posting, public portfolio); **Google and Facebook sign-in** via Socialite (off until credentials are set; links by email only when Google verifies the address; the policy itself is domain-tested); **roles and permissions** (admin, moderator, content-editor, auditor); `php artisan zeroday:make-admin`.
- **Academy, achievements, portfolio:** as before (see earlier stage notes in git history).
- **Certificates:** signed, verifiable, revocable; **PDF download with QR code** (pure PHP, checked as above).
- **Notifications:** server-created for certificates, achievements, promotions, moderation, announcements; API and page; unread count in the header.
- **Community:** plain-text topics and replies, reporting (three reporters auto-hide), moderation queue, per-day limits.
- **Cloud saves:** versioned slots with conflict detection (domain-tested rules).
- **Career and game:** verifier-backed `career`, `promote`, attempts; server-recorded mission results, promotion history and salary records; ladder catalogue; 503 when the verifier is unavailable.
- **Admin UI:** overview, users and roles, course publishing, certificates (revoke/reissue), community moderation, audit log, announcements. Uses the same code as the staff API.
- **Pagination** on every list that can grow.

## Known limits and gaps
- `story_decisions` table not built (the engine does not expose story flags yet; see `docs/GAME-INTEGRATION.md`).
- Lesson and question content is DRAFT until a qualified person reviews it.
- No automated browser tests; admin and community pages have never been opened in a browser.
- Email verification and reset use Laravel's default emails (log mailer until SMTP is configured).
- No security review. Rate limits are per-route defaults; account lockout and 2FA are not implemented.
- Portfolio projects and `user_skills` tables from the contract are not built.
- `composer.json` constraints (PHP ^8.2, Laravel 12, Sanctum 4, Inertia 2, Socialite 5.16) are still unresolved guesses: the first real `composer install` on 2026-12-26 failed on PHP version and sodium (fixed), and has not yet resolved packages.
- Six further planned programmes are catalogued as unpublished placeholders.

## Contract notes needing your approval
See `docs/ROUTE-MAPPING.md` (new tables `user_achievements`, `role_user`, `permission_role`; staff `/admin/*` routes; `game/saves`, `game/missions`, `career/salary`).
