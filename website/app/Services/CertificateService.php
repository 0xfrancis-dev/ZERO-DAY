<?php

namespace App\Services;

use App\Domain\Certificates\CertificatePdf;
use App\Domain\Certificates\CertificateSigner;
use App\Domain\Certificates\PublicIdGenerator;
use App\Domain\Certificates\QrCode;
use App\Domain\RuleViolation;
use App\Models\AuditLog;
use App\Models\Certificate;
use App\Models\Course;
use App\Models\User;
use Illuminate\Support\Facades\DB;

/**
 * Issues, verifies, revokes and reissues certificates. The database row is NEVER trusted on its own: every verification
 * recomputes the signature over the stored fields, so editing a row by hand makes the certificate report as 'tampered'.
 */
class CertificateService
{
    public function __construct(private readonly CertificateSigner $signer)
    {
    }

    /** @return array<string,mixed> the exact fields covered by the signature */
    public function signedFields(Certificate $c): array
    {
        return [
            'id' => $c->public_id, 'holder' => $c->holder_name, 'programme' => $c->programme_key, 'title' => $c->title,
            'skills' => $c->skills, 'issued_at' => $c->issued_at->format('Y-m-d'), 'issuer' => $c->issuer, 'version' => $c->version,
        ];
    }

    public function issue(User $user, Course $course): Certificate
    {
        if ($course->certificate_key === null || $course->certificate_key === '') {
            throw new RuleViolation('This course does not award a certificate.');
        }

        return DB::transaction(function () use ($user, $course): Certificate {
            $existing = Certificate::where('user_id', $user->id)->where('programme_key', $course->certificate_key)->where('status', 'active')->first();
            if ($existing !== null) {
                return $existing; // already holds it: issuing is idempotent
            }
            return $this->create($user, $course->certificate_key, $course->title, $course->skills ?? [], $course->id, 1, null);
        });
    }

    /** Revoke: the certificate stays on record but verifies as revoked. */
    public function revoke(Certificate $c, string $reason, ?User $admin): Certificate
    {
        if ($c->status === 'revoked') {
            throw new RuleViolation('This certificate is already revoked.');
        }
        $c->update(['status' => 'revoked', 'revoked_at' => now(), 'revoked_reason' => mb_substr($reason, 0, 250)]);
        AuditLog::record($admin?->id, 'certificate.revoke', 'certificate', $c->public_id, ['reason' => $reason]);
        return $c;
    }

    /** Reissue: the old certificate becomes 'superseded' and a new one with a new public id and version is created. */
    public function reissue(Certificate $old, ?User $admin): Certificate
    {
        if ($old->status === 'revoked') {
            throw new RuleViolation('A revoked certificate cannot be reissued. Issue a new one through the assessment.');
        }
        return DB::transaction(function () use ($old, $admin): Certificate {
            $old->update(['status' => 'superseded']);
            $new = $this->create($old->user, $old->programme_key, $old->title, $old->skills, $old->course_id, $old->version + 1, $old->id);
            AuditLog::record($admin?->id, 'certificate.reissue', 'certificate', $new->public_id, ['replaces' => $old->public_id]);
            return $new;
        });
    }

    /**
     * Public verification. Returns a status of valid | revoked | superseded | tampered | unknown plus the public fields.
     *
     * @return array<string,mixed>
     */
    public function verify(string $publicId): array
    {
        $disclaimer = config('zeroday.disclaimer');
        if (!PublicIdGenerator::isValid($publicId)) {
            return ['status' => 'unknown', 'valid' => false, 'disclaimer' => $disclaimer];
        }
        $c = Certificate::where('public_id', $publicId)->first();
        if ($c === null) {
            return ['status' => 'unknown', 'valid' => false, 'disclaimer' => $disclaimer];
        }
        $genuine = $this->signer->verify($this->signedFields($c), $c->signature);
        $status = !$genuine ? 'tampered' : $c->status;

        $body = ['status' => $status, 'valid' => $status === 'active', 'disclaimer' => $disclaimer];
        if ($genuine) {
            $body['certificate'] = [
                'id' => $c->public_id, 'holder' => $c->holder_name, 'programme' => $c->title, 'skills' => $c->skills,
                'issued_at' => $c->issued_at->format('Y-m-d'), 'issuer' => $c->issuer, 'version' => $c->version,
            ];
            if ($c->status === 'revoked') {
                $body['revoked_at'] = $c->revoked_at?->toIso8601String();
            }
        }
        if ($body['status'] === 'active') {
            $body['status'] = 'valid';
        }
        return $body;
    }

    /** The public page a QR code points to. */
    public function verifyUrl(string $publicId): string
    {
        return url('/verify/' . $publicId);
    }

    /**
     * A printable PDF of an ACTIVE, untampered certificate. The PDF is a convenience copy: anyone checking it scans the
     * QR code, and the server re-verifies the signature, so an edited PDF proves nothing.
     */
    public function pdf(Certificate $c): string
    {
        if (!$this->signer->verify($this->signedFields($c), $c->signature)) {
            throw new RuleViolation('This certificate failed its integrity check and cannot be downloaded.', 409);
        }
        if ($c->status !== 'active') {
            throw new RuleViolation('Only an active certificate can be downloaded (this one is ' . $c->status . ').', 409);
        }
        $url = $this->verifyUrl($c->public_id);
        return CertificatePdf::render([
            'id' => $c->public_id, 'holder' => $c->holder_name, 'title' => $c->title, 'skills' => array_values($c->skills ?? []),
            'issued_at' => $c->issued_at->format('Y-m-d'), 'issuer' => $c->issuer, 'version' => (int) $c->version,
        ], $url, QrCode::encode($url), (string) config('zeroday.disclaimer'));
    }

    /** @return list<string> programme keys the user currently holds (the server's answer for promotions) */
    public function activeProgrammeKeys(User $user): array
    {
        return Certificate::where('user_id', $user->id)->where('status', 'active')->pluck('programme_key')->unique()->values()->all();
    }

    /** @param list<string> $skills */
    private function create(User $user, string $programmeKey, string $title, array $skills, ?int $courseId, int $version, ?int $replacesId): Certificate
    {
        $publicId = $this->uniquePublicId();
        $issued = now()->startOfDay();
        $fields = [
            'id' => $publicId, 'holder' => $user->name, 'programme' => $programmeKey, 'title' => $title,
            'skills' => $skills, 'issued_at' => $issued->format('Y-m-d'), 'issuer' => config('zeroday.issuer'), 'version' => $version,
        ];
        $cert = Certificate::create([
            'public_id' => $publicId, 'user_id' => $user->id, 'course_id' => $courseId, 'programme_key' => $programmeKey, 'title' => $title,
            'skills' => $skills, 'holder_name' => $user->name, 'issuer' => config('zeroday.issuer'), 'issued_at' => $issued,
            'version' => $version, 'status' => 'active', 'replaces_id' => $replacesId, 'signature' => $this->signer->sign($fields),
        ]);
        AuditLog::record(null, 'certificate.issue', 'certificate', $publicId, ['user_id' => $user->id, 'programme' => $programmeKey, 'version' => $version]);
        app(NotificationService::class)->send($user, 'certificate', 'Certificate issued: ' . $title, 'Your ZERO//DAY certificate is ready to download and share.', ['certificate_id' => $publicId]);
        return $cert;
    }

    private function uniquePublicId(): string
    {
        for ($i = 0; $i < 5; $i++) {
            $id = PublicIdGenerator::generate();
            if (!Certificate::where('public_id', $id)->exists()) {
                return $id;
            }
        }
        throw new \RuntimeException('Could not allocate a unique certificate id.');
    }
}
