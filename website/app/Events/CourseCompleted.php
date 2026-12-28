<?php

namespace App\Events;

use App\Models\Enrollment;
use Illuminate\Foundation\Events\Dispatchable;

/** Dispatched by the server only, after the rule that decides it has been satisfied. Never by a client. */
final class CourseCompleted
{
    use Dispatchable;

    public function __construct(
        public readonly Enrollment $enrollment,
    ) {
    }
}
