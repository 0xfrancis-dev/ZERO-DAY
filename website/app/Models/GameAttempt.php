<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class GameAttempt extends Model
{
    protected $fillable = ['user_id', 'mission_id', 'difficulty', 'attempt_no', 'status', 'transcript', 'result', 'error'];

    protected $casts = ['transcript' => 'array', 'result' => 'array'];
}
