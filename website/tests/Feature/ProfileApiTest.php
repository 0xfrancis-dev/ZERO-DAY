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

    public function test_new_users_have_an_empty_private_profile(): void
    {
        $this->actingAs(User::factory()->create(), 'sanctum');
        $this->getJson('/api/v1/profile')->assertOk()
            ->assertJsonPath('user.profile', ['bio' => null, 'country_code' => null, 'portfolio_visibility' => 'private', 'portfolio_path' => null]);
    }

    public function test_profile_fields_are_optional_updatable_and_clearable(): void
    {
        $user = User::factory()->create();
        $this->actingAs($user, 'sanctum');
        $this->patchJson('/api/v1/profile', ['bio' => 'Learning <b>SOC</b> skills.', 'country_code' => 'ng', 'portfolio_visibility' => 'public'])
            ->assertOk()->assertJsonPath('user.profile.bio', 'Learning SOC skills.')
            ->assertJsonPath('user.profile.country_code', 'NG')->assertJsonPath('user.profile.portfolio_visibility', 'public');
        $this->patchJson('/api/v1/profile', ['portfolio_visibility' => 'private', 'bio' => null, 'country_code' => null])
            ->assertOk()->assertJsonPath('user.profile.portfolio_visibility', 'private')->assertJsonPath('user.profile.bio', null);
        $this->patchJson('/api/v1/profile', [])->assertOk();   // empty update changes nothing
        $this->assertDatabaseCount('user_profiles', 1);
    }

    public function test_profile_validation_rejects_bad_values(): void
    {
        $this->actingAs(User::factory()->create(), 'sanctum');
        $this->patchJson('/api/v1/profile', ['portfolio_visibility' => 'everyone'])->assertStatus(422)->assertJsonValidationErrors('portfolio_visibility');
        $this->patchJson('/api/v1/profile', ['country_code' => 'NGA'])->assertStatus(422)->assertJsonValidationErrors('country_code');
        $this->patchJson('/api/v1/profile', ['country_code' => '12'])->assertStatus(422)->assertJsonValidationErrors('country_code');
        $this->patchJson('/api/v1/profile', ['bio' => str_repeat('a', 501)])->assertStatus(422)->assertJsonValidationErrors('bio');
    }

    public function test_one_user_cannot_change_another_users_profile(): void
    {
        $other = User::factory()->create();
        $me = User::factory()->create();
        $this->actingAs($me, 'sanctum');
        $this->patchJson('/api/v1/profile', ['bio' => 'mine', 'user_id' => $other->id])->assertOk();
        $this->assertDatabaseMissing('user_profiles', ['user_id' => $other->id]);
        $this->assertDatabaseHas('user_profiles', ['user_id' => $me->id, 'bio' => 'mine']);
    }

    public function test_website_profile_page_requires_sign_in_and_saves(): void
    {
        $this->get('/profile')->assertRedirect('/login');
        $user = User::factory()->create();
        $this->actingAs($user);
        $this->get('/profile')->assertOk();
        $this->patch('/profile', ['bio' => 'Hello', 'portfolio_visibility' => 'public'])->assertRedirect();
        $this->assertDatabaseHas('user_profiles', ['user_id' => $user->id, 'bio' => 'Hello', 'portfolio_visibility' => 'public']);
    }
}
