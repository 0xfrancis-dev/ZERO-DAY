<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;
use Illuminate\Database\Eloquent\Relations\HasMany;

class Course extends Model
{
    protected $fillable = ['key', 'title', 'description', 'difficulty', 'certificate_key', 'skills', 'published'];

    protected $casts = ['skills' => 'array', 'published' => 'boolean'];

    public function modules(): HasMany
    {
        return $this->hasMany(CourseModule::class)->orderBy('position');
    }

    public function assessments(): HasMany
    {
        return $this->hasMany(Assessment::class);
    }
}
