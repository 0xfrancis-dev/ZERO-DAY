<?php

declare(strict_types=1);

namespace App\Domain\Certificates;

use InvalidArgumentException;

/**
 * Signs and verifies certificate records with Ed25519 (libsodium).
 *
 * The signature covers a canonical string of the fields a verifier shows to the world, so changing ANY of them in the
 * database (holder name, programme, skills, issue date, version) makes verification fail. Only the issuing server holds
 * the secret key; anyone can verify with the public key.
 *
 * Framework-free on purpose so it can be tested without Laravel.
 */
final class CertificateSigner
{
    /** Fields covered by the signature, in this exact order. */
    private const FIELDS = ['id', 'holder', 'programme', 'title', 'skills', 'issued_at', 'issuer', 'version'];

    private ?string $secretKey;
    private string $publicKey;

    public function __construct(?string $secretKeyBase64, string $publicKeyBase64)
    {
        $this->publicKey = self::decode($publicKeyBase64, SODIUM_CRYPTO_SIGN_PUBLICKEYBYTES, 'public key');
        $this->secretKey = $secretKeyBase64 === null || $secretKeyBase64 === ''
            ? null
            : self::decode($secretKeyBase64, SODIUM_CRYPTO_SIGN_SECRETKEYBYTES, 'secret key');
    }

    /** @return array{public:string,secret:string} base64 strings */
    public static function generateKeypair(): array
    {
        $pair = sodium_crypto_sign_keypair();
        return [
            'public' => base64_encode(sodium_crypto_sign_publickey($pair)),
            'secret' => base64_encode(sodium_crypto_sign_secretkey($pair)),
        ];
    }

    /** @param array<string,mixed> $fields */
    public static function canonicalPayload(array $fields): string
    {
        $ordered = [];
        foreach (self::FIELDS as $name) {
            if (!array_key_exists($name, $fields)) {
                throw new InvalidArgumentException("Certificate field '$name' is missing.");
            }
            $value = $fields[$name];
            if ($name === 'skills') {
                $value = array_values(array_map('strval', (array) $value));
                sort($value, SORT_STRING);
            } elseif ($name === 'version') {
                $value = (int) $value;
            } else {
                $value = (string) $value;
            }
            $ordered[$name] = $value;
        }
        return json_encode($ordered, JSON_UNESCAPED_SLASHES | JSON_UNESCAPED_UNICODE | JSON_THROW_ON_ERROR);
    }

    /** @param array<string,mixed> $fields */
    public function sign(array $fields): string
    {
        if ($this->secretKey === null) {
            throw new InvalidArgumentException('This signer has no secret key and can only verify.');
        }
        $sig = sodium_crypto_sign_detached(self::canonicalPayload($fields), $this->secretKey);
        return rtrim(strtr(base64_encode($sig), '+/', '-_'), '=');
    }

    /** @param array<string,mixed> $fields */
    public function verify(array $fields, string $signature): bool
    {
        $raw = base64_decode(strtr($signature, '-_', '+/'), true);
        if ($raw === false || strlen($raw) !== SODIUM_CRYPTO_SIGN_BYTES) {
            return false;
        }
        try {
            return sodium_crypto_sign_verify_detached($raw, self::canonicalPayload($fields), $this->publicKey);
        } catch (InvalidArgumentException) {
            return false;
        }
    }

    private static function decode(string $b64, int $expectedLength, string $what): string
    {
        $raw = base64_decode($b64, true);
        if ($raw === false || strlen($raw) !== $expectedLength) {
            throw new InvalidArgumentException("Invalid certificate $what.");
        }
        return $raw;
    }
}
