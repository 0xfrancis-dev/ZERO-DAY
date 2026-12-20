<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Controller;
use App\Models\Certificate;
use App\Models\Course;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;

class DashboardController extends Controller
{
    public function __invoke(Request $request): Response
    {
        $certificates = Certificate::where('user_id', $request->user()->id)->orderByDesc('issued_at')->get()
            ->map(fn (Certificate $c) => [
                'id' => $c->public_id, 'programme' => $c->title, 'issued_at' => $c->issued_at->format('Y-m-d'),
                'status' => $c->status, 'version' => $c->version,
            ]);

        $courses = Course::where('published', true)->orderBy('title')->get(['key', 'title', 'difficulty']);

        return Inertia::render('Dashboard', ['certificates' => $certificates, 'courses' => $courses]);
    }
}
