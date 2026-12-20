<?php

namespace Database\Seeders;

use App\Models\Assessment;
use App\Models\Course;
use Illuminate\Database\Seeder;

/**
 * STARTER CONTENT ONLY. The questions below are placeholders that show the data model; they must be replaced with
 * reviewed course content before any certificate is presented as meaningful.
 */
class AcademySeeder extends Seeder
{
    public function run(): void
    {
        $programmes = [
            ['cybersecurity-foundations', 'Cybersecurity Foundations', 'beginner', ['Threat and risk basics', 'Authentication and access control', 'Reading simple logs', 'Incident triage']],
            ['linux-command-line', 'Linux and Command Line', 'beginner', ['Navigating a file system', 'Searching and filtering text', 'Permissions', 'Pipes and redirection']],
            ['networking-fundamentals', 'Networking Fundamentals', 'beginner', ['IP addressing and ports', 'DNS', 'Reading traffic summaries', 'Firewall rules']],
            ['siem-log-analysis', 'SIEM and Log Analysis', 'intermediate', ['Log correlation', 'Timelines', 'Alert tuning']],
            ['digital-forensics', 'Digital Forensics', 'intermediate', ['Evidence handling', 'Chain of custody', 'Artifact analysis']],
            ['incident-response', 'Incident Response', 'intermediate', ['Containment', 'Eradication and recovery', 'Reporting']],
            ['security-governance-risk', 'Security Governance and Risk', 'advanced', ['Risk registers', 'Policies', 'Compliance basics']],
            ['cloud-security', 'Cloud Security', 'advanced', ['Shared responsibility', 'Identity in the cloud', 'Misconfiguration']],
        ];

        foreach ($programmes as [$key, $title, $difficulty, $skills]) {
            Course::updateOrCreate(['key' => $key], [
                'title' => $title, 'description' => 'Starter programme. Content to be written and reviewed.', 'difficulty' => $difficulty,
                'certificate_key' => $key, 'skills' => $skills, 'published' => true,
            ]);
        }

        $course = Course::where('key', 'cybersecurity-foundations')->firstOrFail();
        $assessment = Assessment::updateOrCreate(['key' => 'cybersecurity-foundations-final'], [
            'course_id' => $course->id, 'title' => 'Cybersecurity Foundations - Final assessment (SAMPLE)', 'pass_percent' => 70, 'max_attempts' => 3,
        ]);
        $assessment->questions()->delete();
        $assessment->questions()->createMany([
            ['type' => 'single', 'prompt' => 'Which log entry is the strongest sign of a brute-force attack?', 'options' => ['One failed login', '44 failed logins from one address in 10 minutes', 'A successful login at 09:00', 'A logout'], 'correct' => ['1'], 'points' => 2],
            ['type' => 'truefalse', 'prompt' => 'A login from an unfamiliar country proves the account owner is guilty of misconduct.', 'options' => null, 'correct' => [false], 'points' => 1],
            ['type' => 'multi', 'prompt' => 'Which of these are good first steps when a phishing email is reported?', 'options' => ['Read the headers', 'Delete all email', 'Check the link in a safe sandbox', 'Blame the employee'], 'correct' => ['0', '2'], 'points' => 2],
            ['type' => 'short', 'prompt' => 'Which Linux command counts the lines of its input?', 'options' => null, 'correct' => ['wc -l', 'wc'], 'points' => 1],
        ]);
    }
}
