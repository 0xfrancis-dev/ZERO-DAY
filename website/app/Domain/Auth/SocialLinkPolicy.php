<?php

declare(strict_types=1);

namespace App\Domain\Auth;

/**
 * Decides what a social sign-in may do. The danger is account takeover: someone creates a provider account using a
 * victim's email address and signs in to the victim's ZERO//DAY account. So an existing account is linked to a provider
 * identity by email ONLY when the provider itself vouches that it verified that email.
 */
final class SocialLinkPolicy
{
    public const LOGIN = 'login';                 // this provider identity is already linked: sign in as its user
    public const LINK_AND_LOGIN = 'link_and_login'; // same email, provider verified it: link, then sign in
    public const CREATE = 'create';               // brand-new person: create an account
    public const REFUSE_NO_EMAIL = 'refuse_no_email';
    public const REFUSE_UNVERIFIED = 'refuse_unverified'; // email belongs to an existing account, provider did not verify it

    public static function decide(bool $identityAlreadyLinked, bool $hasEmail, bool $emailBelongsToExistingUser, bool $providerVerifiedEmail): string
    {
        if ($identityAlreadyLinked) {
            return self::LOGIN;
        }
        if (!$hasEmail) {
            return self::REFUSE_NO_EMAIL;
        }
        if ($emailBelongsToExistingUser) {
            return $providerVerifiedEmail ? self::LINK_AND_LOGIN : self::REFUSE_UNVERIFIED;
        }
        return self::CREATE;
    }
}
