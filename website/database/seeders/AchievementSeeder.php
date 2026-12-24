<?php

namespace Database\Seeders;

use App\Models\Achievement;
use Illuminate\Database\Seeder;

class AchievementSeeder extends Seeder
{
    public function run(): void
    {
        $defs = [
            ['first-steps', 'First steps', 'Complete your first lesson.', 'lessons_completed', ['count' => 1]],
            ['getting-going', 'Getting going', 'Complete 10 lessons.', 'lessons_completed', ['count' => 10]],
            ['dedicated-learner', 'Dedicated learner', 'Complete 25 lessons.', 'lessons_completed', ['count' => 25]],
            ['foundations-complete', 'Foundations complete', 'Complete the Cybersecurity Foundations programme.', 'course_completed', ['course_key' => 'cybersecurity-foundations']],
            ['command-line-complete', 'Command line complete', 'Complete the Linux and Command Line programme.', 'course_completed', ['course_key' => 'linux-command-line']],
            ['first-certificate', 'First certificate', 'Earn your first ZERO//DAY platform certificate.', 'certificate_earned', ['count' => 1]],
            ['double-certified', 'Double certified', 'Earn two ZERO//DAY platform certificates.', 'certificate_earned', ['count' => 2]],
        ];
        foreach ($defs as $i => [$key, $title, $description, $type, $params]) {
            Achievement::updateOrCreate(['key' => $key], ['title' => $title, 'description' => $description, 'rule_type' => $type, 'rule_params' => $params, 'position' => $i + 1, 'active' => true]);
        }
    }
}
