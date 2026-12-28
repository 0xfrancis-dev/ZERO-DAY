<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;
use Illuminate\Database\Eloquent\Relations\BelongsTo;

class Lesson extends Model
{
    public const KINDS = ['reading', 'guided_exercise', 'knowledge_check'];

    protected $fillable = ['course_module_id', 'key', 'title', 'kind', 'body', 'estimated_minutes', 'position', 'required', 'assessment_id', 'version', 'published'];

    protected $casts = ['required' => 'boolean', 'published' => 'boolean'];

    public function module(): BelongsTo
    {
        return $this->belongsTo(CourseModule::class, 'course_module_id');
    }

    public function assessment(): BelongsTo
    {
        return $this->belongsTo(Assessment::class);
    }
}
