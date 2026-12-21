<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    /**
     * `course_module_id` is a plain indexed column, not a database foreign key: SQLite cannot add a foreign key to an
     * existing table in place. The application enforces the relationship; a PostgreSQL migration can add the constraint.
     */
    public function up(): void
    {
        Schema::table('assessments', function (Blueprint $table) {
            $table->unsignedBigInteger('course_module_id')->nullable()->index();
            $table->string('kind', 16)->default('final'); // final | module_check
        });
    }

    public function down(): void
    {
        Schema::table('assessments', function (Blueprint $table) {
            $table->dropIndex(['course_module_id']);
            $table->dropColumn(['course_module_id', 'kind']);
        });
    }
};
