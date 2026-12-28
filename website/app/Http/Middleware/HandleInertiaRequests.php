<?php

namespace App\Http\Middleware;

use Illuminate\Http\Request;
use Inertia\Middleware;

class HandleInertiaRequests extends Middleware
{
    protected $rootView = 'app';

    /** @return array<string,mixed> */
    public function share(Request $request): array
    {
        return array_merge(parent::share($request), [
            'auth' => ['user' => $request->user() ? [
                'name' => $request->user()->name, 'email' => $request->user()->email, 'is_admin' => (bool) $request->user()->is_admin,
                'email_verified' => $request->user()->hasVerifiedEmail(), 'is_staff' => $request->user()->isStaff(),
                'unread' => fn () => app(\App\Services\NotificationService::class)->unreadCount($request->user()),
            ] : null],
            'flash' => ['status' => fn () => $request->session()->get('status'), 'result' => fn () => $request->session()->get('result')],
            'app' => ['name' => config('app.name'), 'disclaimer' => config('zeroday.disclaimer'), 'content_reviewed' => (bool) config('zeroday.content_reviewed')],
        ]);
    }
}
