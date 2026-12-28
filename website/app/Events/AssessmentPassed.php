<?php

namespace App\Events;

use App\Models\Assessment;
use App\Models\User;
use Illuminate\Foundation\Events\Dispatchable;

/** Dispatched by the server only, after the rule that decides it has been satisfied. Never by a client. */
final class AssessmentPassed
{
    use Dispatchable;

    public function __construct(
        public readonly User $user,
        public readonly Assessment $assessment,
    ) {
    }
}
