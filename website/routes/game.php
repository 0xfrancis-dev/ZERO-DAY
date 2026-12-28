<?php

use App\Http\Controllers\Api\V1\GameController;
use Illuminate\Support\Facades\Route;

/*
| GAME ROUTES. Included from routes/api.php inside the authenticated v1 group when config('zeroday.game_api_enabled')
| (env ZERODAY_GAME_API_ENABLED, default true). They depend on the .NET verifier (config('zeroday.verifier')); when it is
| not installed they answer 503 and nothing else in the application is affected. Cloud saves do NOT need the verifier and
| live in routes/api.php.
*/
Route::prefix('career')->group(function () {
    Route::get('/', [GameController::class, 'career']);
    Route::get('salary', [GameController::class, 'salary']);
    Route::post('promote', [GameController::class, 'promote'])->middleware('throttle:10,1');
});

Route::prefix('game')->group(function () {
    Route::get('missions', [GameController::class, 'missions']);
    Route::post('attempts', [GameController::class, 'start'])->middleware('throttle:30,1');
    Route::post('attempts/{attemptId}/submit', [GameController::class, 'submit'])->whereNumber('attemptId')->middleware('throttle:20,1');
});
