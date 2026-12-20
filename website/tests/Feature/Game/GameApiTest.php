<?php

namespace Tests\Feature\Game;

use App\Domain\Certificates\CertificateSigner;
use App\Domain\Game\VerifierClient;
use App\Models\GameAttempt;
use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

/**
 * NOTE: written but NOT executed where this backend was authored (Composer unreachable). The verifier itself is covered
 * by the engine tests and by tests/Domain/run.php; here it is replaced by a fake so the HTTP layer can be tested alone.
 */
class GameApiTest extends TestCase
{
    use RefreshDatabase;

    /** @var object */
    private $fake;

    protected function setUp(): void
    {
        parent::setUp();
        $keys = CertificateSigner::generateKeypair();
        config(['zeroday.certificate_keys.public' => $keys['public'], 'zeroday.certificate_keys.secret' => $keys['secret']]);
        $this->fake = new class (['fake']) extends VerifierClient {
            public array $requests = [];
            public array $next = [];

            public function call(array $request): array
            {
                $this->requests[] = $request;
                return $this->next[$request['action']] ?? ['ok' => false, 'error' => 'no canned answer'];
            }
        };
        $this->app->instance(VerifierClient::class, $this->fake);
        $this->actingAs(User::factory()->create(), 'sanctum');
    }

    private function canned(): void
    {
        $this->fake->next = [
            'start-attempt' => ['ok' => true, 'attemptId' => 1, 'missionId' => 'M01', 'profile' => 'ENVELOPE-0', 'summary' => ['rank' => 'Cybersecurity Trainee']],
            'submit-attempt' => ['ok' => true, 'result' => ['score' => 100, 'passed' => true, 'rating' => 'Excellent', 'feedback' => []], 'profile' => 'ENVELOPE-1', 'summary' => ['balance' => 1980]],
            'promote' => ['ok' => true, 'message' => 'Not eligible', 'profile' => 'ENVELOPE-2', 'summary' => []],
        ];
    }

    public function test_start_validates_the_mission_id_and_difficulty(): void
    {
        $this->canned();
        $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M1; DROP', 'difficulty' => 'Beginner'])->assertStatus(422);
        $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Godlike'])->assertStatus(422);
        $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Beginner'])->assertCreated()->assertJsonPath('attempt_no', 1);
    }

    public function test_a_new_attempt_abandons_the_previous_open_one(): void
    {
        $this->canned();
        $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Beginner'])->assertCreated();
        $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Advanced'])->assertCreated();
        $this->assertSame(1, GameAttempt::where('status', 'open')->count());
        $this->assertSame(1, GameAttempt::where('status', 'abandoned')->count());
    }

    public function test_submit_sends_only_the_transcript_to_the_verifier_and_stores_only_its_answer(): void
    {
        $this->canned();
        $id = $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Beginner'])->json('attempt_id');
        $this->postJson("/api/v1/game/attempts/$id/submit", [
            'transcript' => [['k' => 'cmd', 't' => 'pwd', 'n' => null, 'c' => 0, 'evil' => 'x']],
            'score' => 100, 'passed' => true, 'rank' => 'Security Operations Manager', 'balance' => 99999999,
        ])->assertOk()->assertJsonPath('result.score', 100)->assertJsonPath('profile', 'ENVELOPE-1');

        $sent = end($this->fake->requests);
        $this->assertSame('submit-attempt', $sent['action']);
        $this->assertSame([['k' => 'cmd', 't' => 'pwd', 'n' => '', 'c' => 0]], $sent['transcript']);
        foreach (['score', 'passed', 'rank', 'balance'] as $forbidden) {
            $this->assertArrayNotHasKey($forbidden, $sent);
        }
        $this->assertSame('verified', GameAttempt::find($id)->status);
        $this->assertDatabaseHas('game_profiles', ['profile_envelope' => 'ENVELOPE-1']);
    }

    public function test_a_rejected_transcript_is_a_422_and_closes_the_attempt(): void
    {
        $this->canned();
        $this->fake->next['submit-attempt'] = ['ok' => false, 'error' => 'Transcript rejected: it never files a report.'];
        $id = $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Beginner'])->json('attempt_id');
        $this->postJson("/api/v1/game/attempts/$id/submit", ['transcript' => [['k' => 'cmd', 't' => 'pwd']]])->assertStatus(422);
        $this->assertSame('rejected', GameAttempt::find($id)->status);
        $this->postJson("/api/v1/game/attempts/$id/submit", ['transcript' => [['k' => 'cmd', 't' => 'pwd']]])->assertStatus(422);   // closed: cannot be retried
    }

    public function test_one_player_cannot_submit_another_players_attempt(): void
    {
        $this->canned();
        $id = $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Beginner'])->json('attempt_id');
        $this->actingAs(User::factory()->create(), 'sanctum');
        $this->postJson("/api/v1/game/attempts/$id/submit", ['transcript' => [['k' => 'cmd', 't' => 'pwd']]])->assertStatus(422);
    }

    public function test_transcript_shape_and_size_are_validated(): void
    {
        $this->canned();
        $id = $this->postJson('/api/v1/game/attempts', ['mission_id' => 'M01', 'difficulty' => 'Beginner'])->json('attempt_id');
        $this->postJson("/api/v1/game/attempts/$id/submit", ['transcript' => []])->assertStatus(422);
        $this->postJson("/api/v1/game/attempts/$id/submit", ['transcript' => [['k' => 'magic', 't' => 'x']]])->assertStatus(422);
        $this->postJson("/api/v1/game/attempts/$id/submit", ['transcript' => [['k' => 'cmd', 't' => str_repeat('x', 601)]]])->assertStatus(422);
    }

    public function test_the_certificates_the_server_holds_are_what_the_verifier_is_told(): void
    {
        $this->canned();
        $this->postJson('/api/v1/career/promote')->assertOk();
        $sent = end($this->fake->requests);
        $this->assertSame('promote', $sent['action']);
        $this->assertSame([], $sent['certificates']);   // a client cannot add certificates to this request
    }
}
