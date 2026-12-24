<?php

namespace App\Services;

use App\Models\Certificate;
use App\Models\Enrollment;
use App\Models\UserProfile;

/**
 * The public portfolio. Visible only while the owner has set portfolio_visibility to "public".
 * Shows the display name, optional bio and country, valid certificates, completed programmes and achievements.
 * Never email, account id, attempts, scores or in-progress work.
 */
class PortfolioService
{
    public function __construct(private readonly AchievementService $achievements)
    {
    }

    /** @return array<string,mixed>|null null when the portfolio does not exist or is not public */
    public function forSlug(string $slug): ?array
    {
        $profile = UserProfile::where('portfolio_slug', $slug)->where('portfolio_visibility', 'public')->with('user')->first();
        if ($profile === null || $profile->user === null) {
            return null;
        }
        $user = $profile->user;
        return [
            'name' => $user->name, 'bio' => $profile->bio, 'country_code' => $profile->country_code,
            'certificates' => Certificate::where('user_id', $user->id)->where('status', 'active')->orderByDesc('issued_at')->get()->map(fn (Certificate $c) => [
                'id' => $c->public_id, 'programme' => $c->title, 'skills' => $c->skills, 'issued_at' => $c->issued_at->format('Y-m-d'),
            ])->all(),
            'completed_programmes' => Enrollment::where('user_id', $user->id)->where('status', 'completed')->with('course:id,title')->get()->pluck('course.title')->filter()->values()->all(),
            'achievements' => array_map(fn ($a) => ['key' => $a['key'], 'title' => $a['title'], 'awarded_at' => substr((string) $a['awarded_at'], 0, 10)], $this->achievements->heldBy($user)),
            'disclaimer' => config('zeroday.disclaimer'),
        ];
    }
}
