<?php

namespace App\Models;

use Illuminate\Contracts\Auth\MustVerifyEmail;
use Illuminate\Database\Eloquent\Factories\HasFactory;
use Illuminate\Database\Eloquent\Relations\BelongsToMany;
use Illuminate\Database\Eloquent\Relations\HasMany;
use Illuminate\Database\Eloquent\Relations\HasOne;
use Illuminate\Foundation\Auth\User as Authenticatable;
use Illuminate\Notifications\Notifiable;
use Laravel\Sanctum\HasApiTokens;

class User extends Authenticatable implements MustVerifyEmail
{
    use HasApiTokens, HasFactory, Notifiable;

    /** `is_admin` is deliberately NOT fillable: it can never be set through mass assignment. */
    protected $fillable = ['name', 'email', 'password'];

    protected $hidden = ['password', 'remember_token'];

    protected function casts(): array
    {
        return [
            'email_verified_at' => 'datetime',
            'password' => 'hashed',
            'is_admin' => 'boolean',
        ];
    }

    public function profile(): HasOne
    {
        return $this->hasOne(UserProfile::class);
    }

    public function roles(): BelongsToMany
    {
        return $this->belongsToMany(Role::class)->withPivot('assigned_at');
    }

    public function socialAccounts(): HasMany
    {
        return $this->hasMany(SocialAccount::class);
    }

    /** Named so it cannot collide with Laravel's own Notifiable::notifications(). */
    public function platformNotifications(): HasMany
    {
        return $this->hasMany(UserNotification::class);
    }

    /** Administrators (the legacy is_admin flag or the `admin` role) hold every permission. */
    public function hasPermission(string $key): bool
    {
        if ($this->is_admin) {
            return true;
        }
        $keys = $this->roles()->with('permissions:id,key')->get()->flatMap(fn (Role $r) => $r->permissions->pluck('key'))->all();
        return in_array($key, $keys, true) || $this->roles()->where('roles.key', 'admin')->exists();
    }

    public function hasRole(string $key): bool
    {
        return $this->roles()->where('roles.key', $key)->exists();
    }

    /** Anyone holding any role other than learner can see the admin area. */
    public function isStaff(): bool
    {
        return $this->is_admin || $this->roles()->exists();
    }
}
