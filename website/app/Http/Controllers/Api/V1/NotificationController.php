<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Services\NotificationService;
use App\Support\Page;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class NotificationController extends Controller
{
    public function __construct(private readonly NotificationService $notifications)
    {
    }

    public function index(Request $request): JsonResponse
    {
        $p = $this->notifications->page($request->user(), $request->boolean('unread'), Page::perPage($request->query('per_page')));
        return response()->json(Page::of($p, fn ($n) => $this->notifications->present($n)) + ['unread_count' => $this->notifications->unreadCount($request->user())]);
    }

    public function read(Request $request, int $id): JsonResponse
    {
        if (!$this->notifications->markRead($request->user(), $id)) {
            return response()->json(['message' => 'Notification not found.'], 404);
        }
        return response()->json(['unread_count' => $this->notifications->unreadCount($request->user())]);
    }

    public function readAll(Request $request): JsonResponse
    {
        return response()->json(['marked' => $this->notifications->markAllRead($request->user()), 'unread_count' => 0]);
    }
}
