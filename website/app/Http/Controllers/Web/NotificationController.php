<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Services\NotificationService;
use App\Support\Page;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;

class NotificationController extends Controller
{
    public function __construct(private readonly NotificationService $notifications)
    {
    }

    public function index(Request $request): Response
    {
        $p = $this->notifications->page($request->user(), false, 20);
        return Inertia::render('Notifications', ['notifications' => Page::of($p, fn ($n) => $this->notifications->present($n))]);
    }

    public function read(Request $request, int $id): RedirectResponse
    {
        $this->notifications->markRead($request->user(), $id);
        return back();
    }

    public function readAll(Request $request): RedirectResponse
    {
        $this->notifications->markAllRead($request->user());
        return back();
    }
}
