<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    public function up(): void
    {
        Schema::create('courses', function (Blueprint $table) {
            $table->id();
            $table->string('key')->unique();
            $table->string('title');
            $table->text('description')->nullable();
            $table->string('difficulty', 16)->default('beginner');
            $table->string('certificate_key')->nullable()->index(); // the programme certificate this course earns
            $table->json('skills')->nullable();
            $table->boolean('published')->default(false);
            $table->timestamps();
        });

        Schema::create('assessments', function (Blueprint $table) {
            $table->id();
            $table->foreignId('course_id')->constrained()->cascadeOnDelete();
            $table->string('key')->unique();
            $table->string('title');
            $table->unsignedTinyInteger('pass_percent')->default(70);
            $table->unsignedSmallInteger('max_attempts')->default(3); // 0 = unlimited
            $table->timestamps();
        });

        Schema::create('assessment_questions', function (Blueprint $table) {
            $table->id();
            $table->foreignId('assessment_id')->constrained()->cascadeOnDelete();
            $table->string('type', 16); // single | multi | truefalse | short
            $table->text('prompt');
            $table->json('options')->nullable();
            $table->json('correct'); // never sent to clients
            $table->unsignedSmallInteger('points')->default(1);
            $table->timestamps();
        });

        Schema::create('assessment_attempts', function (Blueprint $table) {
            $table->id();
            $table->foreignId('user_id')->constrained()->cascadeOnDelete();
            $table->foreignId('assessment_id')->constrained()->cascadeOnDelete();
            $table->unsignedTinyInteger('score_percent');
            $table->boolean('passed');
            $table->json('answers');
            $table->timestamps();
            $table->index(['user_id', 'assessment_id']);
        });
    }

    public function down(): void
    {
        Schema::dropIfExists('assessment_attempts');
        Schema::dropIfExists('assessment_questions');
        Schema::dropIfExists('assessments');
        Schema::dropIfExists('courses');
    }
};
