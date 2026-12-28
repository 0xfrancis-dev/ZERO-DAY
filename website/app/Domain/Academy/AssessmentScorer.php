<?php

declare(strict_types=1);

namespace App\Domain\Academy;

/**
 * Scores an assessment on the server. Correct answers never leave the server: callers send answers in, and only
 * a percentage and (optionally) per-question right/wrong flags come out.
 *
 * Question shape: ['id'=>int, 'type'=>'single'|'multi'|'truefalse'|'short', 'correct'=>array, 'points'=>int]
 * Answer shape: keyed by question id. single => scalar, multi => array, truefalse => bool, short => string.
 */
final class AssessmentScorer
{
    /**
     * @param list<array<string,mixed>> $questions
     * @param array<int|string,mixed> $answers
     * @return array{earned:int,possible:int,percent:int,details:array<int,bool>}
     */
    public static function score(array $questions, array $answers): array
    {
        $earned = 0;
        $possible = 0;
        $details = [];
        foreach ($questions as $q) {
            $id = (int) $q['id'];
            $points = max(1, (int) ($q['points'] ?? 1));
            $possible += $points;
            $given = $answers[$id] ?? $answers[(string) $id] ?? null;
            $right = self::isCorrect((string) $q['type'], (array) $q['correct'], $given);
            $details[$id] = $right;
            if ($right) {
                $earned += $points;
            }
        }
        $percent = $possible === 0 ? 0 : (int) floor($earned * 100 / $possible);
        return ['earned' => $earned, 'possible' => $possible, 'percent' => $percent, 'details' => $details];
    }

    /** @param array{percent:int} $result */
    public static function passed(array $result, int $passPercent): bool
    {
        return $result['percent'] >= $passPercent;
    }

    private static function isCorrect(string $type, array $correct, mixed $given): bool
    {
        if ($given === null) {
            return false;
        }
        switch ($type) {
            case 'single':
                return is_scalar($given) && (string) $given === (string) ($correct[0] ?? '');
            case 'truefalse':
                $bool = is_bool($given) ? $given : filter_var($given, FILTER_VALIDATE_BOOLEAN, FILTER_NULL_ON_FAILURE);
                return $bool !== null && $bool === (bool) ($correct[0] ?? false);
            case 'multi':
                if (!is_array($given)) {
                    return false;
                }
                $a = array_map('strval', $given);
                $b = array_map('strval', $correct);
                sort($a);
                sort($b);
                return $a === $b;
            case 'short':
                if (!is_string($given)) {
                    return false;
                }
                $norm = static fn (string $s): string => preg_replace('/\s+/', ' ', mb_strtolower(trim($s))) ?? '';
                foreach ($correct as $accepted) {
                    if ($norm($given) === $norm((string) $accepted)) {
                        return true;
                    }
                }
                return false;
            default:
                return false;
        }
    }

    /** Attempt limits and cooldown, as a pure function so it is easy to test. */
    public static function canAttempt(int $attemptsUsed, int $maxAttempts, ?int $secondsSinceLast, int $cooldownSeconds): ?string
    {
        if ($maxAttempts > 0 && $attemptsUsed >= $maxAttempts) {
            return 'You have used all ' . $maxAttempts . ' attempts for this assessment.';
        }
        if ($secondsSinceLast !== null && $secondsSinceLast < $cooldownSeconds) {
            return 'Please wait ' . ($cooldownSeconds - $secondsSinceLast) . ' more seconds before trying again.';
        }
        return null;
    }
}
