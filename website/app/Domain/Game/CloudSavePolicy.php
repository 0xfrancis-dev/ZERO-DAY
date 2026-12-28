<?php

declare(strict_types=1);

namespace App\Domain\Game;

use App\Domain\RuleViolation;

/**
 * Rules for cloud saves. A save is CLIENT state: it is stored and returned, never believed. Rank, score, balance and
 * certificates come only from the verifier, so nothing in a save can change them. The version is assigned by the server.
 */
final class CloudSavePolicy
{
    public const MAX_BYTES = 262144;

    public static function checksum(string $payload): string
    {
        return hash('sha256', $payload);
    }

    /** @throws RuleViolation */
    public static function assertValidPayload(string $payload): void
    {
        if ($payload === '' || strlen($payload) > self::MAX_BYTES) {
            throw new RuleViolation('A save must be between 1 byte and ' . self::MAX_BYTES . ' bytes.');
        }
        $decoded = json_decode($payload, true);
        if (!is_array($decoded)) {
            throw new RuleViolation('A save must be a JSON object.');
        }
    }

    /**
     * Optimistic concurrency. Returns the version the new save will get.
     *
     * @throws RuleViolation 409 when the client is working from a stale copy (it must download the newer save and merge)
     */
    public static function nextVersion(?int $currentVersion, ?int $baseVersion): int
    {
        if ($currentVersion === null) {
            if ($baseVersion !== null && $baseVersion !== 0) {
                throw new RuleViolation('There is no save to build on yet; upload without a base version.', 409);
            }
            return 1;
        }
        if ($baseVersion !== $currentVersion) {
            throw new RuleViolation('The cloud save changed on another device. Download it, merge, then upload again.', 409);
        }
        return $currentVersion + 1;
    }
}
