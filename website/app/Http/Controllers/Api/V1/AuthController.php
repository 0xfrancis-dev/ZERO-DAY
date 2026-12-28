<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Models\AuditLog;
use App\Models\User;
use App\Http\Requests\UpdateProfileRequest;
use App\Services\AccountRecoveryService;
use App\Services\CertificateService;
use App\Services\ProfileService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Hash;
use Illuminate\Validation\Rules\Password;
use Illuminate\Validation\ValidationException;

/** Token auth for the game and the mobile app (Laravel Sanctum personal access tokens). */
class AuthController extends Controller
{
    public function register(Request $request): JsonResponse
    {
        $data = $request->validate([
            'name' => ['required', 'string', 'min:2', 'max:80'],
            'email' => ['required', 'email:rfc', 'max:190', 'unique:users,email'],
            'password' => ['required', 'confirmed', Password::min(10)->letters()->numbers()],
            'device_name' => ['nullable', 'string', 'max:60'],
        ]);

        $user = User::create(['name' => $data['name'], 'email' => $data['email'], 'password' => Hash::make($data['password'])]);
        AuditLog::record($user->id, 'auth.register', 'user', (string) $user->id);
        try {
            $user->sendEmailVerificationNotification();
        } catch (\Throwable $e) {
            report($e); // a mail outage must not stop someone registering; they can request the email again
        }

        return response()->json(['token' => $user->createToken($data['device_name'] ?? 'client')->plainTextToken, 'user' => $this->publicUser($user)], 201);
    }

    public function login(Request $request): JsonResponse
    {
        $data = $request->validate([
            'email' => ['required', 'email'],
            'password' => ['required', 'string', 'max:200'],
            'device_name' => ['nullable', 'string', 'max:60'],
        ]);

        $user = User::where('email', $data['email'])->first();
        // One generic message for "no such user" and "wrong password" so accounts cannot be probed.
        if ($user === null || !Hash::check($data['password'], $user->password)) {
            AuditLog::record($user?->id, 'auth.login_failed', 'user', $user ? (string) $user->id : null);
            throw ValidationException::withMessages(['email' => ['These credentials do not match our records.']]);
        }

        AuditLog::record($user->id, 'auth.login', 'user', (string) $user->id);
        return response()->json(['token' => $user->createToken($data['device_name'] ?? 'client')->plainTextToken, 'user' => $this->publicUser($user)]);
    }

    public function logout(Request $request): JsonResponse
    {
        $request->user()->currentAccessToken()->delete();
        return response()->json(['message' => 'Signed out.']);
    }

    public function me(Request $request, CertificateService $certificates, ProfileService $profiles): JsonResponse
    {
        $user = $request->user();
        return response()->json([
            'user' => $this->publicUser($user) + ['profile' => $profiles->present($user)],
            'certificates' => $certificates->activeProgrammeKeys($user),
        ]);
    }

    /** Always answers 202 with the same body, whether or not the account exists. */
    public function forgotPassword(Request $request, AccountRecoveryService $recovery): JsonResponse
    {
        $data = $request->validate(['email' => ['required', 'email']]);
        $recovery->sendLink($data['email']);
        return response()->json(['message' => 'If an account exists for that email, a reset link has been sent.'], 202);
    }

    public function resetPassword(Request $request, AccountRecoveryService $recovery): JsonResponse
    {
        $data = $request->validate([
            'token' => ['required', 'string'], 'email' => ['required', 'email'],
            'password' => ['required', 'confirmed', \Illuminate\Validation\Rules\Password::min(10)->letters()->numbers()],
        ]);
        if (!$recovery->reset($data)) {
            return response()->json(['message' => 'This reset link is invalid or has expired.', 'errors' => ['email' => ['This reset link is invalid or has expired.']]], 422);
        }
        return response()->json(['message' => 'Password changed. Sign in again on every device.']);
    }

    /** Sends a fresh verification email. Always 202 (or 200 if already verified); rate-limited by the route. */
    public function resendVerification(Request $request): JsonResponse
    {
        $user = $request->user();
        if ($user->hasVerifiedEmail()) {
            return response()->json(['message' => 'Your email address is already verified.']);
        }
        $user->sendEmailVerificationNotification();
        return response()->json(['message' => 'Verification email sent.'], 202);
    }

    /** Update the signed-in user's own display name and optional profile fields. Email, password and admin status never change here. */
    public function updateProfile(UpdateProfileRequest $request, ProfileService $profiles): JsonResponse
    {
        $user = $profiles->update($request->user(), $request->validated());
        return response()->json(['user' => $this->publicUser($user) + ['profile' => $profiles->present($user)]]);
    }

    /** @return array<string,mixed> */
    private function publicUser(User $user): array
    {
        return ['name' => $user->name, 'email' => $user->email, 'email_verified' => $user->hasVerifiedEmail(), 'is_admin' => (bool) $user->is_admin];
    }
}
