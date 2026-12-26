<?php

namespace Tests\Feature;

use App\Domain\Certificates\CertificateSigner;
use App\Domain\Game\VerifierClient;
use App\Models\Certificate;
use App\Models\CommunityPost;
use App\Models\Course;
use App\Models\GameProfile;
use App\Models\Role;
use App\Models\User;
use Database\Seeders\AcademySeeder;
use Database\Seeders\CareerSeeder;
use Database\Seeders\RoleSeeder;
use Illuminate\Auth\Notifications\VerifyEmail;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Notification;
use Illuminate\Support\Facades\URL;
use Tests\TestCase;

/**
 * Email verification, notifications, community, cloud saves, certificate PDF, staff permissions and career records.
 * NOTE: written but NOT executed where this backend was authored (Composer unreachable). Run `php artisan test`.
 */
class PlatformTest extends TestCase
{
    use RefreshDatabase;

    protected function setUp(): void
    {
        parent::setUp();
        $keys = CertificateSigner::generateKeypair();
        config(['zeroday.certificate_keys.public' => $keys['public'], 'zeroday.certificate_keys.secret' => $keys['secret']]);
        $this->app->forgetInstance(CertificateSigner::class);
        $this->seed([RoleSeeder::class, CareerSeeder::class]);
    }

    private function as(User $u): User
    {
        $this->actingAs($u, 'sanctum');
        return $u;
    }

    // ---- email verification ----

    public function test_registration_sends_a_verification_email_and_the_signed_link_verifies(): void
    {
        Notification::fake();
        $this->postJson('/api/v1/auth/register', ['name' => 'Ada Obi', 'email' => 'ada@example.com', 'password' => 'long-enough-1', 'password_confirmation' => 'long-enough-1'])
            ->assertCreated()->assertJsonPath('user.email_verified', false);
        $user = User::where('email', 'ada@example.com')->firstOrFail();
        Notification::assertSentTo($user, VerifyEmail::class);

        $url = URL::temporarySignedRoute('verification.verify', now()->addHour(), ['id' => $user->id, 'hash' => sha1($user->email)]);
        $this->get($url)->assertRedirect();
        $this->assertNotNull($user->fresh()->email_verified_at);
    }

    public function test_a_link_with_a_wrong_hash_or_bad_signature_is_refused(): void
    {
        $user = User::factory()->unverified()->create();
        $bad = URL::temporarySignedRoute('verification.verify', now()->addHour(), ['id' => $user->id, 'hash' => sha1('someone-else@example.com')]);
        $this->get($bad)->assertForbidden();
        $this->get('/email/verify/' . $user->id . '/' . sha1($user->email))->assertForbidden(); // unsigned
        $this->assertNull($user->fresh()->email_verified_at);
    }

    public function test_unverified_users_cannot_post_or_publish_a_portfolio(): void
    {
        $this->as(User::factory()->unverified()->create());
        $this->postJson('/api/v1/community/posts', ['title' => 'Hello there', 'body' => 'First post'])->assertForbidden();
        $this->patchJson('/api/v1/profile', ['portfolio_visibility' => 'public'])->assertForbidden();
    }

    // ---- community ----

    public function test_posting_replying_and_plain_text_storage(): void
    {
        $this->as(User::factory()->create(['name' => 'Ada Obi']));
        $id = $this->postJson('/api/v1/community/posts', ['title' => 'Welcome', 'body' => '<script>x()</script>Hi <b>all</b>'])->assertCreated()->json('post.id');
        $this->assertSame('x()Hi all', CommunityPost::find($id)->body);
        $this->postJson("/api/v1/community/posts/$id/replies", ['body' => 'Thanks'])->assertCreated();
        $this->getJson("/api/v1/community/posts/$id")->assertOk()->assertJsonCount(1, 'replies');
        $this->getJson('/api/v1/community/posts')->assertOk()->assertJsonPath('meta.total', 1)->assertJsonPath('data.0.reply_count', 1);
    }

