<?php

namespace Tests\Feature;

use App\Domain\Certificates\CertificateSigner;
use App\Models\Assessment;
use App\Models\Certificate;
use App\Models\User;
use Database\Seeders\AcademySeeder;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

/**
 * Laravel feature tests. NOTE: written alongside the code but NOT executed in the environment where this backend was
 * authored (Composer was unreachable there). Run them with `php artisan test` after installing, and fix anything they find.
 */
class AuthAndCertificateTest extends TestCase
{
    use RefreshDatabase;

    protected function setUp(): void
    {
        parent::setUp();
        $keys = CertificateSigner::generateKeypair();
        config(['zeroday.certificate_keys.public' => $keys['public'], 'zeroday.certificate_keys.secret' => $keys['secret'], 'zeroday.assessment_cooldown_seconds' => 0, 'zeroday.require_lessons_for_assessment' => false]);
        $this->app->forgetInstance(CertificateSigner::class);
        $this->seed(AcademySeeder::class);
    }

    private function signedInUser(array $attrs = []): User
    {
        $user = User::factory()->create($attrs + ['name' => 'Ada Obi']);
        $this->actingAs($user, 'sanctum');
        return $user;
    }

    /** @return array<int,string> answers that pass the sample paper */
    private function passingAnswers(): array
    {
        $a = Assessment::where('key', 'cybersecurity-foundations-final')->firstOrFail();
        $answers = [];
        foreach ($a->questions as $q) {
            $answers[$q->id] = $q->type === 'multi' ? $q->correct : ($q->type === 'truefalse' ? $q->correct[0] : $q->correct[0]);
        }
        return $answers;
    }

    public function test_registration_validates_and_returns_a_token(): void
    {
        $this->postJson('/api/v1/auth/register', ['name' => 'Ada Obi', 'email' => 'ada@example.com', 'password' => 'short', 'password_confirmation' => 'short'])->assertStatus(422);
        $this->postJson('/api/v1/auth/register', ['name' => 'Ada Obi', 'email' => 'ada@example.com', 'password' => 'long-enough-1', 'password_confirmation' => 'long-enough-1'])
            ->assertCreated()->assertJsonStructure(['token', 'user' => ['name', 'email']]);
    }

    public function test_login_gives_the_same_error_for_a_wrong_password_and_an_unknown_email(): void
    {
        User::factory()->create(['email' => 'ada@example.com', 'password' => bcrypt('right-password-1')]);
        $wrong = $this->postJson('/api/v1/auth/login', ['email' => 'ada@example.com', 'password' => 'wrong'])->assertStatus(422)->json();
        $unknown = $this->postJson('/api/v1/auth/login', ['email' => 'nobody@example.com', 'password' => 'wrong'])->assertStatus(422)->json();
        $this->assertSame($wrong['errors']['email'], $unknown['errors']['email']);
    }

    public function test_private_routes_need_a_token(): void
    {
        $this->getJson('/api/v1/profile')->assertUnauthorized();
        $this->getJson('/api/v1/certificates')->assertUnauthorized();
        $this->postJson('/api/v1/game/attempts', [])->assertUnauthorized();
    }

    public function test_the_assessment_paper_never_contains_the_answers(): void
    {
        $this->signedInUser();
        $this->getJson('/api/v1/assessments/cybersecurity-foundations-final')->assertOk()->assertJsonMissing(['correct']);
    }

    public function test_passing_issues_a_certificate_that_verifies_publicly_and_failing_does_not(): void
    {
        $this->signedInUser();
        $fail = $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => []])->assertOk()->json();
        $this->assertFalse($fail['passed']);
        $this->assertNull($fail['certificate']);

        $pass = $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => $this->passingAnswers()])->assertOk()->json();
        $this->assertTrue($pass['passed']);
        $id = $pass['certificate']['id'];

        auth()->forgetGuards();   // verification must work with no login at all
        $this->getJson("/api/v1/certificates/verify/$id")->assertOk()->assertJson(['status' => 'valid', 'valid' => true])->assertJsonPath('certificate.holder', 'Ada Obi')->assertJsonStructure(['disclaimer']);
    }

    public function test_the_attempt_limit_is_enforced(): void
    {
        $this->signedInUser();
        for ($i = 0; $i < 3; $i++) {
            $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => []])->assertOk();
        }
        $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => []])->assertStatus(422);
    }

    public function test_editing_a_certificate_row_by_hand_makes_it_report_as_tampered(): void
    {
        $this->signedInUser();
        $id = $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => $this->passingAnswers()])->json('certificate.id');
        Certificate::where('public_id', $id)->update(['holder_name' => 'Someone Else']);
        $this->getJson("/api/v1/certificates/verify/$id")->assertOk()->assertJson(['status' => 'tampered', 'valid' => false])->assertJsonMissing(['holder' => 'Someone Else']);
    }

    public function test_unknown_and_malformed_ids_are_404_and_never_error(): void
    {
        $this->getJson('/api/v1/certificates/verify/ZD-AAAA-BBBB-CCCC-DDDD')->assertNotFound()->assertJson(['status' => 'unknown']);
        $this->getJson('/api/v1/certificates/verify/not-an-id')->assertNotFound();
    }

    public function test_only_admins_can_revoke_and_a_revoked_certificate_verifies_as_revoked(): void
    {
        $user = $this->signedInUser();
        $id = $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => $this->passingAnswers()])->json('certificate.id');
        $this->postJson("/api/v1/admin/certificates/$id/revoke", ['reason' => 'test'])->assertForbidden();

        $admin = User::factory()->create(['is_admin' => true]);
        $this->actingAs($admin, 'sanctum');
        $this->postJson("/api/v1/admin/certificates/$id/revoke", ['reason' => 'Issued in error'])->assertOk()->assertJson(['status' => 'revoked', 'valid' => false]);
        $this->postJson("/api/v1/admin/certificates/$id/revoke", ['reason' => 'again'])->assertStatus(422);
        $this->postJson("/api/v1/admin/certificates/$id/reissue")->assertStatus(422);   // a revoked certificate cannot be reissued
        $this->getJson('/api/v1/admin/audit-log')->assertOk()->assertJsonFragment(['action' => 'certificate.revoke']);
        $this->assertSame($user->id, Certificate::where('public_id', $id)->value('user_id'));
    }

    public function test_reissue_supersedes_the_old_certificate_and_issues_a_new_id(): void
    {
        $this->signedInUser();
        $old = $this->postJson('/api/v1/assessments/cybersecurity-foundations-final/submit', ['answers' => $this->passingAnswers()])->json('certificate.id');
        $this->actingAs(User::factory()->create(['is_admin' => true]), 'sanctum');
        $new = $this->postJson("/api/v1/admin/certificates/$old/reissue")->assertCreated()->json('certificate.id');
        $this->assertNotSame($old, $new);
        $this->getJson("/api/v1/certificates/verify/$old")->assertJson(['status' => 'superseded', 'valid' => false]);
        $this->getJson("/api/v1/certificates/verify/$new")->assertJson(['status' => 'valid', 'valid' => true])->assertJsonPath('certificate.version', 2);
    }
}
