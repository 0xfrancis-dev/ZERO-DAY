<?php

namespace App\Services;

use App\Domain\Academy\AssessmentScorer;
use App\Domain\RuleViolation;
use App\Models\Assessment;
use App\Models\AssessmentAttempt;
use App\Models\User;
use Illuminate\Support\Facades\DB;

/** Scores assessments on the server and issues the programme certificate when the pass mark is met. */
class AssessmentService
{
    public function __construct(private readonly CertificateService $certificates, private readonly AcademyService $academy)
    {
    }

    /**
     * @param array<int|string,mixed> $answers
     * @return array<string,mixed>
     */
    public function submit(User $user, Assessment $assessment, array $answers): array
    {
        $this->academy->assertCanAttempt($user, $assessment);

        $used = AssessmentAttempt::where('user_id', $user->id)->where('assessment_id', $assessment->id)->count();
        $last = AssessmentAttempt::where('user_id', $user->id)->where('assessment_id', $assessment->id)->latest('id')->first();
        $since = $last === null ? null : max(0, now()->timestamp - $last->created_at->timestamp);
        $blocked = AssessmentScorer::canAttempt($used, (int) $assessment->max_attempts, $since, (int) config('zeroday.assessment_cooldown_seconds'));
        if ($blocked !== null) {
            throw new RuleViolation($blocked);
        }

        $questions = $assessment->questions->map(fn ($q) => ['id' => $q->id, 'type' => $q->type, 'correct' => $q->correct, 'points' => $q->points])->all();
        $result = AssessmentScorer::score($questions, $answers);
        $passed = AssessmentScorer::passed($result, (int) $assessment->pass_percent);

        $certificate = null;
        DB::transaction(function () use ($user, $assessment, $result, $passed, $answers, &$certificate): void {
            AssessmentAttempt::create([
                'user_id' => $user->id, 'assessment_id' => $assessment->id, 'score_percent' => $result['percent'],
                'passed' => $passed, 'answers' => $answers,
            ]);
            if ($passed) {
                // Only the course's FINAL assessment can earn the programme certificate (module checks never do).
                if ($assessment->kind === 'final' && $assessment->course->certificate_key) {
                    $certificate = $this->certificates->issue($user, $assessment->course);
                }
                $this->academy->recordAssessmentPassed($user, $assessment);
            }
        });

        // Only the score and the verdict go back: never which individual answers were right, so answers cannot be harvested.
        return [
            'score_percent' => $result['percent'], 'passed' => $passed, 'pass_percent' => (int) $assessment->pass_percent,
            'attempts_used' => $used + 1, 'attempts_allowed' => (int) $assessment->max_attempts,
            'certificate' => $certificate === null ? null : ['id' => $certificate->public_id, 'programme' => $certificate->title],
        ];
    }
}
