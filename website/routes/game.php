<?php

use App\Http\Controllers\Api\V1\GameController;
use Illuminate\Support\Facades\Route;

/*
| ISOLATED GAME ROUTES. Included from routes/api.php inside the authenticated v1 group, only when
| config('zeroday.game_api_enabled') is true (env ZERODAY_GAME_API_ENABLED). They depend on the .NET verifier
| (config('zeroday.verifier')), whose integration is deferred. Nothing else in the application depends on this file.
*/
Route::prefix('career')->group(function () {
    Route::get('/', [GameController::class, 'career']);
    Route::post('promote', [GameController::class, 'promote'])->middleware('throttle:10,1');
});

Route::prefix('game')->group(function () {
    Route::post('attempts', [GameController::class, 'start'])->middleware('throttle:30,1');
    Route::post('attempts/{attemptId}/submit', [GameController::class, 'submit'])->whereNumber('attemptId')->middleware('throttle:20,1');
});
