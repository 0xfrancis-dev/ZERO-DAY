<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    /** An opaque public address for a portfolio, created only when the user makes it public. Never derived from the user id or email. */
    public function up(): void
    {
        Schema::table('user_profiles', function (Blueprint $table) {
            $table->string('portfolio_slug', 24)->nullable()->unique();
        });
    }

    public function down(): void
    {
        Schema::table('user_profiles', function (Blueprint $table) {
            $table->dropUnique(['portfolio_slug']);
            $table->dropColumn('portfolio_slug');
        });
    }
};
