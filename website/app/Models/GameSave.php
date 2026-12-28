<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Model;

class GameSave extends Model
{
    protected $fillable = ['user_id', 'slot', 'version', 'payload', 'checksum', 'device_name'];
}
