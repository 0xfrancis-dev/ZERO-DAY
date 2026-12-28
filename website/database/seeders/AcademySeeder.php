<?php

namespace Database\Seeders;

use App\Models\Assessment;
use App\Models\Course;
use App\Models\CourseModule;
use App\Models\Lesson;
use Illuminate\Database\Seeder;
use Illuminate\Support\Facades\DB;

/**
 * Seeds the Academy catalogue. Two programmes have full DRAFT content (database/seeders/Content/*.php) that still needs review by a
 * qualified person (config zeroday.content_reviewed). The remaining programmes are listed as unpublished placeholders: they do not
 * appear in the catalogue until real content exists. Safe to run repeatedly; it never touches users, attempts, progress or certificates.
 */
class AcademySeeder extends Seeder
{
    /** @var array<string,array{0:string,1:string,2:array<int,string>}> */
    private const PLANNED = [
        'networking-fundamentals' => ['Networking Fundamentals', 'beginner', ['IP addressing and ports', 'DNS', 'Reading traffic summaries', 'Firewall rules']],
        'siem-log-analysis' => ['SIEM and Log Analysis', 'intermediate', ['Log correlation', 'Timelines', 'Alert tuning']],
        'digital-forensics' => ['Digital Forensics', 'intermediate', ['Evidence handling', 'Chain of custody', 'Artifact analysis']],
        'incident-response' => ['Incident Response', 'intermediate', ['Containment', 'Eradication and recovery', 'Reporting']],
        'security-governance-risk' => ['Security Governance and Risk', 'advanced', ['Risk registers', 'Policies', 'Compliance basics']],
        'cloud-security' => ['Cloud Security', 'advanced', ['Shared responsibility', 'Identity in the cloud', 'Misconfiguration']],
    ];

    public function run(): void
    {
        foreach (self::PLANNED as $key => [$title, $difficulty, $skills]) {
            Course::updateOrCreate(['key' => $key], [
                'title' => $title, 'description' => 'Planned programme. Content has not been written yet.', 'difficulty' => $difficulty,
                'certificate_key' => $key, 'skills' => $skills, 'published' => false,
            ]);
        }

        foreach (['cybersecurity-foundations', 'linux-command-line'] as $file) {
            $this->seedProgramme(require __DIR__ . '/Content/' . $file . '.php');
        }
    }

    /** @param array<string,mixed> $c */
    private function seedProgramme(array $c): void
    {
        DB::transaction(function () use ($c): void {
            $meta = $c['course'];
            $course = Course::updateOrCreate(['key' => $meta['key']], [
                'title' => $meta['title'], 'description' => $meta['description'], 'difficulty' => $meta['difficulty'],
                'certificate_key' => $meta['key'], 'skills' => $meta['skills'], 'published' => true,
            ]);

            foreach (array_values($c['modules']) as $mi => $m) {
                $module = CourseModule::updateOrCreate(['course_id' => $course->id, 'key' => $m['key']], [
                    'title' => $m['title'], 'summary' => $m['summary'], 'position' => $mi + 1, 'published' => true,
                ]);

                foreach (array_values($m['lessons']) as $li => $l) {
                    $assessmentId = null;
                    if ($l['kind'] === 'knowledge_check') {
                        $check = Assessment::updateOrCreate(['key' => $l['key']], [
                            'course_id' => $course->id, 'title' => $l['title'], 'pass_percent' => 70, 'max_attempts' => 0,
                            'course_module_id' => $module->id, 'kind' => 'module_check',
                        ]);
                        $this->syncQuestions($check, $l['check']);
                        $assessmentId = $check->id;
                    }

                    $existing = Lesson::where('key', $l['key'])->first();
                    $body = $l['body'] ?? null;
                    $version = $existing === null ? 1 : $existing->version + ($existing->body !== $body ? 1 : 0);
                    Lesson::updateOrCreate(['key' => $l['key']], [
                        'course_module_id' => $module->id, 'title' => $l['title'], 'kind' => $l['kind'], 'body' => $body,
                        'estimated_minutes' => $l['minutes'], 'position' => $li + 1, 'required' => true,
                        'assessment_id' => $assessmentId, 'version' => $version, 'published' => true,
                    ]);
                }
            }

            $f = $c['final'];
            $final = Assessment::updateOrCreate(['key' => $f['key']], [
                'course_id' => $course->id, 'title' => $f['title'], 'pass_percent' => $f['pass_percent'], 'max_attempts' => $f['max_attempts'],
                'course_module_id' => null, 'kind' => 'final',
            ]);
            $this->syncQuestions($final, $f['questions']);
        });
    }

    /**
     * Updates questions in place by order so existing question ids (and past attempts) stay meaningful; extra rows are removed.
     *
     * @param list<array<string,mixed>> $questions
     */
    private function syncQuestions(Assessment $assessment, array $questions): void
    {
        $existing = $assessment->questions()->orderBy('id')->get()->values();
        foreach ($questions as $i => $q) {
            if (isset($existing[$i])) {
                $existing[$i]->update($q);
            } else {
                $assessment->questions()->create($q);
            }
        }
        foreach ($existing->slice(count($questions)) as $extra) {
            $extra->delete();
        }
    }
}
