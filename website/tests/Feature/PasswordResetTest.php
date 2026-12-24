<?php

namespace Tests\Feature;

use App\Models\User;
use Illuminate\Auth\Notifications\ResetPassword;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Notification;
use Tests\TestCase;

/** Written but NOT executed in the authoring environment. */
class PasswordResetTest extends TestCase
{
    use RefreshDatabase;

    public function test_the_api_answers_the_same_for_known_and_unknown_emails(): void
    {
        Notification::fake();
        User::factory()->create(['email' => 'ada@example.com']);
        $known = $this->postJson('/api/v1/auth/forgot-password', ['email' => 'ada@example.com'])->assertStatus(202)->json();
        $unknown = $this->postJson('/api/v1/auth/forgot-password', ['email' => 'nobody@example.com'])->assertStatus(202)->json();
        $this->assertSame($known, $unknown);
        Notification::assertSentToTimes(User::where('email', 'ada@example.com')->first(), ResetPassword::class, 1);
        Notification::assertCount(1);
    }

    public function test_a_reset_changes_the_password_and_signs_out_every_token(): void
    {
        Notification::fake();
        $user = User::factory()->create(['email' => 'ada@example.com']);
        $user->createToken('phone');
        $this->postJson('/api/v1/auth/forgot-password', ['email' => 'ada@example.com']);
        $token = null;
        Notification::assertSentTo($user, ResetPassword::class, function ($n) use (&$token) { $token = $n->token; return true; });

        $this->postJson('/api/v1/auth/reset-password', ['token' => $token, 'email' => 'ada@example.com', 'password' => 'brand-new-pass-1', 'password_confirmation' => 'brand-new-pass-1'])->assertOk();
        $this->assertSame(0, $user->tokens()->count());
        $this->postJson('/api/v1/auth/login', ['email' => 'ada@example.com', 'password' => 'brand-new-pass-1'])->assertOk()->assertJsonStructure(['token']);
        // The token is single-use.
        $this->postJson('/api/v1/auth/reset-password', ['token' => $token, 'email' => 'ada@example.com', 'password' => 'another-pass-22', 'password_confirmation' => 'another-pass-22'])->assertStatus(422);
    }

    public function test_a_wrong_token_and_a_weak_password_are_refused(): void
    {
        User::factory()->create(['email' => 'ada@example.com']);
        $this->postJson('/api/v1/auth/reset-password', ['token' => 'nope', 'email' => 'ada@example.com', 'password' => 'brand-new-pass-1', 'password_confirmation' => 'brand-new-pass-1'])->assertStatus(422);
        $this->postJson('/api/v1/auth/reset-password', ['token' => 'nope', 'email' => 'ada@example.com', 'password' => 'short', 'password_confirmation' => 'short'])->assertStatus(422)->assertJsonValidationErrors('password');
    }

    public function test_the_website_pages_work(): void
    {
        Notification::fake();
        $this->get('/forgot-password')->assertOk();
        $this->get('/reset-password/sometoken?email=ada@example.com')->assertOk();
        $this->post('/forgot-password', ['email' => 'nobody@example.com'])->assertSessionHas('status');
        Notification::assertNothingSent();
    }
}
