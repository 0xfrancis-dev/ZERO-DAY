<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Services\CommunityService;
use App\Support\Page;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;

class CommunityController extends Controller
{
    public function __construct(private readonly CommunityService $community)
    {
    }

    public function index(Request $request): Response
    {
        $p = $this->community->topics(20);
        return Inertia::render('Community/Index', ['topics' => Page::of($p, fn ($t) => $this->community->present($t, true)), 'can_post' => $request->user()->hasVerifiedEmail()]);
    }

    public function show(Request $request, int $id): Response
    {
        $t = $this->community->thread($id);
        return Inertia::render('Community/Topic', $t + ['can_post' => $request->user()->hasVerifiedEmail()]);
    }

    public function store(Request $request): RedirectResponse
    {
        $data = $request->validate(['title' => ['required', 'string', 'min:3', 'max:120'], 'body' => ['required', 'string', 'min:2', 'max:2000']]);
        $post = $this->community->create($request->user(), $data['title'], $data['body'], null);
        return redirect()->route('community.topic', $post->id);
    }

    public function reply(Request $request, int $id): RedirectResponse
    {
        $data = $request->validate(['body' => ['required', 'string', 'min:2', 'max:2000']]);
        $this->community->create($request->user(), null, $data['body'], $id);
        return back()->with('status', 'Reply posted.');
    }

    public function destroy(Request $request, int $id): RedirectResponse
    {
        $this->community->removeOwn($request->user(), $id);
        return redirect()->route('community')->with('status', 'Post removed.');
    }

    public function report(Request $request, int $id): RedirectResponse
    {
        $data = $request->validate(['reason' => ['required', 'string', 'min:3', 'max:250']]);
        $this->community->report($request->user(), $id, $data['reason']);
        return back()->with('status', 'Thank you. A moderator will review this.');
    }
}
