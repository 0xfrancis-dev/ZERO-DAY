<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Models\Certificate;
use App\Models\Course;
use App\Models\Enrollment;
use App\Services\AcademyService;
use App\Services\AchievementService;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;

class DashboardController extends Controller
{
    public function __construct(private readonly AcademyService $academy, private readonly AchievementService $achievements)
    {
    }

    public function __invoke(Request $request): Response
    {
        $certificates = Certificate::where('user_id', $request->user()->id)->orderByDesc('issued_at')->get()
            ->map(fn (Certificate $c) => [
                'id' => $c->public_id, 'programme' => $c->title, 'issued_at' => $c->issued_at->format('Y-m-d'),
                'status' => $c->status, 'version' => $c->version,
            ]);

        $courses = Course::where('published', true)->orderBy('title')->get(['key', 'title', 'difficulty']);

        $enrollments = Enrollment::where('user_id', $request->user()->id)->whereIn('status', ['active', 'completed'])->with('course')->orderByDesc('last_activity_at')->get()
            ->map(fn (Enrollment $e) => [
                'course_key' => $e->course->key, 'title' => $e->course->title, 'status' => $e->status,
                'progress' => $this->academy->summary($e->course, $e),
            ]);

        return Inertia::render('Dashboard', ['certificates' => $certificates, 'courses' => $courses, 'enrollments' => $enrollments, 'achievements' => $this->achievements->listFor($request->user())]);
    }
}
