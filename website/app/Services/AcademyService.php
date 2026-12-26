<?php

namespace App\Services;

use App\Domain\Academy\ProgressCalculator;
use App\Domain\RuleViolation;
use App\Events\AssessmentPassed;
use App\Events\CourseCompleted;
use App\Events\LessonCompleted;
use App\Models\Assessment;
use App\Models\AssessmentAttempt;
use App\Models\Course;
use App\Models\Enrollment;
use App\Models\Lesson;
use App\Models\LessonProgress;
use App\Models\User;
use Illuminate\Database\Eloquent\Collection;
use Illuminate\Support\Facades\DB;

/**
 * All Academy rules live here: enrolment, lesson completion, course completion and the gate in front of assessments.
 * Clients only ever ask; the server decides and records (docs/PROPOSAL-academy-schema.md section 3).
 */
class AcademyService
{
    /** Published lessons of a published course in course order. @return Collection<int,Lesson> */
    public function lessonsOf(Course $course): Collection
    {
        return Lesson::query()
            ->join('course_modules', 'course_modules.id', '=', 'lessons.course_module_id')
            ->where('course_modules.course_id', $course->id)
            ->where('course_modules.published', true)
            ->where('lessons.published', true)
            ->orderBy('course_modules.position')->orderBy('lessons.position')
            ->select('lessons.*')
            ->with('assessment:id,key')
            ->get();
    }

    public function enrollmentFor(User $user, Course $course): ?Enrollment
    {
        return Enrollment::where('user_id', $user->id)->where('course_id', $course->id)->first();
    }

    /** Idempotent. Re-enrolling after withdrawing reactivates the same row, keeping progress history. */
    public function enroll(User $user, Course $course): Enrollment
    {
        if (!$course->published) {
            throw new RuleViolation('This course is not available.', 404);
        }
        return DB::transaction(function () use ($user, $course): Enrollment {
            $e = Enrollment::firstOrCreate(
                ['user_id' => $user->id, 'course_id' => $course->id],
                ['status' => 'active', 'enrolled_at' => now(), 'last_activity_at' => now()],
            );
            if ($e->status === 'withdrawn') {
                $e->update(['status' => 'active', 'last_activity_at' => now()]);
            }
            return $e;
        });
    }

    /** Idempotent. A completed enrolment cannot be withdrawn (the completion is a record). */
    public function withdraw(User $user, Course $course): ?Enrollment
    {
        $e = $this->enrollmentFor($user, $course);
        if ($e !== null && $e->status === 'active') {
            $e->update(['status' => 'withdrawn']);
        }
        return $e;
    }

    /** @return list<int> ids of lessons the enrolment has completed */
    public function completedLessonIds(?Enrollment $e): array
    {
        if ($e === null) {
            return [];
        }
        return $e->progress()->where('status', 'completed')->pluck('lesson_id')->map(fn ($i) => (int) $i)->all();
    }

    /** @return array<string,mixed> */
    public function summary(Course $course, ?Enrollment $e, ?Collection $lessons = null): array
    {
        $lessons ??= $this->lessonsOf($course);
        $list = $lessons->map(fn (Lesson $l) => ['id' => $l->id, 'required' => (bool) $l->required])->values()->all();
        $s = ProgressCalculator::summarise($list, $this->completedLessonIds($e));
        $next = $s['next_lesson_id'] === null ? null : $lessons->firstWhere('id', $s['next_lesson_id'])?->key;
        unset($s['next_lesson_id']);
        return $s + ['next_lesson_key' => $next];
    }

    /** The full outline a client needs for a course screen, scoped to the caller. @return array<string,mixed> */
    public function outline(User $user, Course $course): array
    {
        $lessons = $this->lessonsOf($course);
        $e = $this->enrollmentFor($user, $course);
        $progress = $e ? $e->progress()->get()->keyBy('lesson_id') : collect();
        $summary = $this->summary($course, $e, $lessons);
        $final = $this->finalAssessment($course);

        $modules = $course->modules()->where('published', true)->get()->map(function ($m) use ($lessons, $progress) {
            return [
                'key' => $m->key, 'title' => $m->title, 'summary' => $m->summary, 'position' => $m->position,
                'lessons' => $lessons->where('course_module_id', $m->id)->values()->map(fn (Lesson $l) => [
                    'key' => $l->key, 'title' => $l->title, 'kind' => $l->kind, 'estimated_minutes' => $l->estimated_minutes,
                    'required' => (bool) $l->required, 'position' => $l->position,
                    'status' => $progress->get($l->id)?->status ?? 'not_started',
                    'assessment_key' => $l->assessment?->key,
                ])->all(),
            ];
        })->values()->all();

        return [
            'course' => ['key' => $course->key, 'title' => $course->title, 'description' => $course->description, 'difficulty' => $course->difficulty, 'skills' => $course->skills],
            'enrollment' => $e === null ? null : ['status' => $e->status, 'enrolled_at' => $e->enrolled_at->toIso8601String(), 'completed_at' => $e->completed_at?->toIso8601String()],
            'progress' => $summary,
            'modules' => $modules,
            'final_assessment' => $final === null ? null : [
                'key' => $final->key, 'title' => $final->title, 'pass_percent' => $final->pass_percent, 'max_attempts' => $final->max_attempts,
                'unlocked' => $e !== null && $e->isLearning() && (!config('zeroday.require_lessons_for_assessment') || $summary['all_required_done'] || $summary['required_total'] === 0),
                'passed' => $this->hasPassed($user, $final),
            ],
        ];
    }

    public function finalAssessment(Course $course): ?Assessment
    {
        return Assessment::where('course_id', $course->id)->where('kind', 'final')->orderBy('id')->first();
    }

