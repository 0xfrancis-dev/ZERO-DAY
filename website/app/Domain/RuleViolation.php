<?php

declare(strict_types=1);

namespace App\Domain;

use RuntimeException;

/**
 * A request that is well-formed but not allowed by the rules (locked mission, attempts used up, not enrolled...).
 * Defaults to HTTP 422; `$status` can be 403 (not enrolled) or 409 (locked by sequential unlock).
 */
final class RuleViolation extends RuntimeException
{
    public function __construct(string $message, public readonly int $status = 422)
    {
        parent::__construct($message);
    }
}