    public function test_three_different_reports_hide_a_post_and_moderators_can_restore_it(): void
    {
        $author = User::factory()->create();
        $post = CommunityPost::create(['user_id' => $author->id, 'title' => 'Spam', 'body' => 'buy now', 'status' => 'visible']);
        foreach (range(1, 3) as $i) {
            $this->as(User::factory()->create());
            $this->postJson("/api/v1/community/posts/{$post->id}/report", ['reason' => 'spam'])->assertStatus(202);
        }
        $this->assertSame('hidden', $post->fresh()->status);
        $this->getJson("/api/v1/community/posts/{$post->id}")->assertNotFound();

        $mod = User::factory()->create();
        $mod->roles()->attach(Role::where('key', 'moderator')->value('id'));
        $this->as($mod);
        $this->putJson("/api/v1/admin/community/posts/{$post->id}/status", ['status' => 'visible'])->assertOk();
        $this->assertSame('visible', $post->fresh()->status);
    }

    public function test_one_person_reporting_three_times_does_not_hide_a_post(): void
    {
        $post = CommunityPost::create(['user_id' => User::factory()->create()->id, 'title' => 'Fine', 'body' => 'ok', 'status' => 'visible']);
        $this->as(User::factory()->create());
        foreach (range(1, 3) as $i) {
            $this->postJson("/api/v1/community/posts/{$post->id}/report", ['reason' => 'dislike'])->assertStatus(202);
        }
        $this->assertSame('visible', $post->fresh()->status);
    }

    // ---- notifications ----

    public function test_notifications_are_private_paginated_and_markable(): void
    {
        $me = User::factory()->create();
        $other = User::factory()->create();
        app(\App\Services\NotificationService::class)->send($me, 'test', 'Mine');
        $theirs = app(\App\Services\NotificationService::class)->send($other, 'test', 'Theirs');
        $this->as($me);
        $this->getJson('/api/v1/notifications')->assertOk()->assertJsonPath('meta.total', 1)->assertJsonPath('unread_count', 1);
        $this->postJson("/api/v1/notifications/{$theirs->id}/read")->assertNotFound();
        $this->postJson('/api/v1/notifications/read-all')->assertOk()->assertJsonPath('unread_count', 0);
    }

    // ---- cloud saves ----

    public function test_cloud_saves_version_and_detect_conflicts(): void
    {
        $this->as(User::factory()->create());
        $this->putJson('/api/v1/game/saves/main', ['payload' => '{"scene":1}'])->assertOk()->assertJsonPath('save.version', 1);
        $this->putJson('/api/v1/game/saves/main', ['payload' => '{"scene":2}', 'base_version' => 1])->assertOk()->assertJsonPath('save.version', 2);
        $this->putJson('/api/v1/game/saves/main', ['payload' => '{"scene":3}', 'base_version' => 1])->assertStatus(409);
        $this->getJson('/api/v1/game/saves/main')->assertOk()->assertJsonPath('save.payload', '{"scene":2}');
        $this->putJson('/api/v1/game/saves/main', ['payload' => 'not json', 'base_version' => 2])->assertStatus(422);
        $this->getJson('/api/v1/game/saves/BAD SLOT')->assertNotFound();
    }

    public function test_one_player_cannot_read_another_players_save(): void
    {
        $this->as(User::factory()->create());
        $this->putJson('/api/v1/game/saves/main', ['payload' => '{"a":1}'])->assertOk();
        $this->as(User::factory()->create());
        $this->getJson('/api/v1/game/saves/main')->assertNotFound();
    }

    // ---- certificate PDF ----

    public function test_only_the_holder_can_download_an_active_certificate_as_pdf(): void
    {
        $this->seed(AcademySeeder::class);
        $holder = User::factory()->create(['name' => 'Ada Obi']);
        $cert = app(\App\Services\CertificateService::class)->issue($holder, Course::where('certificate_key', 'cybersecurity-foundations')->firstOrFail());

        $this->as($holder);
        $res = $this->get("/api/v1/certificates/{$cert->public_id}/pdf")->assertOk();
        $this->assertSame('application/pdf', $res->headers->get('Content-Type'));
        $this->assertStringStartsWith('%PDF-1.4', $res->getContent());

        $this->as(User::factory()->create());
        $this->get("/api/v1/certificates/{$cert->public_id}/pdf")->assertNotFound();

        $this->as($holder);
        app(\App\Services\CertificateService::class)->revoke(Certificate::first(), 'test', null);
        $this->get("/api/v1/certificates/{$cert->public_id}/pdf")->assertStatus(409);
    }

    // ---- staff permissions ----

