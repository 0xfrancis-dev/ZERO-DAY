<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class GameProfile extends Model
{
    protected $fillable = ['user_id', 'profile_envelope'];
}
