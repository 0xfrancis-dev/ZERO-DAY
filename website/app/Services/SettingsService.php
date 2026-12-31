<?php

namespace App\Services;

use App\Domain\RuleViolation;
use App\Domain\Settings\SettingsCatalog;
use App\Models\AuditLog;
use App\Models\Setting;
use Illuminate\Contracts\Encryption\DecryptException;
use Illuminate\Support\Facades\Crypt;
use Illuminate\Support\Facades\Schema;

/**
 * Database-backed integration settings (encrypted with APP_KEY). A saved value overrides the .env value of the same
 * setting; clearing it falls back to .env. Secret values are never returned, logged or sent to a browser.
 */
class SettingsService
{
    /** @return array<string,string> key => decrypted value, for every stored setting that is still valid */
    public function stored(): array
    {
        try {
            if (!Schema::hasTable('settings')) {
                return [];
            }
            $out = [];
            foreach (Setting::query()->whereNotNull('value')->get(['key', 'value']) as $row) {
                if (!SettingsCatalog::exists($row->key)) {
                    continue;
                }
                try {
                    $out[$row->key] = Crypt::decryptString($row->value);
                } catch (DecryptException) {
                    // APP_KEY changed since this was saved: treat as not set rather than crash the site.
                }
            }
            return $out;
        } catch (\Throwable) {
            return []; // e.g. before the first migration: never stop the application booting
        }
    }

    /** Called once per request at boot: copies saved values into Laravel's config. */
    public function applyToConfig(): void
    {
        $stored = $this->stored();
        foreach ($stored as $key => $value) {
            foreach (SettingsCatalog::all()[$key]['config'] as $configKey) {
                config([$configKey => SettingsCatalog::configValue($key, $value)]);
            }
        }
        if (isset($stored['mail.host'])) {
            config(['mail.default' => 'smtp']); // a configured SMTP server means real email, not the log
        }
    }

    /** @return list<array<string,mixed>> grouped-ready rows; secrets reduced to a status */
    public function status(): array
    {
        $stored = $this->stored();
        $rows = [];
        foreach (SettingsCatalog::all() as $key => $def) {
            $value = $stored[$key] ?? null;
            $configured = $value !== null || filled(config($def['config'][0]));
            $rows[] = [
                'key' => $key, 'group' => $def['group'], 'label' => $def['label'], 'help' => $def['help'], 'secret' => $def['secret'],
                'configured' => $configured, 'source' => $value !== null ? 'database' : ($configured ? 'env' : 'none'),
                // Non-secret values may be shown so they can be edited; secrets only ever show a masked hint.
                'value' => $def['secret'] ? null : ($value ?? (string) config($def['config'][0] ?? '')),
                'hint' => $def['secret'] && $configured ? SettingsCatalog::mask($value ?? (string) config($def['config'][0])) : null,
            ];
        }
        return $rows;
    }

    /**
     * @param array<string,mixed> $values key => new value; null or '' clears the saved value
     * @return array{saved:list<string>,cleared:list<string>}
     */
    public function update(array $values, int $actorId): array
    {
        $errors = [];
        foreach ($values as $key => $value) {
            if (!SettingsCatalog::exists((string) $key)) {
                $errors[$key] = 'Unknown setting.';
            } elseif ($value !== null && $value !== '' && ($msg = SettingsCatalog::validate((string) $key, trim((string) $value))) !== null) {
                $errors[$key] = $msg;
            }
        }
        if ($errors !== []) {
            throw new RuleViolation(implode(' ', array_map(fn ($k, $m) => SettingsCatalog::all()[$k]['label'] . ': ' . $m, array_keys($errors), $errors)));
        }
        $saved = [];
        $cleared = [];
        foreach ($values as $key => $value) {
            $value = $value === null ? '' : trim((string) $value);
            if ($value === '') {
                Setting::where('key', $key)->delete();
                $cleared[] = $key;
                continue;
            }
            Setting::updateOrCreate(['key' => $key], ['value' => Crypt::encryptString($value), 'updated_by' => $actorId]);
            $saved[] = $key;
        }
        // The audit log records WHICH settings changed, never their values.
        AuditLog::record($actorId, 'settings.updated', 'settings', null, ['saved' => $saved, 'cleared' => $cleared]);
        return ['saved' => $saved, 'cleared' => $cleared];
    }
}
