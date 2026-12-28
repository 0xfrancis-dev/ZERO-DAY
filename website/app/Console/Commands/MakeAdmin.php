<?php

namespace App\Console\Commands;

use App\Models\AuditLog;
use App\Models\Role;
use App\Models\User;
use Database\Seeders\RoleSeeder;
use Illuminate\Console\Command;

/** The only way to create the FIRST administrator: run on the server by someone who controls it. Nothing on the web can do this. */
class MakeAdmin extends Command
{
    protected $signature = 'zeroday:make-admin {email : Email of an existing account}';
    protected $description = 'Give an existing account the administrator role';

    public function handle(): int
    {
        $user = User::where('email', mb_strtolower($this->argument('email')))->first();
        if ($user === null) {
            $this->error('No account with that email. Register it first.');
            return self::FAILURE;
        }
        (new RoleSeeder())->run();
        $user->roles()->syncWithoutDetaching([Role::where('key', 'admin')->value('id') => ['assigned_at' => now()]]);
        AuditLog::record(null, 'staff.admin_granted_cli', 'user', (string) $user->id);
        $this->info("{$user->email} is now an administrator.");
        return self::SUCCESS;
    }
}
