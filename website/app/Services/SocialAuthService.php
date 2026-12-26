<?php

namespace App\Services;

use App\Domain\Auth\SocialLinkPolicy;
use App\Domain\RuleViolation;
use App\Models\AuditLog;
use App\Models\SocialAccount;
use App\Models\User;
use Illuminate\Database\UniqueConstraintViolationException;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Hash;
use Illuminate\Support\Str;
use Laravel\Socialite\Contracts\User as SocialUser;
use Laravel\Socialite\Facades\Socialite;

/** Google and Facebook sign-in through Laravel Socialite. Off for a provider until its credentials are configured. */
class SocialAuthService
{
    public const PROVIDERS = ['google', 'facebook'];

    /** @return list<string> */
    public function enabled(): array
    {
        return array_values(array_filter(self::PROVIDERS, fn ($p) => $this->isEnabled($p)));
    }

    public function isEnabled(string $provider): bool
    {
        return in_array($provider, self::PROVIDERS, true)
            && filled(config("services.$provider.client_id")) && filled(config("services.$provider.client_secret"));
    }

    public function redirect(string $provider): \Symfony\Component\HttpFoundation\RedirectResponse
    {
        $this->assertEnabled($provider);
        return Socialite::driver($provider)->redirect();
    }

    public function fromCallback(string $provider): SocialUser
    {
        $this->assertEnabled($provider);
        return Socialite::driver($provider)->user();
    }

    /** For the mobile app and the game: they obtain the provider token themselves and exchange it here. */
    public function fromToken(string $provider, string $token): SocialUser
    {
        $this->assertEnabled($provider);
        return Socialite::driver($provider)->stateless()->userFromToken($token);
    }

    /** @return array{user:User,created:bool} */
    public function resolve(string $provider, SocialUser $su): array
    {
        $this->assertEnabled($provider);
        $id = (string) $su->getId();
        $email = $su->getEmail() === null ? null : mb_strtolower(trim($su->getEmail()));
        if ($id === '') {
            throw new RuleViolation('The provider did not identify you.');
        }

        $linked = SocialAccount::where('provider', $provider)->where('provider_user_id', $id)->first();
        $existing = $email === null ? null : User::where('email', $email)->first();
        // Only Google states whether it verified the address. Facebook does not, so Facebook alone never links by email.
        $verified = $provider === 'google' && (($su->user['email_verified'] ?? false) === true || ($su->user['email_verified'] ?? null) === 'true');

        $decision = SocialLinkPolicy::decide($linked !== null, $email !== null, $existing !== null, $verified);

        switch ($decision) {
            case SocialLinkPolicy::LOGIN:
                AuditLog::record($linked->user_id, 'auth.social_login', 'user', (string) $linked->user_id, ['provider' => $provider]);
                return ['user' => $linked->user, 'created' => false];
            case SocialLinkPolicy::LINK_AND_LOGIN:
                $this->link($existing, $provider, $id, $email);
                AuditLog::record($existing->id, 'auth.social_linked', 'user', (string) $existing->id, ['provider' => $provider]);
                return ['user' => $existing, 'created' => false];
            case SocialLinkPolicy::REFUSE_NO_EMAIL:
                throw new RuleViolation('Your ' . ucfirst($provider) . ' account did not share an email address, so we cannot create an account from it.');
            case SocialLinkPolicy::REFUSE_UNVERIFIED:
                throw new RuleViolation('An account with that email already exists. Sign in with your password, then link ' . ucfirst($provider) . ' from your profile.');
        }

        // CREATE
        try {
            $user = DB::transaction(function () use ($provider, $id, $email, $su, $verified): User {
                $name = trim((string) ($su->getName() ?: Str::before((string) $email, '@')));
                $user = new User(['name' => mb_substr($name !== '' ? $name : 'Learner', 0, 80), 'email' => $email, 'password' => Hash::make(Str::random(48))]);
                if ($verified) {
                    $user->email_verified_at = now();
                }
                $user->save();
                $this->link($user, $provider, $id, $email);
                return $user;
            });
        } catch (UniqueConstraintViolationException) {
            throw new RuleViolation('That account was just created. Please try signing in again.', 409);
        }
        AuditLog::record($user->id, 'auth.social_register', 'user', (string) $user->id, ['provider' => $provider]);
        if (!$user->hasVerifiedEmail()) {
            $user->sendEmailVerificationNotification();
        }
        return ['user' => $user, 'created' => true];
    }

    /** Link a provider to an account that is already signed in (the safe way to attach an address that did not match). */
    public function linkToSignedIn(User $user, string $provider, SocialUser $su): void
    {
        $this->assertEnabled($provider);
        $id = (string) $su->getId();
        $taken = SocialAccount::where('provider', $provider)->where('provider_user_id', $id)->first();
        if ($taken !== null && $taken->user_id !== $user->id) {
            throw new RuleViolation('That ' . ucfirst($provider) . ' account is already linked to another ZERO//DAY account.', 409);
        }
        $this->link($user, $provider, $id, $su->getEmail());
        AuditLog::record($user->id, 'auth.social_linked', 'user', (string) $user->id, ['provider' => $provider]);
    }

    public function unlink(User $user, string $provider): void
    {
        $hasOther = $user->socialAccounts()->where('provider', '!=', $provider)->exists();
        // A social-only account has an unguessable password; unlinking its only sign-in method would lock the person out.
        if (!$hasOther && $user->socialAccounts()->where('provider', $provider)->exists() && !$this->hasChosenPassword($user)) {
            throw new RuleViolation('Set a password first (use "Forgot password"), then you can unlink ' . ucfirst($provider) . '.');
        }
        $user->socialAccounts()->where('provider', $provider)->delete();
        AuditLog::record($user->id, 'auth.social_unlinked', 'user', (string) $user->id, ['provider' => $provider]);
    }

    /** True once the person has set their own password (a reset records it in the audit log). */
    private function hasChosenPassword(User $user): bool
    {
        return AuditLog::where('actor_id', $user->id)->whereIn('action', ['auth.password_reset', 'auth.register'])->exists();
    }

    private function link(User $user, string $provider, string $id, ?string $email): void
    {
        SocialAccount::updateOrCreate(['user_id' => $user->id, 'provider' => $provider], ['provider_user_id' => $id, 'email' => $email]);
    }

    private function assertEnabled(string $provider): void
    {
        if (!$this->isEnabled($provider)) {
            throw new RuleViolation('Sign-in with ' . ucfirst($provider) . ' is not available.', 404);
        }
    }
}
