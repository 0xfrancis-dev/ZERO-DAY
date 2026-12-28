<?php

namespace App\Events;

use App\Models\Enrollment;
use App\Models\Lesson;
use Illuminate\Foundation\Events\Dispatchable;

/** Dispatched by the server only, after the rule that decides it has been satisfied. Never by a client. */
final class LessonCompleted
{
    use Dispatchable;

    public function __construct(
        public readonly Enrollment $enrollment,
        public readonly Lesson $lesson,
    ) {
    }
}
