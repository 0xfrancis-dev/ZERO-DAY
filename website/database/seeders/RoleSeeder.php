<?php

namespace Database\Seeders;

use App\Models\Permission;
use App\Models\Role;
use Illuminate\Database\Seeder;

class RoleSeeder extends Seeder
{
    /** Permission keys are the only thing code checks; roles are just named bundles of them. */
    public const PERMISSIONS = [
        'users.manage' => 'View accounts and assign roles',
        'content.manage' => 'Publish and unpublish courses',
        'certificates.manage' => 'Revoke and reissue certificates',
        'community.moderate' => 'Hide posts and handle reports',
        'audit.view' => 'Read the audit log',
        'notifications.broadcast' => 'Send a notice to all learners',
        'settings.manage' => 'Enter social-login keys, email settings and download links',
    ];

    public const ROLES = [
        'admin' => ['Administrator', 'Everything, including assigning roles.', ['users.manage', 'content.manage', 'certificates.manage', 'community.moderate', 'audit.view', 'notifications.broadcast', 'settings.manage']],
        'moderator' => ['Moderator', 'Moderates the community.', ['community.moderate']],
        'content-editor' => ['Content editor', 'Publishes course content.', ['content.manage']],
        'auditor' => ['Auditor', 'Read-only access to the audit log.', ['audit.view']],
    ];

    public function run(): void
    {
        foreach (self::PERMISSIONS as $key => $description) {
            Permission::updateOrCreate(['key' => $key], ['description' => $description]);
        }
        foreach (self::ROLES as $key => [$title, $description, $perms]) {
            $role = Role::updateOrCreate(['key' => $key], ['title' => $title, 'description' => $description]);
            $role->permissions()->sync(Permission::whereIn('key', $perms)->pluck('id'));
        }
    }
}
