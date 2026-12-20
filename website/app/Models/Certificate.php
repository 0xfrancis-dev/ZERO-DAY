<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;
use Illuminate\Database\Eloquent\Relations\BelongsTo;

class Certificate extends Model
{
    protected $fillable = [
        'public_id', 'user_id', 'course_id', 'programme_key', 'title', 'skills', 'holder_name', 'issuer',
        'issued_at', 'version', 'status', 'revoked_at', 'revoked_reason', 'replaces_id', 'signature',
    ];

    protected $casts = ['skills' => 'array', 'issued_at' => 'date:Y-m-d', 'revoked_at' => 'datetime'];

    /** Never expose the database id or the signature internals by accident. */
    protected $hidden = ['id', 'user_id', 'signature'];

    public function user(): BelongsTo
    {
        return $this->belongsTo(User::class);
    }
}