    public function hasPassed(User $user, Assessment $a): bool
    {
        return AssessmentAttempt::where('user_id', $user->id)->where('assessment_id', $a->id)->where('passed', true)->exists();
    }

    /** Open a lesson: enrolled users only, and not locked. Creates the in-progress row (harmless, repeatable). */
    public function open(User $user, Lesson $lesson): LessonProgress
    {
        [$course, $e] = $this->contextFor($user, $lesson);
        $this->assertUnlocked($course, $e, $lesson);
        return LessonProgress::firstOrCreate(
            ['enrollment_id' => $e->id, 'lesson_id' => $lesson->id],
            ['status' => 'in_progress', 'lesson_version' => $lesson->version, 'started_at' => now()],
        );
    }

    /** Complete a reading or guided exercise. Idempotent: the first completion time is kept. */
    public function complete(User $user, Lesson $lesson): LessonProgress
    {
        if ($lesson->kind === 'knowledge_check') {
            throw new RuleViolation('A knowledge check is completed automatically when you pass it.');
        }
        [$course, $e] = $this->contextFor($user, $lesson);
        $this->assertUnlocked($course, $e, $lesson);
        return DB::transaction(fn () => $this->markCompleted($e, $lesson));
    }

    /** Called by AssessmentService after a PASSING attempt was recorded. Completes linked checks and re-evaluates the course. */
    public function recordAssessmentPassed(User $user, Assessment $assessment): void
    {
        DB::transaction(function () use ($user, $assessment): void {
            $touched = [];
            foreach (Lesson::where('assessment_id', $assessment->id)->with('module')->get() as $lesson) {
                $course = $lesson->module?->course_id ? Course::find($lesson->module->course_id) : null;
                $e = $course ? $this->enrollmentFor($user, $course) : null;
                if ($e !== null && $e->isLearning()) {
                    $this->markCompleted($e, $lesson);
                    $touched[$e->id] = $e;
                }
            }
            if ($assessment->kind === 'final') {
                $e = Enrollment::where('user_id', $user->id)->where('course_id', $assessment->course_id)->first();
                if ($e !== null && $e->isLearning()) {
                    $touched[$e->id] = $e;
                }
            }
            foreach ($touched as $e) {
                $this->evaluateCompletion($e);
            }
            AssessmentPassed::dispatch($user, $assessment);
        });
    }

    /** The gate in front of every assessment (config zeroday.require_lessons_for_assessment). */
    public function assertCanAttempt(User $user, Assessment $assessment): void
    {
        // A certificate must go to someone we can reach, so the final assessment needs a verified email address.
        if ($assessment->kind === 'final' && !$user->hasVerifiedEmail()) {
            throw new RuleViolation('Verify your email address before taking a final assessment.', 403);
        }
        if (!config('zeroday.require_lessons_for_assessment')) {
            return;
        }
        $course = $assessment->course;
        $lessons = $this->lessonsOf($course);
        if ($lessons->isEmpty()) {
            return; // a course with no published lessons (legacy data) is not gated
        }
        $e = $this->enrollmentFor($user, $course);
        if ($e === null || !$e->isLearning()) {
            throw new RuleViolation('Enrol in this course before taking its assessments.', 403);
        }
        if ($assessment->kind === 'final') {
            $summary = $this->summary($course, $e, $lessons);
            if (!$summary['all_required_done']) {
                throw new RuleViolation('Complete all required lessons before the final assessment (' . $summary['required_done'] . ' of ' . $summary['required_total'] . ' done).', 403);
            }
        }
    }

    // ---- internals ----

    /** @return array{0:Course,1:Enrollment} */
    private function contextFor(User $user, Lesson $lesson): array
    {
        $module = $lesson->module;
        $course = $module?->course;
        if (!$lesson->published || !$module?->published || !$course?->published) {
            throw new RuleViolation('Lesson not found.', 404);
        }
        $e = $this->enrollmentFor($user, $course);
        if ($e === null || !$e->isLearning()) {
            throw new RuleViolation('Enrol in this course to access its lessons.', 403);
        }
        return [$course, $e];
    }

    private function assertUnlocked(Course $course, Enrollment $e, Lesson $lesson): void
    {
        $list = $this->lessonsOf($course)->map(fn (Lesson $l) => ['id' => $l->id, 'required' => (bool) $l->required])->values()->all();
        if (!ProgressCalculator::isUnlocked($list, $this->completedLessonIds($e), $lesson->id, (bool) config('zeroday.sequential_lessons'))) {
            throw new RuleViolation('Finish the earlier lessons first.', 409);
        }
    }

    private function markCompleted(Enrollment $e, Lesson $lesson): LessonProgress
    {
        $p = LessonProgress::firstOrCreate(
            ['enrollment_id' => $e->id, 'lesson_id' => $lesson->id],
            ['status' => 'in_progress', 'lesson_version' => $lesson->version, 'started_at' => now()],
        );
        if ($p->status !== 'completed') {
            $p->update(['status' => 'completed', 'completed_at' => now(), 'lesson_version' => $lesson->version]);
            $e->update(['last_activity_at' => now()]);
            LessonCompleted::dispatch($e, $lesson);
            $this->evaluateCompletion($e);
        }
        return $p;
    }

    private function evaluateCompletion(Enrollment $e): void
    {
        if ($e->status !== 'active') {
            return;
        }
        $course = $e->course;
        $lessons = $this->lessonsOf($course);
        $s = $this->summary($course, $e, $lessons);
        $final = $this->finalAssessment($course);
        $finalPassed = $final !== null && $this->hasPassed($e->user, $final);
        if (ProgressCalculator::isCourseComplete($s['all_required_done'], $final !== null, $finalPassed)) {
            $e->update(['status' => 'completed', 'completed_at' => now()]);
            CourseCompleted::dispatch($e);
        }
    }
}
