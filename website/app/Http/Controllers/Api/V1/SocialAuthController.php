<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Services\SocialAuthService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/**
 * Social sign-in for native clients. The app/game obtains a provider access token itself (Google/Facebook SDK) and
 * exchanges it here for a ZERO//DAY token. The website uses the redirect flow in Web\SocialAuthController.
 */
class SocialAuthController extends Controller
{
    public function providers(SocialAuthService $social): JsonResponse
    {
        return response()->json(['providers' => $social->enabled()]);
    }

    public function exchange(Request $request, string $provider, SocialAuthService $social): JsonResponse
    {
        $data = $request->validate(['access_token' => ['required', 'string', 'max:4096'], 'device_name' => ['nullable', 'string', 'max:60']]);
        try {
            $result = $social->resolve($provider, $social->fromToken($provider, $data['access_token']));
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        } catch (\Throwable $e) {
            report($e);
            return response()->json(['message' => 'The provider did not accept that token.'], 401);
        }
        $user = $result['user'];
        return response()->json([
            'token' => $user->createToken($data['device_name'] ?? 'client')->plainTextToken,
            'user' => ['name' => $user->name, 'email' => $user->email, 'email_verified' => $user->hasVerifiedEmail(), 'is_admin' => (bool) $user->is_admin],
            'created' => $result['created'],
        ], $result['created'] ? 201 : 200);
    }

    public function link(Request $request, string $provider, SocialAuthService $social): JsonResponse
    {
        $data = $request->validate(['access_token' => ['required', 'string', 'max:4096']]);
        try {
            $social->linkToSignedIn($request->user(), $provider, $social->fromToken($provider, $data['access_token']));
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        } catch (\Throwable $e) {
            report($e);
            return response()->json(['message' => 'The provider did not accept that token.'], 401);
        }
        return response()->json(['message' => ucfirst($provider) . ' linked.']);
    }

    public function unlink(Request $request, string $provider, SocialAuthService $social): JsonResponse
    {
        try {
            $social->unlink($request->user(), $provider);
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        }
        return response()->json(['message' => ucfirst($provider) . ' unlinked.']);
    }
}
