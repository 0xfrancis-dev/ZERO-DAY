<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;
use Illuminate\Database\Eloquent\Relations\HasMany;

class CareerRank extends Model
{
    protected $fillable = ['rank_index', 'key', 'title', 'monthly_salary'];

    public function requirements(): HasMany
    {
        return $this->hasMany(PromotionRequirement::class);
    }
}
