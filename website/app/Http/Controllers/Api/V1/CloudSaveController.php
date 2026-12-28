<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Services\CloudSaveService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/**
 * Cloud saves for the game. A save is the client's own state; the server stores it, versions it and returns it.
 * It can never change rank, score, balance or certificates (those come only from the verifier).
 */
class CloudSaveController extends Controller
{
    public function __construct(private readonly CloudSaveService $saves)
    {
    }

    public function index(Request $request): JsonResponse
    {
        return response()->json(['saves' => $this->saves->list($request->user())]);
    }

    public function show(Request $request, string $slot): JsonResponse
    {
        $save = $this->saves->get($request->user(), $this->slot($slot));
        return $save === null ? response()->json(['message' => 'No save in that slot.'], 404) : response()->json(['save' => $this->saves->present($save, true)]);
    }

    public function put(Request $request, string $slot): JsonResponse
    {
        $data = $request->validate([
            'payload' => ['required', 'string'], 'base_version' => ['nullable', 'integer', 'min:0'], 'device_name' => ['nullable', 'string', 'max:60'],
        ]);
        try {
            $save = $this->saves->put($request->user(), $this->slot($slot), $data['payload'], isset($data['base_version']) ? (int) $data['base_version'] : null, $data['device_name'] ?? null);
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        }
        return response()->json(['save' => $save]);
    }

    public function destroy(Request $request, string $slot): JsonResponse
    {
        return $this->saves->delete($request->user(), $this->slot($slot)) ? response()->json(['message' => 'Save deleted.']) : response()->json(['message' => 'No save in that slot.'], 404);
    }

    private function slot(string $slot): string
    {
        abort_unless(preg_match('/^[a-z0-9_-]{1,24}$/', $slot) === 1, 404);
        return $slot;
    }
}
