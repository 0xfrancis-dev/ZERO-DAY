<?php

declare(strict_types=1);

namespace App\Domain\Academy;

/**
 * Pure achievement rules. Achievements are awarded only by the server, from facts the server recorded
 * (completed lessons, completed courses, certificates). A client can never award one.
 */
final class AchievementRules
{
    public const TYPES = ['lessons_completed', 'course_completed', 'any_course_completed', 'certificate_earned'];

    /**
     * @param array{lessons_completed:int,completed_courses:list<string>,active_certificates:int} $stats
     * @param array<string,mixed> $params
     */
    public static function isMet(string $type, array $params, array $stats): bool
    {
        return match ($type) {
            'lessons_completed' => $stats['lessons_completed'] >= max(1, (int) ($params['count'] ?? 1)),
            'course_completed' => in_array((string) ($params['course_key'] ?? ''), $stats['completed_courses'], true),
            'any_course_completed' => $stats['completed_courses'] !== [],
            'certificate_earned' => $stats['active_certificates'] >= max(1, (int) ($params['count'] ?? 1)),
            default => false,
        };
    }
}
