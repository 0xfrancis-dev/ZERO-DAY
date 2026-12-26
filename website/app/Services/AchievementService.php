<?php

namespace App\Services;

use App\Domain\Academy\AchievementRules;
use App\Models\Achievement;
use App\Models\AuditLog;
use App\Models\Certificate;
use App\Models\Enrollment;
use App\Models\LessonProgress;
use App\Models\User;
use App\Models\UserAchievement;

/** Awards achievements from server-recorded facts. Idempotent: running it again never duplicates or removes anything. */
class AchievementService
{
    /** @return list<string> keys newly awarded */
    public function evaluate(User $user): array
    {
        $stats = [
            'lessons_completed' => LessonProgress::where('status', 'completed')
                ->whereIn('enrollment_id', Enrollment::where('user_id', $user->id)->select('id'))->count(),
            'completed_courses' => Enrollment::where('user_id', $user->id)->where('status', 'completed')->with('course:id,key')->get()->pluck('course.key')->filter()->values()->all(),
            'active_certificates' => Certificate::where('user_id', $user->id)->where('status', 'active')->count(),
        ];
        $held = UserAchievement::where('user_id', $user->id)->pluck('achievement_id')->all();
        $new = [];
        foreach (Achievement::where('active', true)->orderBy('position')->get() as $a) {
            if (in_array($a->id, $held, true) || !AchievementRules::isMet($a->rule_type, $a->rule_params ?? [], $stats)) {
                continue;
            }
            $row = UserAchievement::firstOrCreate(['user_id' => $user->id, 'achievement_id' => $a->id], ['awarded_at' => now()]);
            if ($row->wasRecentlyCreated) {
                AuditLog::record($user->id, 'achievement.awarded', 'achievement', $a->key);
                $new[] = $a->key;
                app(NotificationService::class)->send($user, 'achievement', 'Achievement unlocked: ' . $a->title, $a->description, ['achievement' => $a->key]);
            }
        }
        return $new;
    }

    /** All active achievements with whether this user holds each. @return list<array<string,mixed>> */
    public function listFor(User $user): array
    {
        $held = UserAchievement::where('user_id', $user->id)->get()->keyBy('achievement_id');
        return Achievement::where('active', true)->orderBy('position')->get()->map(fn (Achievement $a) => [
            'key' => $a->key, 'title' => $a->title, 'description' => $a->description,
            'awarded_at' => $held->get($a->id)?->awarded_at->toIso8601String(),
        ])->all();
    }

    /** Only the achievements a user holds (used by the public portfolio). @return list<array<string,mixed>> */
    public function heldBy(User $user): array
    {
        return array_values(array_filter($this->listFor($user), fn ($a) => $a['awarded_at'] !== null));
    }
}
