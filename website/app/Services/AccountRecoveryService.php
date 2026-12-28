<?php

namespace App\Services;

use App\Models\AuditLog;
use App\Models\User;
use Illuminate\Auth\Events\PasswordReset;
use Illuminate\Support\Facades\Hash;
use Illuminate\Support\Facades\Password;
use Illuminate\Support\Str;

/** Password recovery through Laravel's password broker (hashed, single-use, expiring tokens). Shared by the website and the API. */
class AccountRecoveryService
{
    /** Always behaves the same whether or not the account exists, so addresses cannot be probed. */
    public function sendLink(string $email): void
    {
        Password::sendResetLink(['email' => $email]);
    }

    /** @param array{email:string,password:string,token:string} $data */
    public function reset(array $data): bool
    {
        $status = Password::reset($data, function (User $user, string $password): void {
            $user->forceFill(['password' => Hash::make($password), 'remember_token' => Str::random(60)])->save();
            $user->tokens()->delete(); // every signed-in app and game session must sign in again
            AuditLog::record($user->id, 'auth.password_reset', 'user', (string) $user->id);
            event(new PasswordReset($user));
        });
        return $status === Password::PASSWORD_RESET;
    }
}
