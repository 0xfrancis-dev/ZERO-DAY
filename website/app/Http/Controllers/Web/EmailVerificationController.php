<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Models\AuditLog;
use App\Models\User;
use Illuminate\Auth\Events\Verified;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Auth;
use Inertia\Inertia;
use Inertia\Response;

class EmailVerificationController extends Controller
{
    public function notice(Request $request): Response|RedirectResponse
    {
        return $request->user()->hasVerifiedEmail() ? redirect()->route('dashboard') : Inertia::render('Auth/VerifyEmail');
    }

    /**
     * The link in the email. The signed URL is the proof, so it works from any browser or device (for example a phone
     * opening the email) without being signed in; the hash ties it to this exact email address.
     */
    public function verify(Request $request, int $id, string $hash): RedirectResponse
    {
        $user = User::findOrFail($id);
        abort_unless(hash_equals(sha1($user->getEmailForVerification()), $hash), 403, 'This verification link does not match the account.');
        if (!$user->hasVerifiedEmail() && $user->markEmailAsVerified()) {
            event(new Verified($user));
            AuditLog::record($user->id, 'auth.email_verified', 'user', (string) $user->id);
        }
        return redirect(Auth::check() ? route('dashboard') : route('login'))->with('status', 'Your email address is verified.');
    }

    public function resend(Request $request): RedirectResponse
    {
        if (!$request->user()->hasVerifiedEmail()) {
            $request->user()->sendEmailVerificationNotification();
        }
        return back()->with('status', 'Verification email sent. Check your inbox.');
    }
}
