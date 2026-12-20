<?php

namespace App\Services;

use App\Domain\Game\VerifierClient;
use App\Domain\RuleViolation;
use App\Models\AuditLog;
use App\Models\GameAttempt;
use App\Models\GameProfile;
use App\Models\User;
use Illuminate\Support\Facades\DB;

/**
 * Bridges the web API and the authoritative game logic (the .NET verifier). The client sends WHAT IT DID (a transcript);
 * the verifier replays it and the server stores whatever the verifier computes. A client can never write a score,
 * a rank, a balance or a certificate.
 */
class GameService
{
    public function __construct(
        private readonly VerifierClient $verifier,
        private readonly CertificateService $certificates,
    ) {
    }

    /** @return array<string,mixed> */
    public function career(User $user): array
    {
        $profile = $this->profileFor($user);
        $r = $this->ask(['action' => 'career', 'profile' => $profile->profile_envelope, 'certificates' => $this->certificates->activeProgrammeKeys($user)]);
        return ['career' => $r['career'], 'summary' => $r['summary'], 'profile' => $r['profile']];
    }

    /** @return array<string,mixed> */
    public function startAttempt(User $user, string $missionId, string $difficulty): array
    {
        return DB::transaction(function () use ($user, $missionId, $difficulty): array {
            $profile = $this->profileFor($user, true);
            $r = $this->ask([
                'action' => 'start-attempt', 'profile' => $profile->profile_envelope, 'certificates' => $this->certificates->activeProgrammeKeys($user),
                'missionId' => $missionId, 'difficulty' => $difficulty,
            ]);
            GameAttempt::where('user_id', $user->id)->where('status', 'open')->update(['status' => 'abandoned']);
            $attempt = GameAttempt::create([
                'user_id' => $user->id, 'mission_id' => $missionId, 'difficulty' => $difficulty, 'attempt_no' => $r['attemptId'], 'status' => 'open',
            ]);
            return ['attempt_id' => $attempt->id, 'attempt_no' => $r['attemptId'], 'mission_id' => $missionId, 'profile' => $r['profile'], 'summary' => $r['summary']];
        });
    }

    /**
     * @param list<array<string,mixed>> $transcript
     * @return array<string,mixed> ['accepted'=>bool, ...]
     */
    public function submitAttempt(User $user, int $attemptId, array $transcript): array
    {
        return DB::transaction(function () use ($user, $attemptId, $transcript): array {
            $attempt = GameAttempt::where('id', $attemptId)->where('user_id', $user->id)->lockForUpdate()->first();
            if ($attempt === null) {
                throw new RuleViolation('No such attempt.');
            }
            if ($attempt->status !== 'open') {
                throw new RuleViolation('This attempt is already closed.');
            }
            $profile = $this->profileFor($user, true);

            $r = $this->verifier->call([
                'action' => 'submit-attempt', 'profile' => $profile->profile_envelope, 'certificates' => $this->certificates->activeProgrammeKeys($user),
                'missionId' => $attempt->mission_id, 'difficulty' => $attempt->difficulty, 'attemptId' => $attempt->attempt_no, 'transcript' => $transcript,
            ]);

            if (!($r['ok'] ?? false)) {
                $attempt->update(['status' => 'rejected', 'error' => mb_substr((string) ($r['error'] ?? 'Rejected.'), 0, 500)]);
                AuditLog::record($user->id, 'game.attempt.rejected', 'game_attempt', (string) $attempt->id, ['error' => $r['error'] ?? null]);
                return ['accepted' => false, 'error' => $r['error'] ?? 'Rejected.'];
            }

            $profile->update(['profile_envelope' => $r['profile']]);
            $attempt->update(['status' => 'verified', 'transcript' => $transcript, 'result' => $r['result']]);
            AuditLog::record($user->id, 'game.attempt.verified', 'game_attempt', (string) $attempt->id, ['score' => $r['result']['score'], 'passed' => $r['result']['passed']]);
            return ['accepted' => true, 'result' => $r['result'], 'summary' => $r['summary'], 'profile' => $r['profile']];
        });
    }

    /** @return array<string,mixed> */
    public function promote(User $user): array
    {
        return DB::transaction(function () use ($user): array {
            $profile = $this->profileFor($user, true);
            $r = $this->ask(['action' => 'promote', 'profile' => $profile->profile_envelope, 'certificates' => $this->certificates->activeProgrammeKeys($user)]);
            $profile->update(['profile_envelope' => $r['profile']]);
            AuditLog::record($user->id, 'game.promote', 'user', (string) $user->id, ['message' => $r['message']]);
            return ['message' => $r['message'], 'summary' => $r['summary'], 'profile' => $r['profile']];
        });
    }

    private function profileFor(User $user, bool $lock = false): GameProfile
    {
        $q = GameProfile::where('user_id', $user->id);
        if ($lock) {
            $q->lockForUpdate();
        }
        return $q->first() ?? GameProfile::create(['user_id' => $user->id, 'profile_envelope' => null]);
    }

    /**
     * @param array<string,mixed> $request
     * @return array<string,mixed>
     */
    private function ask(array $request): array
    {
        $r = $this->verifier->call($request);
        if (!($r['ok'] ?? false)) {
            throw new RuleViolation((string) ($r['error'] ?? 'The request was refused.'));
        }
        return $r;
    }
}
