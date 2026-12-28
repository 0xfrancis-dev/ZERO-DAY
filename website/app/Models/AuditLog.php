<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class AuditLog extends Model
{
    public $timestamps = false;

    protected $fillable = ['actor_id', 'action', 'subject_type', 'subject_id', 'meta', 'ip'];

    protected $casts = ['meta' => 'array'];

    /** @param array<string,mixed> $meta */
    public static function record(?int $actorId, string $action, ?string $subjectType = null, ?string $subjectId = null, array $meta = []): self
    {
        return static::create([
            'actor_id' => $actorId, 'action' => $action, 'subject_type' => $subjectType, 'subject_id' => $subjectId,
            'meta' => $meta, 'ip' => request()?->ip(),
        ]);
    }
}
