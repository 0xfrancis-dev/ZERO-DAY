<?php

declare(strict_types=1);

namespace App\Domain\Settings;

/**
 * Every integration value the owner can set from the admin page instead of editing .env. Framework-free.
 * `secret` values are encrypted in the database and NEVER sent back to a browser (only "set / not set" and the last 4 characters).
 * `config` lists the Laravel config keys the value is applied to at boot. Critical keys (APP_KEY, certificate signing keys,
 * database) are deliberately NOT here: they must stay in .env, out of the database they protect.
 */
final class SettingsCatalog
{
    /** @return array<string,array{group:string,label:string,help:string,secret:bool,config:list<string>,pattern?:string,type?:string}> */
    public static function all(): array
    {
        return [
            'google.client_id' => ['group' => 'Google sign-in', 'label' => 'Client ID', 'help' => 'Google Cloud Console > APIs & Services > Credentials > OAuth client ID.', 'secret' => false, 'config' => ['services.google.client_id'], 'pattern' => '/^[A-Za-z0-9._\-]{10,200}$/'],
            'google.client_secret' => ['group' => 'Google sign-in', 'label' => 'Client secret', 'help' => 'Shown once next to the client ID. Keep it private.', 'secret' => true, 'config' => ['services.google.client_secret'], 'pattern' => '/^[A-Za-z0-9._\-]{8,200}$/'],
            'facebook.client_id' => ['group' => 'Facebook sign-in', 'label' => 'App ID', 'help' => 'Meta for Developers > your app > Settings > Basic.', 'secret' => false, 'config' => ['services.facebook.client_id'], 'pattern' => '/^[0-9]{5,30}$/'],
            'facebook.client_secret' => ['group' => 'Facebook sign-in', 'label' => 'App secret', 'help' => 'Same page, click Show.', 'secret' => true, 'config' => ['services.facebook.client_secret'], 'pattern' => '/^[A-Za-z0-9]{16,100}$/'],

            'mail.host' => ['group' => 'Email (verification, password reset)', 'label' => 'SMTP host', 'help' => 'For example smtp-relay.brevo.com or smtp.gmail.com.', 'secret' => false, 'config' => ['mail.mailers.smtp.host'], 'pattern' => '/^[A-Za-z0-9.\-]{3,190}$/'],
            'mail.port' => ['group' => 'Email (verification, password reset)', 'label' => 'SMTP port', 'help' => '587 (TLS) is the usual choice; 465 for SSL.', 'secret' => false, 'config' => ['mail.mailers.smtp.port'], 'pattern' => '/^[0-9]{2,5}$/'],
            'mail.username' => ['group' => 'Email (verification, password reset)', 'label' => 'SMTP username', 'help' => 'Your provider login or SMTP key name.', 'secret' => false, 'config' => ['mail.mailers.smtp.username'], 'pattern' => '/^[^\s]{1,190}$/'],
            'mail.password' => ['group' => 'Email (verification, password reset)', 'label' => 'SMTP password / key', 'help' => 'For Gmail this must be an App Password, not your normal password.', 'secret' => true, 'config' => ['mail.mailers.smtp.password'], 'pattern' => '/^.{4,300}$/'],
            'mail.encryption' => ['group' => 'Email (verification, password reset)', 'label' => 'Encryption', 'help' => 'tls, ssl or none.', 'secret' => false, 'config' => ['mail.mailers.smtp.scheme'], 'pattern' => '/^(tls|ssl|none)$/'],
            'mail.from_address' => ['group' => 'Email (verification, password reset)', 'label' => 'From address', 'help' => 'Must be an address your provider has verified.', 'secret' => false, 'config' => ['mail.from.address'], 'type' => 'email'],
            'mail.from_name' => ['group' => 'Email (verification, password reset)', 'label' => 'From name', 'help' => 'Shown to recipients, for example ZERO//DAY Academy.', 'secret' => false, 'config' => ['mail.from.name'], 'pattern' => '/^[^\r\n<>]{1,80}$/'],

            'downloads.android_apk' => ['group' => 'Downloads', 'label' => 'Android app (APK) link', 'help' => 'https:// link to the built APK (for example a GitHub Release asset). Empty = the website shows "not published yet".', 'secret' => false, 'config' => ['zeroday.downloads.android_apk'], 'type' => 'url'],
            'downloads.android_version' => ['group' => 'Downloads', 'label' => 'Android app version', 'help' => 'Shown beside the button, for example 1.0.0.', 'secret' => false, 'config' => ['zeroday.downloads.android_version'], 'pattern' => '/^[0-9A-Za-z.\-+]{1,20}$/'],
            'downloads.windows_game' => ['group' => 'Downloads', 'label' => 'Windows game (ZIP) link', 'help' => 'https:// link to the Unity Windows build, zipped.', 'secret' => false, 'config' => ['zeroday.downloads.windows_game'], 'type' => 'url'],
            'downloads.windows_version' => ['group' => 'Downloads', 'label' => 'Windows game version', 'help' => 'Shown beside the button.', 'secret' => false, 'config' => ['zeroday.downloads.windows_version'], 'pattern' => '/^[0-9A-Za-z.\-+]{1,20}$/'],
            'downloads.ios_url' => ['group' => 'Downloads', 'label' => 'iPhone / iPad link (optional)', 'help' => 'Only if you later publish via TestFlight or the App Store. Without it iPhone users get the web app (Add to Home Screen).', 'secret' => false, 'config' => ['zeroday.downloads.ios_url'], 'type' => 'url'],
        ];
    }

    public static function exists(string $key): bool
    {
        return array_key_exists($key, self::all());
    }

    /** @return string|null an error message, or null when the value is acceptable */
    public static function validate(string $key, string $value): ?string
    {
        $def = self::all()[$key] ?? null;
        if ($def === null) {
            return 'Unknown setting.';
        }
        if (strlen($value) > 500) {
            return 'Too long.';
        }
        $type = $def['type'] ?? null;
        if ($type === 'email' && filter_var($value, FILTER_VALIDATE_EMAIL) === false) {
            return 'Enter a valid email address.';
        }
        if ($type === 'url') {
            $ok = filter_var($value, FILTER_VALIDATE_URL) !== false && str_starts_with(strtolower($value), 'https://');
            return $ok ? null : 'Enter a full https:// link.';
        }
        if (isset($def['pattern']) && preg_match($def['pattern'], $value) !== 1) {
            return 'That does not look like a valid ' . strtolower($def['label']) . '.';
        }
        return null;
    }

    /** "set (ends 1a2b)" style hint that reveals at most 4 characters, and only for a long value. */
    public static function mask(string $value): string
    {
        return strlen($value) >= 12 ? '••••' . substr($value, -4) : '••••';
    }

    /** Convert a stored setting into the shape its config key expects. */
    public static function configValue(string $key, string $value): string|int|null
    {
        if ($key === 'mail.port') {
            return (int) $value;
        }
        if ($key === 'mail.encryption') {
            return $value === 'ssl' ? 'smtps' : null; // Laravel 12 / Symfony mailer: scheme "smtps" for implicit SSL (port 465); null lets port 587 use STARTTLS
        }
        return $value;
    }
}
