<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class PromotionRequirement extends Model
{
    public $timestamps = false;

    protected $fillable = ['career_rank_id', 'requirement_key', 'description'];
}
