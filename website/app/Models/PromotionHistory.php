<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class PromotionHistory extends Model
{
    protected $table = 'promotion_history';

    public $timestamps = false;

    protected $fillable = ['user_id', 'from_rank_index', 'to_rank_index', 'provisional', 'message', 'promoted_at'];

    protected $casts = ['provisional' => 'boolean', 'promoted_at' => 'datetime'];
}
