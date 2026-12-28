<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    public function up(): void
    {
        // One career profile per user. The envelope is the engine's own versioned, checksummed JSON: only the verifier writes it.
        Schema::create('game_profiles', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->unique()->constrained()->cascadeOnDelete();
            $table->longText('profile_envelope')->nullable();
            $table->timestamps();
        });

        Schema::create('game_attempts', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->constrained()->cascadeOnDelete();
            $table->string('mission_id', 8);
            $table->string('difficulty', 16);
            $table->unsignedInteger('attempt_no');
            $table->string('status', 16)->default('open'); // open | verified | rejected | abandoned
            $table->json('transcript')->nullable();
            $table->json('result')->nullable();
            $table->text('error')->nullable();
            $table->timestamps();
            $table->index(['user_id', 'status']);
        });
    }

    public function down(): void
    {
        Schema::dropIfExists('game_attempts');
        Schema::dropIfExists('game_profiles');
    }
};
