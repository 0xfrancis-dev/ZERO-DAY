<?php

namespace Tests\Feature;

use App\Domain\Certificates\CertificateSigner;
use App\Models\Lesson;
use App\Models\User;
use App\Models\UserAchievement;
use Database\Seeders\AcademySeeder;
use Database\Seeders\AchievementSeeder;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

/** Written but NOT executed in the authoring environment. */
class AchievementsAndPortfolioTest extends TestCase
{
    use RefreshDatabase;

    protected function setUp(): void
    {
        parent::setUp();
        $keys = CertificateSigner::generateKeypair();
        config(['zeroday.certificate_keys.public' => $keys['public'], 'zeroday.certificate_keys.secret' => $keys['secret'], 'zeroday.assessment_cooldown_seconds' => 0]);
        $this->app->forgetInstance(CertificateSigner::class);
        $this->seed(AcademySeeder::class);
        $this->seed(AchievementSeeder::class);
    }

    private function learner(string $name = 'Ada Obi'): User
    {
        $u = User::factory()->create(['name' => $name, 'email' => strtolower(str_replace(' ', '.', $name)) . '@example.com']);
        $this->actingAs($u, 'sanctum');
        return $u;
    }

    public function test_achievements_list_shows_all_with_none_earned_for_a_new_user(): void
    {
        $this->learner();
        $list = $this->getJson('/api/v1/profile/achievements')->assertOk()->json('achievements');
        $this->assertCount(7, $list);
        $this->assertSame([], array_filter($list, fn ($a) => $a['awarded_at'] !== null));
        $this->getJson('/api/v1/profile/achievements')->assertOk();
    }

    public function test_achievements_require_sign_in(): void
    {
        $this->getJson('/api/v1/profile/achievements')->assertUnauthorized();
    }

    public function test_completing_a_lesson_awards_first_steps_once_and_only_server_side(): void
    {
        $user = $this->learner();
        $this->postJson('/api/v1/academy/courses/cybersecurity-foundations/enroll');
        $lesson = Lesson::where('kind', 'reading')->orderBy('id')->firstOrFail();
        $this->postJson("/api/v1/academy/lessons/{$lesson->key}/complete")->assertOk();
        $this->postJson("/api/v1/academy/lessons/{$lesson->key}/complete")->assertOk();
        $this->assertSame(1, UserAchievement::where('user_id', $user->id)->count());
        $earned = collect($this->getJson('/api/v1/profile/achievements')->json('achievements'))->firstWhere('key', 'first-steps');
        $this->assertNotNull($earned['awarded_at']);
        // There is no endpoint to claim one.
        $this->postJson('/api/v1/profile/achievements', ['key' => 'dedicated-learner'])->assertStatus(405);
    }

    public function test_achievements_are_per_user(): void
    {
        $this->learner('Ada Obi');
        $this->postJson('/api/v1/academy/courses/cybersecurity-foundations/enroll');
        $this->postJson('/api/v1/academy/lessons/' . Lesson::where('kind', 'reading')->orderBy('id')->firstOrFail()->key . '/complete');
        $this->learner('Bola Ade');
        $held = array_filter($this->getJson('/api/v1/profile/achievements')->json('achievements'), fn ($a) => $a['awarded_at'] !== null);
        $this->assertSame([], $held);
    }

    public function test_a_portfolio_is_not_public_by_default(): void
    {
        $this->learner();
        $this->patchJson('/api/v1/profile', ['bio' => 'Hello'])->assertOk()->assertJsonPath('user.profile.portfolio_path', null);
        $this->assertDatabaseMissing('user_profiles', ['portfolio_visibility' => 'public']);
    }

    public function test_making_a_portfolio_public_creates_an_opaque_stable_address_and_shows_no_private_data(): void
    {
        $user = $this->learner('Ada Obi');
        $res = $this->patchJson('/api/v1/profile', ['bio' => 'Aspiring analyst.', 'country_code' => 'ng', 'portfolio_visibility' => 'public'])->assertOk();
        $path = $res->json('user.profile.portfolio_path');
        $this->assertMatchesRegularExpression('#^/portfolio/[a-z0-9]{12}$#', $path);
        $slug = basename($path);
        $this->assertStringNotContainsString((string) $user->id, $slug);

        $body = $this->getJson("/api/v1/portfolio/$slug")->assertOk()->assertJsonPath('portfolio.name', 'Ada Obi')->assertJsonPath('portfolio.bio', 'Aspiring analyst.')->getContent();
        $this->assertStringNotContainsString('ada.obi@example.com', $body);
        $this->assertStringNotContainsString('"id":' . $user->id, $body);
        $this->get($path)->assertOk();

        // Same address after toggling private then public again.
        $this->patchJson('/api/v1/profile', ['portfolio_visibility' => 'private']);
        $this->getJson("/api/v1/portfolio/$slug")->assertNotFound();
        $this->get($path)->assertNotFound();
        $this->patchJson('/api/v1/profile', ['portfolio_visibility' => 'public'])->assertJsonPath('user.profile.portfolio_path', $path);
        $this->getJson("/api/v1/portfolio/$slug")->assertOk();
    }

    public function test_unknown_portfolio_returns_404_like_a_private_one(): void
    {
        $this->getJson('/api/v1/portfolio/doesnotexist1')->assertNotFound();
    }

    public function test_the_public_portfolio_needs_no_sign_in_and_lists_only_earned_items(): void
    {
        $this->learner('Ada Obi');
        $path = $this->patchJson('/api/v1/profile', ['portfolio_visibility' => 'public'])->json('user.profile.portfolio_path');
        $this->app['auth']->forgetGuards();
        $res = $this->getJson('/api' . '/v1' . $path)->assertOk();
        $this->assertSame([], $res->json('portfolio.certificates'));
        $this->assertSame([], $res->json('portfolio.achievements'));
    }
}
