<?php

namespace Tests\Feature;

use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

/** Written but NOT executed in the authoring environment. */
class ProfileApiTest extends TestCase
{
    use RefreshDatabase;

    public function test_profile_requires_a_token_and_errors_are_json(): void
    {
        $this->get('/api/v1/profile')->assertUnauthorized()->assertJsonStructure(['message']);
        $this->patchJson('/api/v1/profile', ['name' => 'X'])->assertUnauthorized();
    }

    public function test_user_can_rename_self_but_not_change_email_or_admin(): void
    {
        $user = User::factory()->create(['name' => 'Old Name', 'email' => 'ada@example.com']);
        $this->actingAs($user, 'sanctum');
        $this->patchJson('/api/v1/profile', ['name' => 'New Name', 'email' => 'x@example.com', 'is_admin' => true])
            ->assertOk()->assertJsonPath('user.name', 'New Name')->assertJsonPath('user.is_admin', false);
        $fresh = $user->fresh();
        $this->assertSame('ada@example.com', $fresh->email);
        $this->assertFalse((bool) $fresh->is_admin);
    }

    public function test_profile_name_is_validated_with_the_standard_error_shape(): void
    {
        $this->actingAs(User::factory()->create(), 'sanctum');
        $this->patchJson('/api/v1/profile', ['name' => 'A'])->assertStatus(422)->assertJsonStructure(['message', 'errors' => ['name']]);
    }

    public function test_unknown_api_route_returns_json_404(): void
    {
        $this->getJson('/api/v1/nope')->assertNotFound()->assertJsonStructure(['message']);
        $this->get('/api/v1/nope')->assertNotFound()->assertJsonStructure(['message']);
    }
}
