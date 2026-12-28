<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\Game\VerifierException;
use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Services\GameService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/**
 * The game's only way to change official progress. Note what is NOT here: there is no endpoint that accepts a score,
 * rank, balance or certificate. Clients submit a transcript; the server replays it.
 */
class GameController extends Controller
{
    public function __construct(private readonly GameService $game)
    {
    }

    public function career(Request $request): JsonResponse
    {
        return $this->guard(fn () => $this->game->career($request->user()));
    }

    /** Server-recorded mission results plus the fictional ladder and pay history. Nothing here is writable by clients. */
    public function missions(Request $request): JsonResponse
    {
        return $this->guard(fn () => ['missions' => $this->game->missions($request->user())]);
    }

    public function salary(Request $request): JsonResponse
    {
        return $this->guard(fn () => ['salary_records' => $this->game->salaryRecords($request->user()), 'promotions' => $this->game->history($request->user())]);
    }

    public function start(Request $request): JsonResponse
    {
        $data = $request->validate([
            'mission_id' => ['required', 'string', 'regex:/^M\d{2}$/'],
            'difficulty' => ['required', 'in:Beginner,Advanced'],
        ]);
        return $this->guard(fn () => $this->game->startAttempt($request->user(), $data['mission_id'], $data['difficulty']), 201);
    }

    public function submit(Request $request, int $attemptId): JsonResponse
    {
        $data = $request->validate([
            'transcript' => ['required', 'array', 'min:1', 'max:3000'],
            'transcript.*.k' => ['required', 'in:cmd,talk'],
            'transcript.*.t' => ['required', 'string', 'max:600'],
            'transcript.*.n' => ['nullable', 'string', 'max:32'],
            'transcript.*.c' => ['nullable', 'integer', 'min:0', 'max:100000'],
        ]);

        // Rebuild each entry from the validated keys only, so no extra client-supplied fields reach the verifier.
        $transcript = array_map(static fn (array $e): array => [
            'k' => $e['k'], 't' => $e['t'], 'n' => $e['n'] ?? '', 'c' => (int) ($e['c'] ?? 0),
        ], array_values($data['transcript']));

        return $this->guard(function () use ($request, $attemptId, $transcript) {
            $r = $this->game->submitAttempt($request->user(), $attemptId, $transcript);
            return $r;
        }, 200, true);
    }

    public function promote(Request $request): JsonResponse
    {
        return $this->guard(fn () => $this->game->promote($request->user()));
    }

    /** @param callable():array<string,mixed> $fn */
    private function guard(callable $fn, int $status = 200, bool $acceptedFlag = false): JsonResponse
    {
        try {
            $body = $fn();
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], 422);
        } catch (VerifierException $e) {
            // The game logic service is down or missing. Say so plainly; never invent a result.
            report($e);
            return response()->json(['message' => 'The game service is unavailable right now. Please try again shortly.'], 503);
        }
        if ($acceptedFlag && !($body['accepted'] ?? false)) {
            return response()->json(['message' => $body['error'] ?? 'Rejected.'], 422);
        }
        return response()->json($body, $status);
    }
}
