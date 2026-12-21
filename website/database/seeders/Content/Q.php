<?php

namespace Database\Seeders\Content;

/** Compact question builders for seed content. Correct answers are stored server-side only. */
final class Q
{
    /** single choice: $correct is the index of the right option */
    public static function s(string $prompt, array $options, int $correct, int $points = 1): array
    {
        return ['type' => 'single', 'prompt' => $prompt, 'options' => $options, 'correct' => [(string) $correct], 'points' => $points];
    }

    /** multiple choice: $correct is the list of right option indexes */
    public static function m(string $prompt, array $options, array $correct, int $points = 2): array
    {
        return ['type' => 'multi', 'prompt' => $prompt, 'options' => $options, 'correct' => array_map('strval', $correct), 'points' => $points];
    }

    public static function t(string $prompt, bool $correct, int $points = 1): array
    {
        return ['type' => 'truefalse', 'prompt' => $prompt, 'options' => null, 'correct' => [$correct], 'points' => $points];
    }

    /** short answer: any of the accepted strings (case and spacing ignored) */
    public static function x(string $prompt, array $accepted, int $points = 1): array
    {
        return ['type' => 'short', 'prompt' => $prompt, 'options' => null, 'correct' => $accepted, 'points' => $points];
    }
}
