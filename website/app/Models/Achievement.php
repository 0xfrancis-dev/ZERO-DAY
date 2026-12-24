<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class Achievement extends Model
{
    protected $fillable = ['key', 'title', 'description', 'rule_type', 'rule_params', 'position', 'active'];

    protected $casts = ['rule_params' => 'array', 'active' => 'boolean'];
}
