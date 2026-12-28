<?php

use Illuminate\Support\Facades\Artisan;

Artisan::command('zeroday:about', function () {
    $this->info('ZERO//DAY Academy backend. Certificates are platform-issued learning credentials.');
})->purpose('Show what this backend is');
