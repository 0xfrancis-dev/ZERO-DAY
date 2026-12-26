<?php

namespace App\Http\Controllers\Web;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Services\SocialAuthService;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Auth;

/** Browser flow for Google/Facebook. Providers are off until configured, and the account-linking rules live in SocialLinkPolicy. */
class SocialAuthController extends Controller
{
    public function redirect(string $provider, SocialAuthService $social): RedirectResponse
    {
        try {
            return $social->redirect($provider);
        } catch (RuleViolation $e) {
            return redirect()->route('login')->withErrors(['email' => $e->getMessage()]);
        }
    }

    /** Signed-in user wants to attach a provider. */
    public function redirectToLink(Request $request, string $provider, SocialAuthService $social): RedirectResponse
    {
        $request->session()->put('social_link', true);
        return $this->redirect($provider, $social);
    }

    public function callback(Request $request, string $provider, SocialAuthService $social): RedirectResponse
    {
        $linking = (bool) $request->session()->pull('social_link', false);
        try {
            $su = $social->fromCallback($provider);
            if ($linking && Auth::check()) {
                $social->linkToSignedIn($request->user(), $provider, $su);
                return redirect()->route('profile')->with('status', ucfirst($provider) . ' linked.');
            }
            $result = $social->resolve($provider, $su);
        } catch (RuleViolation $e) {
            return redirect()->route(Auth::check() ? 'profile' : 'login')->withErrors(['email' => $e->getMessage()]);
        } catch (\Throwable $e) {
            report($e);
            return redirect()->route('login')->withErrors(['email' => 'Sign-in with ' . ucfirst($provider) . ' did not complete. Please try again.']);
        }
        Auth::login($result['user']);
        $request->session()->regenerate();
        return redirect()->route('dashboard');
    }

    public function unlink(Request $request, string $provider, SocialAuthService $social): RedirectResponse
    {
        try {
            $social->unlink($request->user(), $provider);
        } catch (RuleViolation $e) {
            return back()->withErrors(['message' => $e->getMessage()]);
        }
        return back()->with('status', ucfirst($provider) . ' unlinked.');
    }
}
