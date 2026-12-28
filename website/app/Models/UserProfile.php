<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;
use Illuminate\Database\Eloquent\Relations\BelongsTo;

class UserProfile extends Model
{
    public const VISIBILITIES = ['private', 'public'];

    protected $fillable = ['user_id', 'bio', 'country_code', 'portfolio_visibility', 'portfolio_slug'];

    public function user(): BelongsTo
    {
        return $this->belongsTo(User::class);
    }
}
