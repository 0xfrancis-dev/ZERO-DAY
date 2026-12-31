<?php

namespace App\Providers;

use App\Events\AssessmentPassed;
use App\Events\CourseCompleted;
use App\Events\LessonCompleted;
use App\Services\AchievementService;
use Illuminate\Support\Facades\Event;
use Illuminate\Support\ServiceProvider;

class AppServiceProvider extends ServiceProvider
{
    public function register(): void
    {
        // Sanctum 4 no longer loads its own migration (ignoreMigrations() was removed), so only the project's
        // personal_access_tokens migration exists. Nothing to switch off here.
    }

    public function boot(): void
    {
        // Integration values saved on the admin page (social keys, SMTP, download links) override .env. Never throws.
        app(\App\Services\SettingsService::class)->applyToConfig();

        // Achievements are awarded only here, on the server, after the event that proves them. Registered explicitly (not auto-discovered).
        Event::listen(LessonCompleted::class, fn (LessonCompleted $e) => app(AchievementService::class)->evaluate($e->enrollment->user));
        Event::listen(CourseCompleted::class, fn (CourseCompleted $e) => app(AchievementService::class)->evaluate($e->enrollment->user));
        Event::listen(AssessmentPassed::class, fn (AssessmentPassed $e) => app(AchievementService::class)->evaluate($e->user));
    }
}
