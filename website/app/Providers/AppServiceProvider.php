<?php

namespace App\Providers;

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
        //
    }
}
