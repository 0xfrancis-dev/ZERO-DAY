<?php

namespace Database\Seeders;

use App\Models\CareerRank;
use App\Models\PromotionRequirement;
use Illuminate\Database\Seeder;

class CareerSeeder extends Seeder
{
    public function run(): void
    {
        foreach (require __DIR__ . '/Content/career-ladder.php' as $r) {
            $rank = CareerRank::updateOrCreate(['rank_index' => $r['index']], ['key' => $r['key'], 'title' => $r['title'], 'monthly_salary' => $r['salary']]);
            foreach ($r['requirements'] as $key => $description) {
                PromotionRequirement::updateOrCreate(['career_rank_id' => $rank->id, 'requirement_key' => $key], ['description' => $description]);
            }
        }
    }
}
