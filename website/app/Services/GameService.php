<?php

namespace App\Services;

use App\Domain\Game\VerifierClient;
use App\Domain\RuleViolation;
use App\Models\AuditLog;
use App\Models\GameAttempt;
use App\Models\CareerRank;
use App\Models\GameMission;
use App\Models\GameProfile;
use App\Models\PromotionHistory;
use App\Models\PromotionRequirement;
use App\Models\SalaryRecord;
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
        private readonly NotificationService $notifications,
    ) {
    }

    /** Names for the missions the engine ships (M01-M06). Display only. */
    public const MISSIONS = [
        'M01' => 'Unknown Login', 'M02' => 'Perfect Email', 'M03' => 'Silent Execution',
        'M04' => 'Blind Spot', 'M05' => 'Insider', 'M06' => 'Ghost Protocol',
    ];

    /** @return array<string,mixed> */
    public function career(User $user): array
    {
        $profile = $this->profileFor($user);
        $r = $this->ask(['action' => 'career', 'profile' => $profile->profile_envelope, 'certificates' => $this->certificates->activeProgrammeKeys($user)]);
        return [
            'career' => $r['career'], 'summary' => $r['summary'], 'profile' => $r['profile'],
            'ladder' => $this->ladder(), 'history' => $this->history($user),
        ];
    }

    /** The fictional ladder for display: titles, salaries and what each promotion needs. @return list<array<string,mixed>> */
    public function ladder(): array
    {
        $reqs = PromotionRequirement::orderBy('id')->get()->groupBy('career_rank_id');
        return CareerRank::orderBy('rank_index')->get()->map(fn (CareerRank $r) => [
            'index' => (int) $r->rank_index, 'key' => $r->key, 'title' => $r->title, 'monthly_salary' => (int) $r->monthly_salary,
            'requirements' => ($reqs->get($r->id) ?? collect())->map(fn ($q) => ['key' => $q->requirement_key, 'description' => $q->description])->values()->all(),
        ])->all();
    }

    /** @return list<array<string,mixed>> */
    public function history(User $user): array
    {
        return PromotionHistory::where('user_id', $user->id)->orderBy('id')->get()->map(fn ($h) => [
            'from_rank' => (int) $h->from_rank_index, 'to_rank' => (int) $h->to_rank_index, 'provisional' => (bool) $h->provisional,
            'promoted_at' => $h->promoted_at->toIso8601String(),
        ])->all();
    }

    /** @return list<array<string,mixed>> */
    public function salaryRecords(User $user): array
    {
        return SalaryRecord::where('user_id', $user->id)->orderBy('id')->get()->map(fn ($x) => [
            'rank' => (int) $x->rank_index, 'monthly_salary' => (int) $x->monthly_salary, 'effective_at' => $x->effective_at->toIso8601String(),
        ])->all();
    }

    /** The missions, with this player's server-recorded results. @return list<array<string,mixed>> */
    public function missions(User $user): array
    {
        $mine = GameMission::where('user_id', $user->id)->get()->keyBy('mission_id');
        $out = [];
        foreach (self::MISSIONS as $id => $title) {
            $m = $mine->get($id);
            $out[] = [
                'mission_id' => $id, 'title' => $title, 'passed' => (bool) ($m?->passed), 'best_score' => (int) ($m?->best_score ?? 0),
                'attempts' => (int) ($m?->attempts ?? 0), 'first_passed_at' => $m?->first_passed_at?->toIso8601String(),
            ];
        }
        return $out;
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
            $this->recordMission($user, $attempt->mission_id, (int) $r['result']['score'], (bool) $r['result']['passed']);
            $this->syncSummary($user, $profile, $r['summary'], null);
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
            $this->syncSummary($user, $profile, $r['summary'], (string) $r['message']);
            AuditLog::record($user->id, 'game.promote', 'user', (string) $user->id, ['message' => $r['message']]);
            return ['message' => $r['message'], 'summary' => $r['summary'], 'profile' => $r['profile']];
        });
    }

    private function recordMission(User $user, string $missionId, int $score, bool $passed): void
    {
        $m = GameMission::firstOrNew(['user_id' => $user->id, 'mission_id' => $missionId]);
        $m->attempts = (int) $m->attempts + 1;
        $m->best_score = max((int) $m->best_score, max(0, min(100, $score)));
        $m->last_attempt_at = now();
        if ($passed && !$m->passed) {
            $m->passed = true;
            $m->first_passed_at = now();
        }
        $m->save();
    }

    /**
     * Mirror the verifier's summary into queryable columns and, when the verifier reports a HIGHER rank than we last
     * recorded, write the promotion, the new salary and a notification. The values come from the verifier, never the client.
     *
     * @param array<string,mixed> $summary
     */
    private function syncSummary(User $user, GameProfile $profile, array $summary, ?string $message): void
    {
        $old = (int) $profile->rank_index;
        $new = (int) ($summary['rankIndex'] ?? $old);
        $profile->update(['rank_index' => $new, 'rank_provisional' => (bool) ($summary['provisional'] ?? false), 'balance' => (int) ($summary['balance'] ?? 0)]);
        if ($new <= $old) {
            return;
        }
        $now = now();
        PromotionHistory::create([
            'user_id' => $user->id, 'from_rank_index' => $old, 'to_rank_index' => $new,
            'provisional' => (bool) ($summary['provisional'] ?? false), 'message' => $message === null ? null : mb_substr($message, 0, 500), 'promoted_at' => $now,
        ]);
        $rank = CareerRank::where('rank_index', $new)->first();
        if ($rank !== null) {
            SalaryRecord::create(['user_id' => $user->id, 'rank_index' => $new, 'monthly_salary' => $rank->monthly_salary, 'effective_at' => $now]);
        }
        $title = (string) ($summary['rank'] ?? ($rank?->title ?? 'a new rank'));
        $this->notifications->send($user, 'promotion', 'Promoted: ' . $title, 'You have been promoted in the NEXUS career ladder.', ['rank_index' => $new]);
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
