<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class SalaryRecord extends Model
{
    public $timestamps = false;

    protected $fillable = ['user_id', 'rank_index', 'monthly_salary', 'effective_at'];

    protected $casts = ['effective_at' => 'datetime'];
}
