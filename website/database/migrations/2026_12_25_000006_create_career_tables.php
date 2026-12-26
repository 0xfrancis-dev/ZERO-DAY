<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    public function up(): void
    {
        // Display catalogue mirroring the engine's ladder. The .NET engine stays the authority on who is eligible.
        Schema::create('career_ranks', function (Blueprint $table) {
            $table->id();
            $table->unsignedTinyInteger('rank_index')->unique();
            $table->string('key', 40)->unique();
            $table->string('title', 80);
            $table->unsignedInteger('monthly_salary'); // fictional NEXUS credits
            $table->timestamps();
        });
        Schema::create('promotion_requirements', function (Blueprint $table) {
            $table->id();
            $table->foreignId('career_rank_id')->constrained()->cascadeOnDelete();
            $table->string('requirement_key', 80);
            $table->string('description', 250);
            $table->unique(['career_rank_id', 'requirement_key']);
        });
        Schema::create('promotion_history', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->constrained()->cascadeOnDelete();
            $table->unsignedTinyInteger('from_rank_index');
            $table->unsignedTinyInteger('to_rank_index');
            $table->boolean('provisional')->default(false);
            $table->string('message', 500)->nullable();
            $table->timestamp('promoted_at');
            $table->index(['user_id', 'promoted_at']);
        });
        Schema::create('salary_records', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->constrained()->cascadeOnDelete();
            $table->unsignedTinyInteger('rank_index');
            $table->unsignedInteger('monthly_salary');
            $table->timestamp('effective_at');
            $table->index(['user_id', 'effective_at']);
        });
        // Per-user mission results, written only from verifier responses.
        Schema::create('game_missions', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->constrained()->cascadeOnDelete();
            $table->string('mission_id', 8);
            $table->unsignedSmallInteger('attempts')->default(0);
            $table->unsignedTinyInteger('best_score')->default(0);
            $table->boolean('passed')->default(false);
            $table->timestamp('first_passed_at')->nullable();
            $table->timestamp('last_attempt_at')->nullable();
            $table->timestamps();
            $table->unique(['user_id', 'mission_id']);
        });
        // Queryable mirror of the verifier's summary (the signed envelope in profile_envelope stays the source of truth).
        Schema::table('game_profiles', function (Blueprint $table) {
            $table->unsignedTinyInteger('rank_index')->default(0);
            $table->boolean('rank_provisional')->default(false);
            $table->integer('balance')->default(0);
        });
    }

    public function down(): void
    {
        Schema::table('game_profiles', function (Blueprint $table) {
            $table->dropColumn(['rank_index', 'rank_provisional', 'balance']);
        });
        Schema::dropIfExists('game_missions');
        Schema::dropIfExists('salary_records');
        Schema::dropIfExists('promotion_history');
        Schema::dropIfExists('promotion_requirements');
        Schema::dropIfExists('career_ranks');
    }
};
