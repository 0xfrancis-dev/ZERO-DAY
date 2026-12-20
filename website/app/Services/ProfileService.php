<?php

namespace App\Services;

use App\Models\AuditLog;
use App\Models\User;
use App\Models\UserProfile;
use Illuminate\Support\Facades\DB;

/** The only code that reads or writes profile fields, so web and API behave identically. */
class ProfileService
{
    /** @return array{bio:?string,country_code:?string,portfolio_visibility:string} */
    public function present(User $user): array
    {
        $p = $user->profile;
        return [
            'bio' => $p?->bio,
            'country_code' => $p?->country_code,
            'portfolio_visibility' => $p?->portfolio_visibility ?? 'private',
        ];
    }

    /**
     * @param array<string,mixed> $data validated input; absent keys are left unchanged, null clears bio/country
     */
    public function update(User $user, array $data): User
    {
        DB::transaction(function () use ($user, $data): void {
            if (array_key_exists('name', $data)) {
                $user->update(['name' => $data['name']]);
            }

            $fields = array_intersect_key($data, array_flip(['bio', 'country_code', 'portfolio_visibility']));
            if (array_key_exists('bio', $fields) && $fields['bio'] !== null) {
                $fields['bio'] = trim(strip_tags($fields['bio'])) ?: null;
            }
            if (array_key_exists('country_code', $fields) && $fields['country_code'] !== null) {
                $fields['country_code'] = strtoupper($fields['country_code']);
            }
            if ($fields !== []) {
                UserProfile::updateOrCreate(['user_id' => $user->id], $fields);
            }
            AuditLog::record($user->id, 'profile.update', 'user', (string) $user->id, ['fields' => array_keys($data)]);
        });

        return $user->refresh()->load('profile');
    }
}
