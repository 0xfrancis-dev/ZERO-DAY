<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class AssessmentQuestion extends Model
{
    protected $fillable = ['assessment_id', 'type', 'prompt', 'options', 'correct', 'points'];

    protected $casts = ['options' => 'array', 'correct' => 'array'];

    /** The correct answers must never be serialised into an API response. */
    protected $hidden = ['correct'];
}
