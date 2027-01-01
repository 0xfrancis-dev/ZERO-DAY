<?php

use App\Http\Controllers\Api\V1\AcademyController;
use App\Http\Controllers\Api\V1\AdminController;
use App\Http\Controllers\Api\V1\AuthController;
use App\Http\Controllers\Api\V1\CertificateController;
use App\Http\Controllers\Api\V1\CloudSaveController;
use App\Http\Controllers\Api\V1\CommunityController;
use App\Http\Controllers\Api\V1\NotificationController;
use App\Http\Controllers\Api\V1\SocialAuthController;
use App\Http\Controllers\Api\V1\StaffController;
use App\Http\Controllers\Api\V1\LearningController;
use App\Http\Controllers\Api\V1\PortfolioController;
use Illuminate\Support\Facades\Route;

/*
|--------------------------------------------------------------------------
| ZERO//DAY API v1  (Laravel adds the /api prefix, so these are /api/v1/...)
|--------------------------------------------------------------------------
| Paths follow the route groups in shared/SHARED-CONTRACT.md section 2. The mapping from the original archive
| paths is recorded in website/docs/ROUTE-MAPPING.md. Game/career routes live in routes/game.php and are only
| loaded when ZERODAY_GAME_API_ENABLED=true (see that file).
*/
Route::prefix('v1')->group(function () {
    // Public
    Route::post('auth/register', [AuthController::class, 'register'])->middleware('throttle:5,1');
    Route::post('auth/login', [AuthController::class, 'login'])->middleware('throttle:10,1');
    Route::post('auth/forgot-password', [AuthController::class, 'forgotPassword'])->middleware('throttle:5,1');
    Route::post('auth/reset-password', [AuthController::class, 'resetPassword'])->middleware('throttle:5,1');
    Route::get('auth/social/providers', [SocialAuthController::class, 'providers']);
    Route::post('auth/social/{provider}', [SocialAuthController::class, 'exchange'])->middleware('throttle:10,1');
    Route::get('portfolio/{slug}', [PortfolioController::class, 'show'])->middleware('throttle:60,1');
    Route::get('certificates/verify/{publicId}', [CertificateController::class, 'verify'])->middleware('throttle:60,1');

    // Signed in (Sanctum bearer token)
    Route::middleware('auth:sanctum')->group(function () {
        Route::post('auth/email/resend', [AuthController::class, 'resendVerification'])->middleware('throttle:3,1');
        Route::post('profile/social/{provider}', [SocialAuthController::class, 'link'])->middleware('throttle:10,1');
        Route::delete('profile/social/{provider}', [SocialAuthController::class, 'unlink']);
        Route::post('auth/logout', [AuthController::class, 'logout']);
        Route::get('auth/me', [AuthController::class, 'me']);
        Route::get('profile', [AuthController::class, 'me']);
        Route::get('profile/achievements', [PortfolioController::class, 'achievements']);
        Route::patch('profile', [AuthController::class, 'updateProfile'])->middleware('throttle:20,1');

        Route::get('courses', [AcademyController::class, 'courses']);
        Route::get('courses/{key}', [LearningController::class, 'course']);

        Route::prefix('academy')->group(function () {
            Route::get('progress', [LearningController::class, 'progress']);
            Route::post('courses/{key}/enroll', [LearningController::class, 'enroll'])->middleware('throttle:20,1');
            Route::delete('courses/{key}/enroll', [LearningController::class, 'withdraw'])->middleware('throttle:20,1');
            Route::get('lessons/{key}', [LearningController::class, 'lesson']);
            Route::post('lessons/{key}/complete', [LearningController::class, 'complete'])->middleware('throttle:60,1');
        });

        Route::get('assessments/{key}', [AcademyController::class, 'assessment']);
        Route::post('assessments/{key}/submit', [AcademyController::class, 'submit'])->middleware('throttle:20,1');

        Route::get('certificates', [CertificateController::class, 'mine']);
        Route::get('certificates/{publicId}/pdf', [CertificateController::class, 'pdf'])->middleware('throttle:20,1');

        Route::get('notifications', [NotificationController::class, 'index']);
        Route::post('notifications/read-all', [NotificationController::class, 'readAll']);
        Route::post('notifications/{id}/read', [NotificationController::class, 'read'])->whereNumber('id');

        Route::prefix('community')->group(function () {
            Route::get('posts', [CommunityController::class, 'index']);
            Route::get('posts/{id}', [CommunityController::class, 'show'])->whereNumber('id');
            Route::post('posts', [CommunityController::class, 'store'])->middleware('throttle:10,1');
            Route::post('posts/{id}/replies', [CommunityController::class, 'reply'])->whereNumber('id')->middleware('throttle:20,1');
            Route::delete('posts/{id}', [CommunityController::class, 'destroy'])->whereNumber('id');
            Route::post('posts/{id}/report', [CommunityController::class, 'report'])->whereNumber('id')->middleware('throttle:10,1');
        });

        // Cloud saves (client state only; does not need the verifier).
        Route::prefix('game/saves')->group(function () {
            Route::get('/', [CloudSaveController::class, 'index']);
            Route::get('{slot}', [CloudSaveController::class, 'show']);
            Route::put('{slot}', [CloudSaveController::class, 'put'])->middleware('throttle:30,1');
            Route::delete('{slot}', [CloudSaveController::class, 'destroy']);
        });

        // Staff area (not a contract route group: proposed for owner approval, see ROUTE-MAPPING.md).
        // `staff` lets any role holder in; each route then needs its own permission.
        Route::prefix('admin')->middleware('staff')->group(function () {
            Route::get('stats', [StaffController::class, 'stats']);
            Route::get('users', [StaffController::class, 'users'])->middleware('permission:users.manage');
            Route::get('roles', [StaffController::class, 'roles'])->middleware('permission:users.manage');
            Route::put('users/{id}/roles', [StaffController::class, 'setRoles'])->whereNumber('id')->middleware('permission:users.manage');
            Route::get('courses', [StaffController::class, 'courses'])->middleware('permission:content.manage');
            Route::put('courses/{key}/published', [StaffController::class, 'setPublished'])->middleware('permission:content.manage');
            Route::get('certificates', [StaffController::class, 'certificates'])->middleware('permission:certificates.manage');
            Route::post('certificates/{publicId}/revoke', [AdminController::class, 'revoke'])->middleware('permission:certificates.manage');
            Route::post('certificates/{publicId}/reissue', [AdminController::class, 'reissue'])->middleware('permission:certificates.manage');
            Route::get('audit-log', [StaffController::class, 'auditLog'])->middleware('permission:audit.view');
            Route::post('notifications/broadcast', [StaffController::class, 'broadcast'])->middleware(['permission:notifications.broadcast', 'throttle:5,1']);
            Route::get('settings', [StaffController::class, 'settings'])->middleware('permission:settings.manage');
            Route::put('settings', [StaffController::class, 'updateSettings'])->middleware(['permission:settings.manage', 'throttle:20,1']);
            Route::post('settings/test-mail', [StaffController::class, 'testMail'])->middleware(['permission:settings.manage', 'throttle:5,1']);
            Route::get('community/reports', [StaffController::class, 'reports'])->middleware('permission:community.moderate');
            Route::post('community/reports/{id}/resolve', [StaffController::class, 'resolveReport'])->whereNumber('id')->middleware('permission:community.moderate');
            Route::put('community/posts/{id}/status', [StaffController::class, 'setPostStatus'])->whereNumber('id')->middleware('permission:community.moderate');
        });

        // Isolated game integration (owner decision: .NET verifier deferred). Off unless explicitly enabled.
        if (config('zeroday.game_api_enabled')) {
            require __DIR__.'/game.php';
        }
    });
});
