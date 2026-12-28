<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class GameMission extends Model
{
    protected $fillable = ['user_id', 'mission_id', 'attempts', 'best_score', 'passed', 'first_passed_at', 'last_attempt_at'];

    protected $casts = ['passed' => 'boolean', 'first_passed_at' => 'datetime', 'last_attempt_at' => 'datetime'];
}
