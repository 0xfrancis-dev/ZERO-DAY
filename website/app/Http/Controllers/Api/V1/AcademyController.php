<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Models\Assessment;
use App\Models\Course;
use App\Services\AssessmentService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class AcademyController extends Controller
{
    public function courses(): JsonResponse
    {
        $courses = Course::where('published', true)->with(['assessments' => fn ($q) => $q->where('kind', 'final')->select('id', 'course_id', 'key', 'title', 'pass_percent', 'max_attempts')])->orderBy('title')
            ->get(['id', 'key', 'title', 'description', 'difficulty', 'skills']);
        return response()->json(['courses' => $courses]);
    }

    /** The paper. `correct` is hidden by the model, so answers never leave the server. */
    public function assessment(string $key): JsonResponse
    {
        $a = Assessment::where('key', $key)->with('questions:id,assessment_id,type,prompt,options,points')->firstOrFail();
        return response()->json([
            'key' => $a->key, 'title' => $a->title, 'pass_percent' => $a->pass_percent, 'max_attempts' => $a->max_attempts,
            'questions' => $a->questions->map->only(['id', 'type', 'prompt', 'options', 'points'])->values(),
        ]);
    }

    public function submit(Request $request, string $key, AssessmentService $service): JsonResponse
    {
        $data = $request->validate(['answers' => ['required', 'array', 'max:200']]);
        $assessment = Assessment::where('key', $key)->with(['questions', 'course'])->firstOrFail();
        try {
            return response()->json($service->submit($request->user(), $assessment, $data['answers']));
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        }
    }
}
