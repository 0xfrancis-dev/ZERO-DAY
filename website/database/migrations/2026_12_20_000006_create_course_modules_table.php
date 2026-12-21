<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    /** Owner-approved Academy schema (docs/PROPOSAL-academy-schema.md). */
    public function up(): void
    {
        Schema::create('course_modules', function (Blueprint $table) {
            $table->id();
            $table->foreignId('course_id')->constrained()->restrictOnDelete();
            $table->string('key', 64);
            $table->string('title', 160);
            $table->string('summary', 500)->nullable();
            $table->unsignedSmallInteger('position');
            $table->boolean('published')->default(false);
            $table->timestamps();

            $table->unique(['course_id', 'key']);
            $table->unique(['course_id', 'position']);
            $table->index(['course_id', 'published', 'position']);
        });
    }

    public function down(): void
    {
        Schema::dropIfExists('course_modules');
    }
};
