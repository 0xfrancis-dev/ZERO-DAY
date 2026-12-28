<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Models\AuditLog;
use App\Models\User;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Auth;
use Illuminate\Support\Facades\Hash;
use Illuminate\Validation\Rules\Password;
use Illuminate\Validation\ValidationException;
use Inertia\Inertia;
use Inertia\Response;

/** Browser authentication: Laravel session + CSRF (contract section 3). Native clients use the Sanctum token routes instead. */
class AuthController extends Controller
{
    public function showLogin(): Response
    {
        return Inertia::render('Auth/Login', ['providers' => app(\App\Services\SocialAuthService::class)->enabled()]);
    }

    public function showRegister(): Response
    {
        return Inertia::render('Auth/Register', ['providers' => app(\App\Services\SocialAuthService::class)->enabled()]);
    }

    public function register(Request $request): RedirectResponse
    {
        $data = $request->validate([
            'name' => ['required', 'string', 'min:2', 'max:80'],
            'email' => ['required', 'email:rfc', 'max:190', 'unique:users,email'],
            'password' => ['required', 'confirmed', Password::min(10)->letters()->numbers()],
        ]);

        $user = User::create(['name' => $data['name'], 'email' => $data['email'], 'password' => Hash::make($data['password'])]);
        AuditLog::record($user->id, 'auth.register', 'user', (string) $user->id, ['channel' => 'web']);
        try {
            $user->sendEmailVerificationNotification();
        } catch (\Throwable $e) {
            report($e); // a mail outage must not stop someone registering; they can request the email again
        }

        Auth::login($user);
        $request->session()->regenerate();

        return redirect()->route('dashboard');
    }

    public function login(Request $request): RedirectResponse
    {
        $data = $request->validate([
            'email' => ['required', 'email'],
            'password' => ['required', 'string', 'max:200'],
        ]);

        if (!Auth::attempt($data, (bool) $request->boolean('remember'))) {
            $user = User::where('email', $data['email'])->first();
            AuditLog::record($user?->id, 'auth.login_failed', 'user', $user ? (string) $user->id : null, ['channel' => 'web']);
            // One generic message for "no such user" and "wrong password" so accounts cannot be probed.
            throw ValidationException::withMessages(['email' => 'These credentials do not match our records.']);
        }

        $request->session()->regenerate();
        AuditLog::record($request->user()->id, 'auth.login', 'user', (string) $request->user()->id, ['channel' => 'web']);

        return redirect()->intended(route('dashboard'));
    }

    public function logout(Request $request): RedirectResponse
    {
        Auth::guard('web')->logout();
        $request->session()->invalidate();
        $request->session()->regenerateToken();

        return redirect()->route('home');
    }
}
