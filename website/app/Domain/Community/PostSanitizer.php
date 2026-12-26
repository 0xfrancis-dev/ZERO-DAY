<?php

declare(strict_types=1);

namespace App\Domain\Community;

/** Community posts are PLAIN TEXT. Markup is removed on the way in and clients must render the text as text. */
final class PostSanitizer
{
    /** Reports from this many different people hide a post until a moderator has looked at it. */
    public const AUTO_HIDE_REPORTS = 3;

    public static function clean(string $text): string
    {
        $text = str_replace(["\r\n", "\r"], "\n", $text);
        $text = preg_replace('/[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]/u', '', $text) ?? '';
        $text = strip_tags($text);
        $text = preg_replace("/[ \t]+\n/", "\n", $text) ?? '';
        $text = preg_replace("/\n{3,}/", "\n\n", $text) ?? '';
        return trim($text);
    }
}
