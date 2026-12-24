<?php

use App\Http\Controllers\Web\AcademyController;
use App\Http\Controllers\Web\AuthController;
use App\Http\Controllers\Web\DashboardController;
use App\Http\Controllers\Web\PasswordResetController;
use App\Http\Controllers\Web\ProfileController;
use Illuminate\Support\Facades\Route;
use Inertia\Inertia;

Route::get('/', fn () => Inertia::render('Home'))->name('home');
Route::get('portfolio/{slug}', function (string $slug) {
    $p = app(\App\Services\PortfolioService::class)->forSlug($slug);
    abort_if($p === null, 404);
    return Inertia::render('Portfolio', ['portfolio' => $p]);
})->name('portfolio');
Route::get('verify/{publicId?}', fn (?string $publicId = null) => Inertia::render('Verify', ['publicId' => $publicId]))->name('verify');

Route::middleware('guest')->group(function () {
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
