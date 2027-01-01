<?php

use App\Http\Controllers\Web\AcademyController;
use App\Http\Controllers\Web\AdminController;
use App\Http\Controllers\Web\CommunityController;
use App\Http\Controllers\Web\EmailVerificationController;
use App\Http\Controllers\Web\NotificationController;
use App\Http\Controllers\Web\SocialAuthController;
use App\Http\Controllers\Web\AuthController;
use App\Http\Controllers\Web\DashboardController;
use App\Http\Controllers\Web\PasswordResetController;
use App\Http\Controllers\Web\ProfileController;
use Illuminate\Support\Facades\Route;
use Inertia\Inertia;

Route::get('/', function () {
    // Real counts from the database (fall back to nothing if it is not migrated yet).
    try {
        $stats = ['programmes' => \App\Models\Course::where('published', true)->count(), 'lessons' => \App\Models\Lesson::where('published', true)->count()];
    } catch (\Throwable) {
        $stats = null;
    }
    return Inertia::render('Home', ['stats' => $stats]);
})->name('home');
Route::get('game', fn () => Inertia::render('Game'))->name('game');
Route::get('download', fn () => Inertia::render('Download', ['downloads' => collect(config('zeroday.downloads'))->map(fn ($v) => filled($v) ? $v : null)->all()]))->name('download');
Route::get('portfolio/{slug}', function (string $slug) {
    $p = app(\App\Services\PortfolioService::class)->forSlug($slug);
    abort_if($p === null, 404);
    return Inertia::render('Portfolio', ['portfolio' => $p]);
})->name('portfolio');
Route::get('verify/{publicId?}', fn (?string $publicId = null) => Inertia::render('Verify', ['publicId' => $publicId]))->name('verify');

// The emailed link: the signed URL is the proof, so it works without being signed in.
Route::get('email/verify/{id}/{hash}', [EmailVerificationController::class, 'verify'])->middleware(['signed', 'throttle:6,1'])->name('verification.verify');

// Google / Facebook (off until configured). The callback serves both sign-in and "link to my account".
Route::get('auth/{provider}/callback', [SocialAuthController::class, 'callback'])->whereIn('provider', ['google', 'facebook'])->middleware('throttle:20,1');

Route::middleware('guest')->group(function () {
    Route::get('auth/{provider}/redirect', [SocialAuthController::class, 'redirect'])->whereIn('provider', ['google', 'facebook'])->middleware('throttle:20,1');
    Route::get('login', [AuthController::class, 'showLogin'])->name('login');
    Route::post('login', [AuthController::class, 'login'])->middleware('throttle:10,1');
    Route::get('register', [AuthController::class, 'showRegister'])->name('register');
    Route::post('register', [AuthController::class, 'register'])->middleware('throttle:5,1');
    Route::get('forgot-password', [PasswordResetController::class, 'showForgot'])->name('password.request');
    Route::post('forgot-password', [PasswordResetController::class, 'sendLink'])->middleware('throttle:5,1');
    Route::get('reset-password/{token}', [PasswordResetController::class, 'showReset'])->name('password.reset');
    Route::post('reset-password', [PasswordResetController::class, 'reset'])->middleware('throttle:5,1');
});

Route::middleware('auth')->group(function () {
    Route::post('logout', [AuthController::class, 'logout'])->name('logout');
    Route::get('dashboard', DashboardController::class)->name('dashboard');
    Route::get('profile', [ProfileController::class, 'edit'])->name('profile');
    Route::patch('profile', [ProfileController::class, 'update'])->middleware('throttle:20,1');

    Route::prefix('academy')->group(function () {
        Route::get('/', [AcademyController::class, 'index'])->name('academy');
        Route::get('lessons/{key}', [AcademyController::class, 'lesson'])->name('academy.lesson');
        Route::post('lessons/{key}/complete', [AcademyController::class, 'complete'])->middleware('throttle:60,1');
        Route::get('assessments/{key}', [AcademyController::class, 'assessment'])->name('academy.assessment');
        Route::post('assessments/{key}', [AcademyController::class, 'submitAssessment'])->middleware('throttle:20,1');
        Route::get('{course}', [AcademyController::class, 'course'])->name('academy.course');
        Route::post('{course}/enroll', [AcademyController::class, 'enroll'])->middleware('throttle:20,1');
        Route::delete('{course}/enroll', [AcademyController::class, 'withdraw'])->middleware('throttle:20,1');
    });
    Route::get('certificates', [AcademyController::class, 'certificates'])->name('certificates');
});

