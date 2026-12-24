<?php

use App\Http\Controllers\Api\V1\AcademyController;
use App\Http\Controllers\Api\V1\AdminController;
use App\Http\Controllers\Api\V1\AuthController;
use App\Http\Controllers\Api\V1\CertificateController;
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
    Route::get('portfolio/{slug}', [PortfolioController::class, 'show'])->middleware('throttle:60,1');
    Route::get('certificates/verify/{publicId}', [CertificateController::class, 'verify'])->middleware('throttle:60,1');

    // Signed in (Sanctum bearer token)
    Route::middleware('auth:sanctum')->group(function () {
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

        // Not in the contract's route groups: proposed for owner approval (see ROUTE-MAPPING.md).
        Route::prefix('admin')->middleware('admin')->group(function () {
            Route::post('certificates/{publicId}/revoke', [AdminController::class, 'revoke']);
            Route::post('certificates/{publicId}/reissue', [AdminController::class, 'reissue']);
            Route::get('audit-log', [AdminController::class, 'auditLog']);
        });

        // Isolated game integration (owner decision: .NET verifier deferred). Off unless explicitly enabled.
        if (config('zeroday.game_api_enabled')) {
            require __DIR__.'/game.php';
        }
    });
});
