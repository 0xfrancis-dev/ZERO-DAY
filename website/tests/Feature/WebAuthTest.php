<?php

namespace Tests\Feature;

use App\Models\User;
use Database\Seeders\AcademySeeder;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

/** Browser (session + CSRF) authentication and the dashboard. Written but NOT executed in the authoring environment. */
class WebAuthTest extends TestCase
{
    use RefreshDatabase;

    public function test_home_login_and_register_pages_render(): void
    {
        $this->get('/')->assertOk();
        $this->get('/login')->assertOk();
        $this->get('/register')->assertOk();
    }

    public function test_dashboard_requires_sign_in(): void
    {
        $this->get('/dashboard')->assertRedirect('/login');
    }

    public function test_register_creates_user_signs_in_and_hashes_password(): void
    {
        $this->post('/register', ['name' => 'Ada Obi', 'email' => 'ada@example.com', 'password' => 'long-enough-1', 'password_confirmation' => 'long-enough-1'])
            ->assertRedirect('/dashboard');
        $this->assertAuthenticated();
        $user = User::where('email', 'ada@example.com')->firstOrFail();
        $this->assertNotSame('long-enough-1', $user->password);
        $this->assertFalse((bool) $user->is_admin);
    }

    public function test_register_rejects_weak_password_and_cannot_set_admin(): void
    {
        $this->post('/register', ['name' => 'Ada Obi', 'email' => 'ada@example.com', 'password' => 'short', 'password_confirmation' => 'short'])
            ->assertSessionHasErrors('password');
        $this->post('/register', ['name' => 'Eve', 'email' => 'eve@example.com', 'password' => 'long-enough-1', 'password_confirmation' => 'long-enough-1', 'is_admin' => true]);
        $this->assertFalse((bool) User::where('email', 'eve@example.com')->firstOrFail()->is_admin);
    }

    public function test_login_gives_the_same_error_for_unknown_user_and_wrong_password(): void
    {
        User::factory()->create(['email' => 'ada@example.com']);
        $a = $this->from('/login')->post('/login', ['email' => 'ada@example.com', 'password' => 'wrong-password-1']);
        $b = $this->from('/login')->post('/login', ['email' => 'nobody@example.com', 'password' => 'wrong-password-1']);
        $a->assertSessionHasErrors('email');
        $b->assertSessionHasErrors('email');
        $this->assertSame(session('errors')->get('email'), $a->getSession()->get('errors')->get('email'));
        $this->assertGuest();
    }

    public function test_login_then_dashboard_then_logout(): void
    {
        $this->seed(AcademySeeder::class);
        $user = User::factory()->create(['email' => 'ada@example.com']);
        $this->post('/login', ['email' => 'ada@example.com', 'password' => 'sample-password-1'])->assertRedirect('/dashboard');
        $this->assertAuthenticatedAs($user);
        $this->get('/dashboard')->assertOk();
        $this->post('/logout')->assertRedirect('/');
        $this->assertGuest();
    }

    public function test_signed_in_users_are_sent_away_from_login(): void
    {
        $this->actingAs(User::factory()->create());
        $this->get('/login')->assertRedirect('/dashboard');
    }
}
