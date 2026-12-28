<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    public function up(): void
    {
        // Cloud saves hold CLIENT state (settings, position, local progress). They never carry rank, score or certificates:
        // those come only from the verifier (game_profiles). `version` is assigned by the server for conflict detection.
        Schema::create('game_saves', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->constrained()->cascadeOnDelete();
            $table->string('slot', 24)->default('main');
            $table->unsignedInteger('version')->default(1);
            $table->longText('payload');
            $table->string('checksum', 64);
            $table->string('device_name', 60)->nullable();
            $table->timestamps();
            $table->unique(['user_id', 'slot']);
        });
    }

    public function down(): void
    {
        Schema::dropIfExists('game_saves');
    }
};
