<?php

namespace App\Providers;

use App\Events\AssessmentPassed;
use App\Events\CourseCompleted;
use App\Events\LessonCompleted;
use App\Services\AchievementService;
use Illuminate\Support\Facades\Event;
use Illuminate\Support\ServiceProvider;
use Laravel\Sanctum\Sanctum;

class AppServiceProvider extends ServiceProvider
{
    public function register(): void
    {
        // This project ships its own personal_access_tokens migration; stop Sanctum adding a second one.
        Sanctum::ignoreMigrations();
    }

    public function boot(): void
    {
        // Achievements are awarded only here, on the server, after the event that proves them. Registered explicitly (not auto-discovered).
        Event::listen(LessonCompleted::class, fn (LessonCompleted $e) => app(AchievementService::class)->evaluate($e->enrollment->user));
        Event::listen(CourseCompleted::class, fn (CourseCompleted $e) => app(AchievementService::class)->evaluate($e->enrollment->user));
        Event::listen(AssessmentPassed::class, fn (AssessmentPassed $e) => app(AchievementService::class)->evaluate($e->user));
    }
}
