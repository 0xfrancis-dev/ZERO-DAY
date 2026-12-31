# Keys and accounts guide (what you must get yourself, and where to put it)

Nobody else can create these for you: they are issued to **your** accounts. Nothing below costs money for a first launch.
Rule for every key: never paste it into a chat, a GitHub issue, a commit or a screenshot. If one leaks, rotate it at the provider.

**Where values go:** after the site runs, sign in as the administrator and open **Admin > Integrations**. Everything marked "Admin page" below is entered there (encrypted in the database). Items marked ".env" must stay in the `website/.env` file.

| # | What | Needed for | Where it goes | Cost |
|---|---|---|---|---|
| 1 | `APP_KEY` | Encrypting sessions and the saved keys | .env (`php artisan key:generate`) | free |
| 2 | Certificate signing keys | Signing certificates | .env (`php artisan zeroday:keys`) | free |
| 3 | Email (SMTP) | Email verification, password reset | Admin page | free tier |
| 4 | Google OAuth | "Continue with Google" | Admin page | free |
| 5 | Facebook OAuth | "Continue with Facebook" | Admin page | free |
| 6 | PHP host for Laravel | The website itself | host dashboard | see `docs/DEPLOYMENT.md` |
| 7 | Netlify account | Fast public front door | netlify.com | free |
| 8 | Expo account | Building the Android APK | expo.dev + `eas login` | free tier |
| 9 | GitHub Releases | Hosting the APK / game ZIP | github.com | free |

## 1 and 2: generated on your computer
`php artisan key:generate` then `php artisan zeroday:keys` (paste the two lines into `.env`). Back up `ZERODAY_CERT_SECRET_KEY` somewhere private: if you lose it you cannot sign new certificates, and if it leaks, certificates can be forged. **If `APP_KEY` changes, anything saved on the Integrations page can no longer be decrypted** and must be re-entered.

## 3: Email (pick one)
**Brevo (recommended, free about 300 emails/day):** create an account at brevo.com > top-right menu > **SMTP & API** > **SMTP** tab. Copy: host `smtp-relay.brevo.com`, port `587`, your login (username), and generate an **SMTP key** (this is the password). Under **Senders** add and verify the address you want to send from.
**Gmail (quick for testing):** turn on 2-Step Verification, then Google Account > Security > **App passwords**, create one. Host `smtp.gmail.com`, port `587`, username = your Gmail address, password = the 16-character app password. Gmail may limit or block bulk mail; use Brevo for real launch.
Enter: host, port, encryption `tls`, username, password, from address (must be a verified sender), from name. Save, then use **Send a test email**. Until you do, emails are only written to `storage/logs/laravel.log`.

## 4: Google sign-in
1. console.cloud.google.com > create a project (for example "ZERO-DAY").
2. **APIs & Services > OAuth consent screen**: user type External, app name ZERO//DAY, your support email, add your site domain. Publish the app (testing mode only lets listed test users sign in).
3. **Credentials > Create credentials > OAuth client ID** > type **Web application**.
4. **Authorised redirect URI**: copy the exact URI shown on Admin > Integrations (it is `https://YOUR-SITE/auth/google/callback`; add `http://localhost:8000/auth/google/callback` too for local testing).
5. Copy the **Client ID** and **Client secret** into Admin > Integrations.

## 5: Facebook sign-in
1. developers.facebook.com > **My Apps > Create App** > use case **Authenticate and request data from users with Facebook Login**.
2. **Facebook Login > Settings**: add the **Valid OAuth Redirect URI** shown on Admin > Integrations (`https://YOUR-SITE/auth/facebook/callback`).
3. **App settings > Basic**: copy **App ID** and **App Secret** (click Show) into Admin > Integrations. Add your privacy policy URL and switch the app to **Live** when ready.
Note: Facebook does not tell us whether an email is verified, so Facebook sign-in will create new accounts but will **not** silently attach to an existing account with the same email (this prevents account takeover).

## 8: Android app (APK) without Google Play
Free Expo account at expo.dev. In `mobile-app/`: `npm install -g eas-cli`, `eas login`, `eas build -p android --profile preview` (builds in Expo's cloud and gives you an `.apk` link). Download it, create a GitHub Release in your repository, upload the APK, copy the asset's https link, and paste it into Admin > Integrations > Android app (APK) link. The website then shows a working Download button.
Android users must allow "install unknown apps" once: this is how every app outside Google Play installs, and the download page explains it.

## iPhone / iPad
Installing a native app on an iPhone requires Apple's paid developer programme (no way around it). Until you have one, iPhone users use the **web app**: open the site in Safari > Share > **Add to Home Screen**. It runs full-screen like an app.

## 9: The Windows game
In Unity: File > Build Settings > Windows > Build. Zip the output folder, upload to a GitHub Release, paste the link in Admin > Integrations > Windows game (ZIP) link.
