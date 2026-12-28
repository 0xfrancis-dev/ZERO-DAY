<?php

namespace Tests\Feature;

use App\Domain\Certificates\CertificateSigner;
use App\Models\Assessment;
use App\Models\Course;
use App\Models\Enrollment;
use App\Models\Lesson;
use App\Models\LessonProgress;
use App\Models\User;
use Database\Seeders\AcademySeeder;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

/** Academy enrolment, lessons, progress, gating and completion. Written but NOT executed in the authoring environment. */
class AcademyApiTest extends TestCase
{
    use RefreshDatabase;

    private const COURSE = 'cybersecurity-foundations';

    protected function setUp(): void
    {
        parent::setUp();
        $keys = CertificateSigner::generateKeypair();
        config(['zeroday.certificate_keys.public' => $keys['public'], 'zeroday.certificate_keys.secret' => $keys['secret'],
            'zeroday.assessment_cooldown_seconds' => 0, 'zeroday.require_lessons_for_assessment' => true, 'zeroday.sequential_lessons' => false]);
        $this->app->forgetInstance(CertificateSigner::class);
        $this->seed(AcademySeeder::class);
    }

    private function learner(string $name = 'Ada Obi'): User
    {
        $u = User::factory()->create(['name' => $name]);
        $this->actingAs($u, 'sanctum');
        return $u;
    }

    /** @return array<int,mixed> */
    private function perfectAnswers(string $assessmentKey): array
    {
        $a = Assessment::where('key', $assessmentKey)->with('questions')->firstOrFail();
        $answers = [];
        foreach ($a->questions as $q) {
            $answers[$q->id] = $q->type === 'multi' ? $q->correct : $q->correct[0];
        }
        return $answers;
    }

    private function firstReadingKey(): string
    {
        return Lesson::where('kind', 'reading')->orderBy('id')->firstOrFail()->key;
    }

    private function finishCourse(): void
    {
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll')->assertOk();
        $course = Course::where('key', self::COURSE)->firstOrFail();
        foreach (app(\App\Services\AcademyService::class)->lessonsOf($course) as $lesson) {
            if ($lesson->kind === 'knowledge_check') {
                $this->postJson("/api/v1/assessments/{$lesson->assessment->key}/submit", ['answers' => $this->perfectAnswers($lesson->assessment->key)])->assertOk()->assertJson(['passed' => true]);
            } else {
                $this->postJson("/api/v1/academy/lessons/{$lesson->key}/complete")->assertOk();
            }
        }
    }

    public function test_seeded_catalogue_lists_only_published_programmes_with_content(): void
    {
        $this->learner();
        $keys = collect($this->getJson('/api/v1/courses')->assertOk()->json('courses'))->pluck('key')->all();
        sort($keys);
        $this->assertSame(['cybersecurity-foundations', 'linux-command-line'], $keys);
    }

    public function test_outline_requires_sign_in_and_hides_unpublished_courses(): void
    {
        $this->getJson('/api/v1/courses/' . self::COURSE)->assertUnauthorized();
        $this->learner();
        $this->getJson('/api/v1/courses/cloud-security')->assertNotFound();
        $res = $this->getJson('/api/v1/courses/' . self::COURSE)->assertOk()
            ->assertJsonPath('enrollment', null)->assertJsonPath('progress.percent', 0)->assertJsonPath('final_assessment.unlocked', false);
        $this->assertCount(5, $res->json('modules'));
        $this->assertArrayNotHasKey('body', $res->json('modules.0.lessons.0'));
    }

    public function test_enrol_is_idempotent_and_withdraw_keeps_history(): void
    {
        $user = $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll')->assertOk()->assertJsonPath('enrollment.status', 'active');
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll')->assertOk();
        $this->assertSame(1, Enrollment::where('user_id', $user->id)->count());
        $this->postJson('/api/v1/academy/lessons/' . $this->firstReadingKey() . '/complete')->assertOk();
        $this->deleteJson('/api/v1/academy/courses/' . self::COURSE . '/enroll')->assertOk()->assertJsonPath('enrollment.status', 'withdrawn');
        $this->postJson('/api/v1/academy/lessons/' . $this->firstReadingKey() . '/complete')->assertForbidden();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll')->assertOk()->assertJsonPath('enrollment.status', 'active');
        $this->assertSame(1, LessonProgress::count());   // history kept
    }

    public function test_cannot_enrol_in_an_unpublished_course(): void
    {
        $this->learner();
        $this->postJson('/api/v1/academy/courses/cloud-security/enroll')->assertNotFound();
    }

    public function test_lessons_need_enrolment_and_return_the_body_once_enrolled(): void
    {
        $this->learner();
        $key = $this->firstReadingKey();
        $this->getJson("/api/v1/academy/lessons/$key")->assertForbidden();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $this->getJson("/api/v1/academy/lessons/$key")->assertOk()->assertJsonStructure(['lesson' => ['key', 'title', 'kind', 'body'], 'status', 'next_key'])->assertJsonPath('previous_key', null);
        $this->getJson('/api/v1/academy/lessons/not-a-lesson')->assertNotFound();
    }

    public function test_completing_a_lesson_is_idempotent_and_keeps_the_first_time(): void
    {
        $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $key = $this->firstReadingKey();
        $this->postJson("/api/v1/academy/lessons/$key/complete")->assertOk()->assertJsonPath('progress.required_done', 1);
        $first = LessonProgress::firstOrFail()->completed_at;
        $this->travel(5)->minutes();
        $this->postJson("/api/v1/academy/lessons/$key/complete")->assertOk()->assertJsonPath('progress.required_done', 1);
        $this->assertEquals($first, LessonProgress::firstOrFail()->completed_at);
        $this->assertSame(1, LessonProgress::count());
    }