Route::middleware('auth')->group(function () {
    Route::get('email/verify', [EmailVerificationController::class, 'notice'])->name('verification.notice');
    Route::post('email/verification-notification', [EmailVerificationController::class, 'resend'])->middleware('throttle:3,1')->name('verification.send');

    Route::get('profile/social/{provider}/redirect', [SocialAuthController::class, 'redirectToLink'])->whereIn('provider', ['google', 'facebook'])->middleware('throttle:20,1');
    Route::delete('profile/social/{provider}', [SocialAuthController::class, 'unlink'])->whereIn('provider', ['google', 'facebook']);

    Route::get('certificates/{publicId}/pdf', [\App\Http\Controllers\Api\V1\CertificateController::class, 'pdf'])->middleware('throttle:20,1');

    Route::get('notifications', [NotificationController::class, 'index'])->name('notifications');
    Route::post('notifications/read-all', [NotificationController::class, 'readAll']);
    Route::post('notifications/{id}/read', [NotificationController::class, 'read'])->whereNumber('id');

    Route::prefix('community')->group(function () {
        Route::get('/', [CommunityController::class, 'index'])->name('community');
        Route::get('{id}', [CommunityController::class, 'show'])->whereNumber('id')->name('community.topic');
        Route::post('/', [CommunityController::class, 'store'])->middleware('throttle:10,1');
        Route::post('{id}/replies', [CommunityController::class, 'reply'])->whereNumber('id')->middleware('throttle:20,1');
        Route::delete('{id}', [CommunityController::class, 'destroy'])->whereNumber('id');
        Route::post('{id}/report', [CommunityController::class, 'report'])->whereNumber('id')->middleware('throttle:10,1');
    });

    Route::prefix('admin')->middleware('staff')->group(function () {
        Route::get('/', [AdminController::class, 'index'])->name('admin');
        Route::get('users', [AdminController::class, 'users'])->middleware('permission:users.manage');
        Route::put('users/{id}/roles', [AdminController::class, 'setRoles'])->whereNumber('id')->middleware('permission:users.manage');
        Route::get('courses', [AdminController::class, 'courses'])->middleware('permission:content.manage');
        Route::put('courses/{key}/published', [AdminController::class, 'setPublished'])->middleware('permission:content.manage');
        Route::get('certificates', [AdminController::class, 'certificates'])->middleware('permission:certificates.manage');
        Route::post('certificates/{publicId}/revoke', [AdminController::class, 'revoke'])->middleware('permission:certificates.manage');
        Route::post('certificates/{publicId}/reissue', [AdminController::class, 'reissue'])->middleware('permission:certificates.manage');
        Route::get('community', [AdminController::class, 'community'])->middleware('permission:community.moderate');
        Route::post('community/reports/{id}/resolve', [AdminController::class, 'resolveReport'])->whereNumber('id')->middleware('permission:community.moderate');
        Route::get('integrations', [AdminController::class, 'integrations'])->middleware('permission:settings.manage');
        Route::put('integrations', [AdminController::class, 'saveIntegrations'])->middleware(['permission:settings.manage', 'throttle:20,1']);
        Route::post('integrations/test-mail', [AdminController::class, 'testMail'])->middleware(['permission:settings.manage', 'throttle:5,1']);
        Route::get('audit', [AdminController::class, 'audit'])->middleware('permission:audit.view');
        Route::post('broadcast', [AdminController::class, 'broadcast'])->middleware(['permission:notifications.broadcast', 'throttle:5,1']);
    });
});
