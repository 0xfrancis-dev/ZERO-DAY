# Running the development version on your iPhone (from a Windows PC)

You do **not** need a Mac, Xcode or an Apple Developer account for this. The iPhone runs the app inside the free **Expo Go** app, and your PC serves the code.

What cannot be done from Windows: an installable iPhone build (`.ipa`). That needs an Apple Developer account (paid) and EAS cloud builds. The `test` EAS profile in this repository is **Android only**. For iPhone, use Expo Go.

## What talks to what

```
iPhone (Expo Go) --Wi-Fi--> PC:8081  Metro/Expo dev server   (delivers the app code)
iPhone (the app) --Wi-Fi--> PC:8000  Laravel dev server      (the API: login, courses, certificates)
```
Both must be reachable **from the iPhone**. `localhost` on the iPhone is the iPhone itself, so always use the PC's LAN IP address.

## Prerequisite: a running development API
The app needs a Laravel server that serves the `/api/v1` routes. The audited archive contains only *partial* Laravel files, so a runnable server must come from Agent 1 (`/website`). **I have not verified that such a server exists yet.** Until it does, the app can start but sign-in will fail ("Cannot reach the ZERO//DAY server"). Use only a development database and throwaway test accounts. No production data or credentials.

## Step 1. Find your PC's IP address (PowerShell on the PC)
```powershell
ipconfig
```
Use the **IPv4 Address** of your Wi-Fi adapter, for example `192.168.1.20`. Join the iPhone to the **same Wi-Fi network**. If the router has "guest" or "client isolation", devices cannot see each other; use the hotspot option at the end.

## Step 2. Allow the ports through Windows Firewall (PowerShell **as Administrator**, once)
```powershell
netsh advfirewall firewall add rule name="ZD Laravel 8000" dir=in action=allow protocol=TCP localport=8000 profile=private
netsh advfirewall firewall add rule name="ZD Expo 8081" dir=in action=allow protocol=TCP localport=8081 profile=private
```
Your Wi-Fi network must be set to **Private** (Windows Settings > Network & internet > Wi-Fi > your network > Network profile type > Private).

## Step 3. Start the API (terminal 1, in the Laravel project folder)
```powershell
php artisan migrate
php artisan db:seed --class=AcademySeeder
php artisan serve --host=0.0.0.0 --port=8000
```
`--host=0.0.0.0` is required; the default only accepts connections from the PC itself.

## Step 4. Prove the iPhone can reach the API (no app needed)
On the iPhone open **Safari** and visit (use your IP):
```
http://192.168.1.20:8000/api/v1/verify/ZD-TEST
```
You should see JSON that contains `"status":"unknown"`. If the page does not load, fix the network or firewall first; the app cannot work either.

## Step 5. Install Expo Go on the iPhone
App Store > search **Expo Go** > Install. Open it once. Expo Go only runs projects built for a recent Expo SDK. This project uses **Expo SDK 58**. If Expo Go says the project is incompatible with its version, update Expo Go from the App Store (and tell me the message you see).

## Step 6. Configure and start the app (terminal 2, 4 GB RAM friendly: close other heavy programs)
```powershell
cd mobile-app
npm install
npx expo install --fix
Copy-Item .env.example .env
notepad .env        # set EXPO_PUBLIC_API_BASE_URL=http://192.168.1.20:8000   (your IP, no trailing slash)
npx expo start --clear
```
`--clear` is needed whenever `.env` changes.

## Step 7. Open the app on the iPhone
1. Open the iPhone **Camera** app and point it at the QR code in the terminal (Expo Go has no scanner on iOS). Tap the banner "Open in Expo Go".
2. When iOS asks **"Expo Go would like to find and connect to devices on your local network"**, tap **Allow**. If you tapped Don't Allow: iPhone Settings > Expo Go > Local Network > on.
3. The app loads (first load takes longer). You land on the sign-in screen.
4. Tap **Test server connection**. Expected: "ZERO//DAY API reachable".
5. Continue with `TEST-CHECKLIST.md`.

## Troubleshooting

| Symptom | Likely cause and fix |
|---|---|
| QR code opens but Expo Go shows a timeout / "could not connect to server" | PC and iPhone on different networks, firewall, or Wi-Fi client isolation. Try `npx expo start --tunnel` (Expo asks to install a small tunnel helper; this is for the code delivery only) or use the hotspot option. |
| App loads, **Test server connection** says unreachable | The API is not reachable even though Expo is. Redo Steps 2-4. Check `.env` has your current IP (it changes between networks) and that you restarted with `--clear`. |
| Safari (Step 4) fails | Laravel not started with `--host=0.0.0.0`, wrong IP, firewall rule missing, or network profile is Public. |
| "EXPO_PUBLIC_API_BASE_URL is not set" screen | `.env` missing or Expo not restarted with `--clear`. |
| iOS blocks plain `http://` requests | Expo Go is expected to allow local HTTP in development, but I have not confirmed this on your device. If the connection test fails while Safari works, tell me; the fix is serving the dev API over https. |
| Tunnel for the API | Exposing the dev API through an https tunnel (any tunnelling tool) makes it reachable from the internet. Use only with a development database and throwaway data, and only if the LAN route fails. |

## Hotspot option (works around Wi-Fi isolation)
Turn on the iPhone's **Personal Hotspot**, join your PC to it, run `ipconfig` again to get the PC's new IP on that network, update `.env`, restart Expo with `--clear`, and re-run the firewall check (the hotspot network may default to Public).

## Not verified
These instructions are written from the Expo/Laravel/Windows/iOS behaviour I know and the project's manifests. **They have not been run on an iPhone by Agent 2.** Please report any step that differs, with the exact message or a screenshot.
