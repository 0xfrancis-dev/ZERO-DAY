# Deployment

## The honest picture
Netlify hosts static files and serverless functions. **It cannot run PHP, so it cannot run Laravel.**
The plan is therefore:

```
browser ──> Netlify (your public address, HTTPS, CDN) ──proxy──> PHP host running Laravel + SQLite
```

Users only ever see the Netlify address. Netlify forwards every request to the PHP host (`netlify.toml`).

## 1. Choose a PHP host (needs PHP 8.2+, sqlite3, sodium, mbstring, openssl, a persistent disk, SSH or a git deploy)
Any VPS or PHP host works (for example a small VPS, or a container platform with a persistent volume).
Free hosts that wipe their disk on restart are **not** suitable: SQLite and uploaded data would be lost.

## 2. Deploy Laravel (`website/`)
```
cd website
composer install --no-dev --optimize-autoloader
cp .env.example .env        # then edit (below)
php artisan key:generate
php artisan zeroday:keys    # certificate signing keys; keep the private key secret
php artisan migrate --seed --force
php artisan zeroday:make-admin you@example.com
npm ci && npm run build
php artisan config:cache && php artisan route:cache
```
Point the web server's document root at `website/public`. Make `storage/` and `database/` writable.

Key `.env` values: `APP_ENV=production`, `APP_DEBUG=false`, `APP_URL=https://<your netlify address>`,
`SESSION_SECURE_COOKIE=true`, `SANCTUM_STATEFUL_DOMAINS=<your netlify host>`, `TRUSTED_PROXIES=*`.
Mail, Google and Facebook keys are entered later in the admin area (Admin > Integrations); see `KEYS-GUIDE.md`.

Scheduler (for queued housekeeping): add a cron entry `* * * * * php /path/website/artisan schedule:run`.

## 3. Connect Netlify
1. Edit `netlify.toml`: replace `YOUR-PHP-HOST.example` with the PHP host address.
2. In Netlify: *Add new site > Import from Git*, pick this repository and the branch you deploy. Build settings are read from `netlify.toml`.
3. Set `APP_URL` on the PHP host to the final Netlify address, and use that address in the Google and Facebook OAuth redirect URLs.

Netlify proxy rewrites (status 200) have a request time limit of about 26 seconds, which is fine for this app.

## 4. Downloads
Host the APK and the Windows game ZIP as GitHub Releases (see `KEYS-GUIDE.md`), then paste the links into
Admin > Integrations > Downloads. The Download page shows each button only once its link exists.

## 5. Check after deploying
Open the address, register, verify the e-mail arrives (after SMTP is set), sign in, open `/download`, install the web app, and verify a certificate at `/verify`.
