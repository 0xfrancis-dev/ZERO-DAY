<?php

declare(strict_types=1);

namespace App\Domain\Academy;

/**
 * Pure progress rules (no framework, no database) so they can be tested without Laravel.
 * Lessons are passed in course order (module position, then lesson position), already filtered to published content.
 */
final class ProgressCalculator
{
    /**
     * @param list<array{id:int,required:bool}> $lessons
     * @param list<int> $completedIds
     * @return array{required_total:int,required_done:int,percent:int,all_required_done:bool,next_lesson_id:?int}
     */
    public static function summarise(array $lessons, array $completedIds): array
    {
        $done = array_flip($completedIds);
        $total = 0;
        $complete = 0;
        $next = null;
        foreach ($lessons as $l) {
            $isDone = isset($done[$l['id']]);
            if ($l['required']) {
                $total++;
                $complete += $isDone ? 1 : 0;
            }
            if ($next === null && !$isDone) {
                $next = $l['id'];
            }
        }
        return [
            'required_total' => $total,
            'required_done' => $complete,
            'percent' => $total === 0 ? 0 : (int) floor($complete * 100 / $total),
            'all_required_done' => $total > 0 && $complete === $total,
            'next_lesson_id' => $next,
        ];
    }

    /** Course completion: every required lesson done AND (if the course has a final assessment) it has been passed. */
    public static function isCourseComplete(bool $allRequiredDone, bool $hasFinalAssessment, bool $finalPassed): bool
    {
        return $allRequiredDone && (!$hasFinalAssessment || $finalPassed);
    }

    /**
     * With sequential unlock a lesson is open only when every earlier REQUIRED lesson is complete.
     * Without it every lesson is open. Unknown lessons are never open.
     *
     * @param list<array{id:int,required:bool}> $lessons
     * @param list<int> $completedIds
     */
    public static function isUnlocked(array $lessons, array $completedIds, int $lessonId, bool $sequential): bool
    {
        $done = array_flip($completedIds);
        $found = false;
        foreach ($lessons as $l) {
            if ($l['id'] === $lessonId) {
                $found = true;
                break;
            }
            if ($sequential && $l['required'] && !isset($done[$l['id']])) {
                return false;
            }
        }
        return $found;
    }
}
