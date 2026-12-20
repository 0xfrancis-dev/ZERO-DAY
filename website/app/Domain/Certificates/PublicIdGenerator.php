<?php

declare(strict_types=1);

namespace App\Domain\Certificates;

/**
 * Unguessable public certificate ids, e.g. ZD-7K2M-Q9XH-4TBD-R8WN (80 random bits, no look-alike characters).
 * Sequential database ids are never exposed, so certificates cannot be enumerated.
 */
final class PublicIdGenerator
{
    private const ALPHABET = '23456789ABCDEFGHJKMNPQRSTVWXYZ'; // no 0 O 1 I L U
    public const PATTERN = '/^ZD-[2-9A-HJKMNP-TV-Z]{4}-[2-9A-HJKMNP-TV-Z]{4}-[2-9A-HJKMNP-TV-Z]{4}-[2-9A-HJKMNP-TV-Z]{4}\z/';

    public static function generate(): string
    {
        $chars = '';
        $n = strlen(self::ALPHABET);
        while (strlen($chars) < 16) {
            $byte = ord(random_bytes(1));
            if ($byte < 240) { // 240 = 8 * 30: reject the tail so every letter is equally likely
                $chars .= self::ALPHABET[$byte % $n];
            }
        }
        return 'ZD-' . implode('-', str_split($chars, 4));
    }

    public static function isValid(string $id): bool
    {
        return preg_match(self::PATTERN, $id) === 1;
    }
}
