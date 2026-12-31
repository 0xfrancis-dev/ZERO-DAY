# Run the backend so the app has something to talk to

The Laravel backend lives on the **`website` branch**, in the `website/` folder. The `main` branch has no `artisan` file, which is why `php artisan ...` said "Could not open input file: artisan". Nothing is wrong with your machine.

Agent 1 wrote this backend but nobody has run it yet, so the first run may surface fixes. Send the exact error text.

## One-time setup (Windows, PowerShell)

Requirements: PHP 8.2+ with extensions `pdo_sqlite`, `sqlite3`, `mbstring`, `openssl`, `fileinfo`, `curl`, and Composer.

```powershell
cd C:\dev\ZERO-DAY            # or wherever your clone is
git fetch origin
git checkout website
git pull origin website
cd website
composer install
copy .env.example .env
php artisan key:generate
php artisan zeroday:keys
type nul > database\database.sqlite
php artisan migrate --seed
```

Use a normal folder for the repo, not one synced by OneDrive.

## Start the server so your phone can reach it

```powershell
php artisan serve --host=0.0.0.0 --port=8000
```

1. Phone and PC on the same Wi-Fi.
2. Allow the port in Windows Firewall (inbound TCP 8000, private network).
3. Find the PC address with `ipconfig` (IPv4, for example 192.168.162.210).
4. In `mobile-app\.env` set `EXPO_PUBLIC_API_BASE_URL=http://192.168.162.210:8000`.
5. Restart Expo: `npx expo start --clear`.
6. In the app, tap "Test connection" on the sign-in screen. It should say the server answered.

Game features (career, missions) also need the .NET verifier. Without it the app shows "The game service is unavailable". Everything else works without it.

## Test accounts

There are no seeded accounts. Register inside the app with a made-up name and a throwaway email. In development, mail (verification, password reset) is written to `website\storage\logs\laravel.log`.

## First admin (website only)

`php artisan zeroday:make-admin you@example.com`

## Checks Agent 1 asked for

```powershell
composer install
php artisan migrate:fresh --seed
php artisan test
```
Send any failures to the chat.