    public function test_a_client_cannot_complete_a_knowledge_check(): void
    {
        $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $check = Lesson::where('kind', 'knowledge_check')->firstOrFail();
        $this->postJson("/api/v1/academy/lessons/{$check->key}/complete")->assertStatus(422);
        $this->assertSame(0, LessonProgress::where('status', 'completed')->count());
    }

    public function test_passing_a_module_check_completes_its_lesson_but_issues_no_certificate(): void
    {
        $user = $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $check = Lesson::where('kind', 'knowledge_check')->with('assessment')->firstOrFail();
        $this->postJson("/api/v1/assessments/{$check->assessment->key}/submit", ['answers' => []])->assertOk()->assertJson(['passed' => false]);
        $this->assertSame(0, LessonProgress::where('status', 'completed')->count());
        $this->postJson("/api/v1/assessments/{$check->assessment->key}/submit", ['answers' => $this->perfectAnswers($check->assessment->key)])
            ->assertOk()->assertJson(['passed' => true, 'certificate' => null]);
        $this->assertSame('completed', LessonProgress::where('lesson_id', $check->id)->firstOrFail()->status);
        $this->assertDatabaseCount('certificates', 0);
    }

    public function test_assessments_require_enrolment(): void
    {
        $this->learner();
        $check = Lesson::where('kind', 'knowledge_check')->with('assessment')->firstOrFail();
        $this->postJson("/api/v1/assessments/{$check->assessment->key}/submit", ['answers' => []])->assertForbidden();
    }

    public function test_final_assessment_is_locked_until_required_lessons_are_done(): void
    {
        $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => $this->perfectAnswers('cybersecurity-foundations-final')])
            ->assertForbidden()->assertJsonStructure(['message']);
        $this->assertDatabaseCount('assessment_attempts', 0);
        $this->assertDatabaseCount('certificates', 0);
    }

    public function test_finishing_every_lesson_and_passing_the_final_completes_the_course_and_issues_a_certificate(): void
    {
        $user = $this->learner();
        $this->finishCourse();
        $this->getJson('/api/v1/courses/' . self::COURSE)->assertJsonPath('final_assessment.unlocked', true)->assertJsonPath('progress.percent', 100);
        $this->assertSame('active', Enrollment::where('user_id', $user->id)->firstOrFail()->status);   // not complete until the final is passed
        $res = $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => $this->perfectAnswers('cybersecurity-foundations-final')])
            ->assertOk()->assertJson(['passed' => true])->json();
        $this->assertNotNull($res['certificate']['id']);
        $this->assertSame('completed', Enrollment::where('user_id', $user->id)->firstOrFail()->status);
        $this->assertNotNull(Enrollment::where('user_id', $user->id)->firstOrFail()->completed_at);
        $this->getJson('/api/v1/certificates/verify/' . $res['certificate']['id'])->assertOk()->assertJson(['status' => 'valid']);
        $this->getJson('/api/v1/academy/progress')->assertOk()->assertJsonPath('enrollments.0.enrollment.status', 'completed');
    }

    public function test_progress_belongs_to_the_user_who_made_it(): void
    {
        $a = $this->learner('Ada');
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $this->postJson('/api/v1/academy/lessons/' . $this->firstReadingKey() . '/complete')->assertOk();
        $b = $this->learner('Bola');
        $this->getJson('/api/v1/courses/' . self::COURSE)->assertJsonPath('enrollment', null)->assertJsonPath('progress.required_done', 0);
        $this->getJson('/api/v1/academy/progress')->assertJsonPath('enrollments', []);
        $this->postJson('/api/v1/academy/lessons/' . $this->firstReadingKey() . '/complete')->assertForbidden();
        $this->assertSame(1, LessonProgress::where('status', 'completed')->count());
    }

    public function test_sequential_unlock_returns_409_for_a_locked_lesson_when_enabled(): void
    {
        config(['zeroday.sequential_lessons' => true]);
        $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $second = Lesson::where('kind', 'reading')->orderBy('id')->skip(1)->firstOrFail();
        $this->postJson("/api/v1/academy/lessons/{$second->key}/complete")->assertStatus(409);
        $this->getJson("/api/v1/academy/lessons/{$second->key}")->assertStatus(409);
    }

    public function test_unpublished_lessons_are_hidden(): void
    {
        $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $lesson = Lesson::where('kind', 'reading')->firstOrFail();
        $lesson->update(['published' => false]);
        $this->getJson("/api/v1/academy/lessons/{$lesson->key}")->assertNotFound();
        $this->postJson("/api/v1/academy/lessons/{$lesson->key}/complete")->assertNotFound();
    }

    public function test_reseeding_is_safe_and_keeps_progress(): void
    {
        $user = $this->learner();
        $this->postJson('/api/v1/academy/courses/' . self::COURSE . '/enroll');
        $this->postJson('/api/v1/academy/lessons/' . $this->firstReadingKey() . '/complete')->assertOk();
        $lessons = Lesson::count();
        $this->seed(AcademySeeder::class);
        $this->assertSame($lessons, Lesson::count());
        $this->assertSame(1, LessonProgress::where('status', 'completed')->count());
    }
}
