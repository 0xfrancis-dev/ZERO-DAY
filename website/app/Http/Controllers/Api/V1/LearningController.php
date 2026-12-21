<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Models\Course;
use App\Models\Enrollment;
use App\Models\Lesson;
use App\Services\AcademyService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/** Course outline, enrolment, lessons and progress. Every call is scoped to the signed-in user. */
class LearningController extends Controller
{
    public function __construct(private readonly AcademyService $academy)
    {
    }

    public function course(Request $request, string $key): JsonResponse
    {
        return response()->json($this->academy->outline($request->user(), $this->publishedCourse($key)));
    }

    public function enroll(Request $request, string $key): JsonResponse
    {
        return $this->guard(function () use ($request, $key) {
            $course = $this->publishedCourse($key);
            $e = $this->academy->enroll($request->user(), $course);
            return ['enrollment' => $this->enrollmentBody($e), 'progress' => $this->academy->summary($course, $e)];
        });
    }

    public function withdraw(Request $request, string $key): JsonResponse
    {
        $course = $this->publishedCourse($key);
        $e = $this->academy->withdraw($request->user(), $course);
        return response()->json(['enrollment' => $e === null ? null : $this->enrollmentBody($e->refresh())]);
    }

    public function lesson(Request $request, string $key): JsonResponse
    {
        return $this->guard(function () use ($request, $key) {
            $lesson = $this->findLesson($key);
            $this->academy->open($request->user(), $lesson);
            $course = $lesson->module->course;
            $ordered = $this->academy->lessonsOf($course)->values();
            $i = $ordered->search(fn (Lesson $l) => $l->id === $lesson->id);
            $e = $this->academy->enrollmentFor($request->user(), $course);
            $done = in_array($lesson->id, $this->academy->completedLessonIds($e), true);
            return [
                'lesson' => [
                    'key' => $lesson->key, 'title' => $lesson->title, 'kind' => $lesson->kind, 'body' => $lesson->body,
                    'estimated_minutes' => $lesson->estimated_minutes, 'required' => (bool) $lesson->required, 'version' => $lesson->version,
                    'assessment_key' => $lesson->assessment?->key,
                ],
                'status' => $done ? 'completed' : 'in_progress',
                'module' => ['key' => $lesson->module->key, 'title' => $lesson->module->title],
                'course_key' => $course->key,
                'previous_key' => $i > 0 ? $ordered[$i - 1]->key : null,
                'next_key' => $i < $ordered->count() - 1 ? $ordered[$i + 1]->key : null,
            ];
        });
    }

    public function complete(Request $request, string $key): JsonResponse
    {
        return $this->guard(function () use ($request, $key) {
            $lesson = $this->findLesson($key);
            $this->academy->complete($request->user(), $lesson);
            $course = $lesson->module->course;
            $e = $this->academy->enrollmentFor($request->user(), $course)->refresh();
            return ['status' => 'completed', 'enrollment' => $this->enrollmentBody($e), 'progress' => $this->academy->summary($course, $e)];
        });
    }

    public function progress(Request $request): JsonResponse
    {
        $items = Enrollment::where('user_id', $request->user()->id)->with('course')->orderByDesc('last_activity_at')->get()
            ->map(fn (Enrollment $e) => [
                'course_key' => $e->course->key, 'course_title' => $e->course->title,
                'enrollment' => $this->enrollmentBody($e), 'progress' => $this->academy->summary($e->course, $e),
            ])->values();
        return response()->json(['enrollments' => $items]);
    }

    private function publishedCourse(string $key): Course
    {
        return Course::where('key', $key)->where('published', true)->firstOrFail();
    }

    private function findLesson(string $key): Lesson
    {
        return Lesson::where('key', $key)->where('published', true)->with(['module.course', 'assessment:id,key'])->firstOrFail();
    }

    /** @return array<string,mixed> */
    private function enrollmentBody(Enrollment $e): array
    {
        return ['status' => $e->status, 'enrolled_at' => $e->enrolled_at->toIso8601String(), 'completed_at' => $e->completed_at?->toIso8601String(), 'last_activity_at' => $e->last_activity_at?->toIso8601String()];
    }

    /** @param callable():array<string,mixed> $fn */
    private function guard(callable $fn): JsonResponse
    {
        try {
            return response()->json($fn());
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        }
    }
}
