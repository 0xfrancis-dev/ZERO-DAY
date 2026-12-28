<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
    /**
     * `social_accounts` already exists (created in 2026_12_20_000004 from the archive). This extends it for Stage 4:
     * the provider's email (for display only) and one link per provider per account.
     * Provider access tokens are deliberately NOT stored: sign-in only needs to know who the provider says this is.
     */
    public function up(): void
    {
        if (!Schema::hasTable('social_accounts')) {
            Schema::create('social_accounts', function (Blueprint $table) {
                $table->id();
                $table->foreignId('user_id')->constrained()->cascadeOnDelete();
                $table->string('provider', 32);
                $table->string('provider_user_id');
                $table->timestamps();
                $table->unique(['provider', 'provider_user_id']);
            });
        }
        Schema::table('social_accounts', function (Blueprint $table) {
            $table->string('email', 190)->nullable();
            $table->unique(['user_id', 'provider']);
        });
    }

    public function down(): void
    {
        Schema::table('social_accounts', function (Blueprint $table) {
            $table->dropUnique(['user_id', 'provider']);
            $table->dropColumn('email');
        });
    }
};
