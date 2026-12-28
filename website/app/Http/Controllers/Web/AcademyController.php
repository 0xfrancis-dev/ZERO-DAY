<?php

namespace App\Http\Controllers\Web;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Models\Assessment;
use App\Models\AssessmentAttempt;
use App\Models\Certificate;
use App\Models\Course;
use App\Models\Lesson;
use App\Services\AcademyService;
use App\Services\AssessmentService;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;

/** Website pages for the Academy. All rules are in AcademyService / AssessmentService, shared with the API. */
class AcademyController extends Controller
{
    public function __construct(private readonly AcademyService $academy, private readonly AssessmentService $assessments)
    {
    }

    public function index(Request $request): Response
    {
        $courses = Course::where('published', true)->orderBy('title')->get()->map(function (Course $c) use ($request) {
            $e = $this->academy->enrollmentFor($request->user(), $c);
            $lessons = $this->academy->lessonsOf($c);
            return [
                'key' => $c->key, 'title' => $c->title, 'description' => $c->description, 'difficulty' => $c->difficulty, 'skills' => $c->skills,
                'lesson_count' => $lessons->count(), 'minutes' => (int) $lessons->sum('estimated_minutes'),
                'enrollment_status' => $e?->status, 'progress' => $e ? $this->academy->summary($c, $e, $lessons) : null,
            ];
        });
        return Inertia::render('Academy/Index', ['courses' => $courses]);
    }

    public function course(Request $request, string $key): Response
    {
        $course = Course::where('key', $key)->where('published', true)->firstOrFail();
        return Inertia::render('Academy/Course', ['outline' => $this->academy->outline($request->user(), $course)]);
    }

    public function enroll(Request $request, string $key): RedirectResponse
    {
        $course = Course::where('key', $key)->where('published', true)->firstOrFail();
        $this->academy->enroll($request->user(), $course);
        $first = $this->academy->lessonsOf($course)->first();
        return $first ? redirect()->route('academy.lesson', $first->key) : back();
    }

    public function withdraw(Request $request, string $key): RedirectResponse
    {
        $this->academy->withdraw($request->user(), Course::where('key', $key)->where('published', true)->firstOrFail());
        return back()->with('status', 'You have left this course. Your progress is kept if you rejoin.');
    }

    public function lesson(Request $request, string $key): Response|RedirectResponse
    {
        $lesson = Lesson::where('key', $key)->where('published', true)->with(['module.course', 'assessment:id,key'])->firstOrFail();
        $course = $lesson->module->course;
        try {
            $this->academy->open($request->user(), $lesson);
        } catch (RuleViolation $e) {
            abort_if($e->status === 404, 404);
            return redirect()->route('academy.course', $course->key)->withErrors(['academy' => $e->getMessage()]);
        }
        $ordered = $this->academy->lessonsOf($course)->values();
        $i = $ordered->search(fn (Lesson $l) => $l->id === $lesson->id);
        $e = $this->academy->enrollmentFor($request->user(), $course);
        return Inertia::render('Academy/Lesson', [
            'lesson' => ['key' => $lesson->key, 'title' => $lesson->title, 'kind' => $lesson->kind, 'body' => $lesson->body, 'estimated_minutes' => $lesson->estimated_minutes, 'assessment_key' => $lesson->assessment?->key],
            'completed' => in_array($lesson->id, $this->academy->completedLessonIds($e), true),
            'module' => ['title' => $lesson->module->title],
            'course' => ['key' => $course->key, 'title' => $course->title],
            'previous_key' => $i > 0 ? $ordered[$i - 1]->key : null,
            'next_key' => $i < $ordered->count() - 1 ? $ordered[$i + 1]->key : null,
        ]);
    }

    public function complete(Request $request, string $key): RedirectResponse
    {
        $lesson = Lesson::where('key', $key)->where('published', true)->with('module.course')->firstOrFail();
        try {
            $this->academy->complete($request->user(), $lesson);
        } catch (RuleViolation $e) {
            abort_if($e->status === 404, 404);
            return back()->withErrors(['academy' => $e->getMessage()]);
        }
        $ordered = $this->academy->lessonsOf($lesson->module->course)->values();
        $i = $ordered->search(fn (Lesson $l) => $l->id === $lesson->id);
        $next = $i < $ordered->count() - 1 ? $ordered[$i + 1] : null;
        return $next ? redirect()->route('academy.lesson', $next->key) : redirect()->route('academy.course', $lesson->module->course->key);
    }

    public function assessment(Request $request, string $key): Response
    {
        $a = Assessment::where('key', $key)->with(['questions:id,assessment_id,type,prompt,options,points', 'course'])->firstOrFail();
        $attempts = AssessmentAttempt::where('user_id', $request->user()->id)->where('assessment_id', $a->id);
        return Inertia::render('Academy/Assessment', [
            'assessment' => ['key' => $a->key, 'title' => $a->title, 'kind' => $a->kind, 'pass_percent' => $a->pass_percent, 'max_attempts' => $a->max_attempts,
                'questions' => $a->questions->map->only(['id', 'type', 'prompt', 'options', 'points'])->values()],
            'course' => ['key' => $a->course->key, 'title' => $a->course->title],
            'attempts_used' => (clone $attempts)->count(),
            'passed_before' => (clone $attempts)->where('passed', true)->exists(),
        ]);
    }

    public function submitAssessment(Request $request, string $key): RedirectResponse
    {
        $data = $request->validate(['answers' => ['present', 'array', 'max:200']]);
        $a = Assessment::where('key', $key)->with(['questions', 'course'])->firstOrFail();
        try {
            $result = $this->assessments->submit($request->user(), $a, $data['answers']);
        } catch (RuleViolation $e) {
            return back()->withErrors(['assessment' => $e->getMessage()]);
        }
        return back()->with('result', $result);
    }

    public function certificates(Request $request): Response
    {
        $items = Certificate::where('user_id', $request->user()->id)->orderByDesc('issued_at')->get()->map(fn (Certificate $c) => [
            'id' => $c->public_id, 'programme' => $c->title, 'skills' => $c->skills, 'issued_at' => $c->issued_at->format('Y-m-d'),
            'issuer' => $c->issuer, 'version' => $c->version, 'status' => $c->status,
        ]);
        return Inertia::render('Certificates', ['certificates' => $items]);
    }
}
