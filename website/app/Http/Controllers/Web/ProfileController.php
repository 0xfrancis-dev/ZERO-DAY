<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Http\Requests\UpdateProfileRequest;
use App\Services\ProfileService;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;

class ProfileController extends Controller
{
    public function edit(Request $request, ProfileService $profiles): Response
    {
        $user = $request->user();
        $social = app(\App\Services\SocialAuthService::class);
        return Inertia::render('Profile', [
            'profile' => $profiles->present($user),
            'social' => ['available' => $social->enabled(), 'linked' => $user->socialAccounts()->pluck('provider')->all()],
        ]);
    }

    public function update(UpdateProfileRequest $request, ProfileService $profiles): RedirectResponse
    {
        $profiles->update($request->user(), $request->validated());
        return back()->with('status', 'Profile saved.');
    }
}
