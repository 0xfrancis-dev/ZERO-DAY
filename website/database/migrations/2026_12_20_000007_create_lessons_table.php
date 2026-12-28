<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    public function up(): void
    {
        Schema::create('lessons', function (Blueprint $table) {
            $table->id();
            $table->foreignId('course_module_id')->constrained('course_modules')->restrictOnDelete();
            $table->string('key', 96)->unique();
            $table->string('title', 160);
            $table->string('kind', 24); // reading | guided_exercise | knowledge_check
            $table->longText('body')->nullable(); // Markdown; rendered without raw HTML. Null for knowledge_check
            $table->unsignedSmallInteger('estimated_minutes')->default(5);
            $table->unsignedSmallInteger('position');
            $table->boolean('required')->default(true);
            $table->foreignId('assessment_id')->nullable()->constrained('assessments')->restrictOnDelete();
            $table->unsignedInteger('version')->default(1);
            $table->boolean('published')->default(false);
            $table->timestamps();

            $table->unique(['course_module_id', 'position']);
            $table->index(['course_module_id', 'published', 'position']);
        });
    }

    public function down(): void
    {
        Schema::dropIfExists('lessons');
    }
};
