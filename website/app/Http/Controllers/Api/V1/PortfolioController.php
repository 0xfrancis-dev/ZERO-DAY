<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Services\AchievementService;
use App\Services\PortfolioService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class PortfolioController extends Controller
{
    /** Public. A private or unknown portfolio is indistinguishable: both return 404. */
    public function show(PortfolioService $portfolios, string $slug): JsonResponse
    {
        $p = $portfolios->forSlug($slug);
        abort_if($p === null, 404, 'Portfolio not found.');
        return response()->json(['portfolio' => $p]);
    }

    /** The caller's own achievements (all active ones, with award time when held). */
    public function achievements(Request $request, AchievementService $achievements): JsonResponse
    {
        return response()->json(['achievements' => $achievements->listFor($request->user())]);
    }
}