    public function test_roles_limit_what_staff_can_do(): void
    {
        $this->as(User::factory()->create());
        $this->getJson('/api/v1/admin/stats')->assertForbidden();

        $mod = User::factory()->create();
        $mod->roles()->attach(Role::where('key', 'moderator')->value('id'));
        $this->as($mod);
        $this->getJson('/api/v1/admin/stats')->assertOk();
        $this->getJson('/api/v1/admin/community/reports')->assertOk();
        $this->getJson('/api/v1/admin/users')->assertForbidden();
        $this->getJson('/api/v1/admin/audit-log')->assertForbidden();
    }

    public function test_the_last_administrator_cannot_be_demoted_and_you_cannot_demote_yourself(): void
    {
        $admin = User::factory()->create();
        $admin->roles()->attach(Role::where('key', 'admin')->value('id'));
        $this->as($admin);
        $this->putJson("/api/v1/admin/users/{$admin->id}/roles", ['roles' => []])->assertStatus(422);

        $second = User::factory()->create();
        $second->roles()->attach(Role::where('key', 'admin')->value('id'));
        $this->putJson("/api/v1/admin/users/{$second->id}/roles", ['roles' => ['moderator']])->assertOk()->assertJsonPath('user.roles.0', 'moderator');
        $this->putJson("/api/v1/admin/users/{$second->id}/roles", ['roles' => ['no-such-role']])->assertStatus(422);
    }

    public function test_an_unpublished_course_without_lessons_cannot_be_published(): void
    {
        $editor = User::factory()->create();
        $editor->roles()->attach(Role::where('key', 'content-editor')->value('id'));
        $this->as($editor);
        Course::create(['key' => 'empty-course', 'title' => 'Empty', 'published' => false]);
        $this->putJson('/api/v1/admin/courses/empty-course/published', ['published' => true])->assertStatus(422);
    }

    public function test_make_admin_command_grants_the_role(): void
    {
        $u = User::factory()->create(['email' => 'boss@example.com']);
        $this->artisan('zeroday:make-admin', ['email' => 'boss@example.com'])->assertSuccessful();
        $this->assertTrue($u->fresh()->hasPermission('users.manage'));
    }

    // ---- social sign-in ----

    public function test_social_providers_are_off_until_configured(): void
    {
        config(['services.google.client_id' => null, 'services.google.client_secret' => null]);
        $this->getJson('/api/v1/auth/social/providers')->assertOk()->assertJsonPath('providers', []);
        $this->postJson('/api/v1/auth/social/google', ['access_token' => 'x'])->assertNotFound();
        $this->postJson('/api/v1/auth/social/myspace', ['access_token' => 'x'])->assertNotFound();
    }

    // ---- career records ----

    public function test_a_higher_rank_from_the_verifier_is_recorded_with_salary_and_a_notification(): void
    {
        $fake = new class (['fake']) extends VerifierClient {
            public function call(array $request): array
            {
                return ['ok' => true, 'message' => 'Promoted to Junior Security Analyst', 'profile' => 'ENV', 'summary' => ['rank' => 'Junior Security Analyst', 'rankIndex' => 1, 'provisional' => false, 'balance' => 2600]];
            }
        };
        $this->app->instance(VerifierClient::class, $fake);
        $user = $this->as(User::factory()->create());

        $this->postJson('/api/v1/career/promote')->assertOk();
        $this->assertDatabaseHas('promotion_history', ['user_id' => $user->id, 'from_rank_index' => 0, 'to_rank_index' => 1]);
        $this->assertDatabaseHas('salary_records', ['user_id' => $user->id, 'rank_index' => 1, 'monthly_salary' => 2600]);
        $this->assertDatabaseHas('notifications', ['user_id' => $user->id, 'type' => 'promotion']);
        $this->assertSame(1, (int) GameProfile::where('user_id', $user->id)->value('rank_index'));

        $this->postJson('/api/v1/career/promote')->assertOk(); // same rank again: nothing duplicated
        $this->assertDatabaseCount('promotion_history', 1);
        $this->getJson('/api/v1/career/salary')->assertOk()->assertJsonCount(1, 'salary_records');
    }

    public function test_the_game_service_being_down_is_a_503_not_a_500(): void
    {
        $fake = new class (['fake']) extends VerifierClient {
            public function call(array $request): array
            {
                throw new \App\Domain\Game\VerifierException('not installed');
            }
        };
        $this->app->instance(VerifierClient::class, $fake);
        $this->as(User::factory()->create());
        $this->getJson('/api/v1/career')->assertStatus(503);
        $this->getJson('/api/v1/game/missions')->assertOk()->assertJsonCount(6, 'missions'); // does not need the verifier
    }
}
