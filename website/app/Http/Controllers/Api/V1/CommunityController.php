<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Services\CommunityService;
use App\Support\Page;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/** Plain-text discussion: topics with one level of replies. Writing needs a verified email; moderation is in StaffController. */
class CommunityController extends Controller
{
    public function __construct(private readonly CommunityService $community)
    {
    }

    public function index(Request $request): JsonResponse
    {
        $p = $this->community->topics(Page::perPage($request->query('per_page')));
        return response()->json(Page::of($p, fn ($t) => $this->community->present($t, true)));
    }

    public function show(int $id): JsonResponse
    {
        return $this->guard(fn () => $this->community->thread($id));
    }

    public function store(Request $request): JsonResponse
    {
        $data = $request->validate(['title' => ['required', 'string', 'min:3', 'max:120'], 'body' => ['required', 'string', 'min:2', 'max:2000']]);
        return $this->guard(fn () => ['post' => $this->community->present($this->community->create($request->user(), $data['title'], $data['body'], null))], 201);
    }

    public function reply(Request $request, int $id): JsonResponse
    {
        $data = $request->validate(['body' => ['required', 'string', 'min:2', 'max:2000']]);
        return $this->guard(fn () => ['post' => $this->community->present($this->community->create($request->user(), null, $data['body'], $id))], 201);
    }

    public function destroy(Request $request, int $id): JsonResponse
    {
        return $this->guard(function () use ($request, $id) {
            $this->community->removeOwn($request->user(), $id);
            return ['message' => 'Post removed.'];
        });
    }

    public function report(Request $request, int $id): JsonResponse
    {
        $data = $request->validate(['reason' => ['required', 'string', 'min:3', 'max:250']]);
        return $this->guard(function () use ($request, $id, $data) {
            $this->community->report($request->user(), $id, $data['reason']);
            return ['message' => 'Thank you. A moderator will review this.'];
        }, 202);
    }

    /** @param callable():array<string,mixed> $fn */
    private function guard(callable $fn, int $status = 200): JsonResponse
    {
        try {
            return response()->json($fn(), $status);
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        }
    }
}
