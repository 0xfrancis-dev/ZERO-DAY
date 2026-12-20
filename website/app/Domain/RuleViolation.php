<?php

declare(strict_types=1);

namespace App\Domain;

use RuntimeException;

/** A request that is well-formed but not allowed by the rules (locked mission, attempts used up...). Mapped to HTTP 422. */
final class RuleViolation extends RuntimeException
{
}
