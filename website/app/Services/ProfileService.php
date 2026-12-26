<?php

namespace App\Services;

use App\Domain\RuleViolation;
use App\Models\AuditLog;
use App\Models\User;
use App\Models\UserProfile;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Str;

/** The only code that reads or writes profile fields, so web and API behave identically. */
class ProfileService
{
    /** @return array{bio:?string,country_code:?string,portfolio_visibility:string,portfolio_path:?string} */
    public function present(User $user): array
    {
        $p = $user->profile;
        return [
            'bio' => $p?->bio,
            'country_code' => $p?->country_code,
            'portfolio_visibility' => $p?->portfolio_visibility ?? 'private',
            // The address is only revealed while the portfolio is public.
            'portfolio_path' => ($p?->portfolio_visibility === 'public' && $p->portfolio_slug) ? '/portfolio/' . $p->portfolio_slug : null,
        ];
    }

    /**
     * @param array<string,mixed> $data validated input; absent keys are left unchanged, null clears bio/country
     */
    public function update(User $user, array $data): User
    {
        if (($data['portfolio_visibility'] ?? null) === 'public' && !$user->hasVerifiedEmail()) {
            throw new RuleViolation('Verify your email address before making your portfolio public.', 403);
        }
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
                $profile = UserProfile::updateOrCreate(['user_id' => $user->id], $fields);
                // Create the opaque public address the first time the portfolio is made public; keep it stable afterwards.
                if ($profile->portfolio_visibility === 'public' && $profile->portfolio_slug === null) {
                    do {
                        $slug = Str::lower(Str::random(12));
                    } while (UserProfile::where('portfolio_slug', $slug)->exists());
                    $profile->update(['portfolio_slug' => $slug]);
                }
            }
            AuditLog::record($user->id, 'profile.update', 'user', (string) $user->id, ['fields' => array_keys($data)]);
        });

        return $user->refresh()->load('profile');
    }
}
