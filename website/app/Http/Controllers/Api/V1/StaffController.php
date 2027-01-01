<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Models\AuditLog;
use App\Models\Certificate;
use App\Models\CommunityPost;
use App\Models\CommunityReport;
use App\Models\Course;
use App\Models\Role;
use App\Models\User;
use App\Services\CommunityService;
use App\Services\NotificationService;
use App\Services\SettingsService;
use App\Support\Page;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/**
 * Staff API (also used by the website's admin pages through Web\AdminController's shared AdminQueries). Every route is
 * behind `staff` plus one specific `permission:` middleware, and every change is written to the audit log.
 */
class StaffController extends Controller
{
    public function stats(): JsonResponse
    {
        return response()->json(['stats' => [
            'users' => User::count(), 'verified_users' => User::whereNotNull('email_verified_at')->count(),
            'certificates_active' => Certificate::where('status', 'active')->count(), 'certificates_revoked' => Certificate::where('status', 'revoked')->count(),
            'open_reports' => CommunityReport::where('status', 'open')->count(), 'published_courses' => Course::where('published', true)->count(),
        ]]);
    }

    public function users(Request $request): JsonResponse
    {
        $q = User::query()->with('roles:id,key')->orderBy('id');
        if (($term = trim((string) $request->query('q', ''))) !== '') {
            $like = '%' . str_replace(['%', '_'], ['\%', '\_'], $term) . '%';
            $q->where(fn ($w) => $w->where('name', 'like', $like)->orWhere('email', 'like', $like));
        }
        return response()->json(Page::of($q->paginate(Page::perPage($request->query('per_page'))), fn (User $u) => $this->presentUser($u)));
    }

    /** Replace a user's roles. You cannot remove your own admin access, and the last administrator cannot be demoted. */
    public function setRoles(Request $request, int $id): JsonResponse
    {
        $data = $request->validate(['roles' => ['present', 'array', 'max:10'], 'roles.*' => ['string', 'exists:roles,key']]);
        $target = User::findOrFail($id);
        $wasAdmin = $target->hasRole('admin');
        $willBeAdmin = in_array('admin', $data['roles'], true);

        if ($wasAdmin && !$willBeAdmin) {
            if ($target->id === $request->user()->id) {
                return response()->json(['message' => 'You cannot remove your own administrator role.'], 422);
            }
            $others = User::where('id', '!=', $target->id)->where(fn ($w) => $w->where('is_admin', true)->orWhereHas('roles', fn ($r) => $r->where('key', 'admin')))->count();
            if ($others === 0) {
                return response()->json(['message' => 'There must be at least one administrator.'], 422);
            }
        }
        $ids = Role::whereIn('key', $data['roles'])->pluck('id')->all();
        $target->roles()->sync(array_fill_keys($ids, ['assigned_at' => now()]));
        AuditLog::record($request->user()->id, 'staff.roles_set', 'user', (string) $target->id, ['roles' => array_values($data['roles'])]);
        return response()->json(['user' => $this->presentUser($target->fresh('roles'))]);
    }

    public function roles(): JsonResponse
    {
        return response()->json(['roles' => Role::with('permissions:id,key')->orderBy('id')->get()->map(fn ($r) => [
            'key' => $r->key, 'title' => $r->title, 'description' => $r->description, 'permissions' => $r->permissions->pluck('key')->all(),
        ])]);
    }

    public function courses(): JsonResponse
    {
        return response()->json(['courses' => Course::orderBy('id')->get()->map(fn ($c) => [
            'key' => $c->key, 'title' => $c->title, 'difficulty' => $c->difficulty, 'published' => (bool) $c->published, 'certificate_key' => $c->certificate_key,
        ])]);
    }

    public function setPublished(Request $request, string $key): JsonResponse
    {
        $data = $request->validate(['published' => ['required', 'boolean']]);
        $course = Course::where('key', $key)->firstOrFail();
        if ($data['published'] && !$course->modules()->exists()) {
            return response()->json(['message' => 'This course has no lessons yet, so it cannot be published.'], 422);
        }
        $course->update(['published' => (bool) $data['published']]);
        AuditLog::record($request->user()->id, $data['published'] ? 'staff.course_published' : 'staff.course_unpublished', 'course', $course->key);
        return response()->json(['course' => ['key' => $course->key, 'published' => (bool) $course->published]]);
    }

    public function certificates(Request $request): JsonResponse
    {
        $q = Certificate::query()->orderByDesc('id');
        if (($term = trim((string) $request->query('q', ''))) !== '') {
            $like = '%' . str_replace(['%', '_'], ['\%', '\_'], $term) . '%';
            $q->where(fn ($w) => $w->where('public_id', 'like', $like)->orWhere('holder_name', 'like', $like)->orWhere('title', 'like', $like));
        }
        return response()->json(Page::of($q->paginate(Page::perPage($request->query('per_page'))), fn (Certificate $c) => [
            'id' => $c->public_id, 'holder' => $c->holder_name, 'programme' => $c->title, 'issued_at' => $c->issued_at->format('Y-m-d'),
            'version' => (int) $c->version, 'status' => $c->status,
        ]));
    }

    public function auditLog(Request $request): JsonResponse
    {
        return response()->json(Page::of(AuditLog::orderByDesc('id')->paginate(Page::perPage($request->query('per_page'), 50)), fn (AuditLog $a) => [
            'id' => $a->id, 'actor_id' => $a->actor_id, 'action' => $a->action, 'subject_type' => $a->subject_type, 'subject_id' => $a->subject_id,
            'meta' => $a->meta ?? new \stdClass(), 'created_at' => $a->created_at?->toIso8601String(),
        ]));
    }

    public function broadcast(Request $request, NotificationService $notifications): JsonResponse
    {
        $data = $request->validate(['title' => ['required', 'string', 'min:3', 'max:160'], 'body' => ['required', 'string', 'min:3', 'max:500']]);
        return response()->json(['recipients' => $notifications->broadcast(strip_tags($data['title']), strip_tags($data['body']), $request->user())], 201);
    }

    // ---- integrations (settings.manage) ----

    public function settings(SettingsService $settings): JsonResponse
    {
        return response()->json([
            'settings' => $settings->status(),
            'redirect_uris' => ['google' => url('/auth/google/callback'), 'facebook' => url('/auth/facebook/callback')],
            'mail_driver' => config('mail.default'),
        ]);
    }

    public function updateSettings(Request $request, SettingsService $settings): JsonResponse
    {
        $data = $request->validate(['values' => ['required', 'array', 'max:40']]);
        return $this->guard(fn () => $settings->update($data['values'], $request->user()->id) + ['message' => 'Saved.']);
    }

    /** Sends a real message through the configured mail settings so the owner learns immediately whether they work. */
    public function testMail(Request $request): JsonResponse
    {
        $data = $request->validate(['to' => ['required', 'email', 'max:190']]);
        try {
            \Illuminate\Support\Facades\Mail::raw('This is a test message from ZERO//DAY. If you can read it, email sending works.', fn ($m) => $m->to($data['to'])->subject('ZERO//DAY email test'));
        } catch (\Throwable $e) {
            report($e);
            return response()->json(['message' => 'The email could not be sent: ' . mb_substr($e->getMessage(), 0, 200)], 422);
        }
        AuditLog::record($request->user()->id, 'settings.test_mail', 'settings', null);
        return response()->json(['message' => config('mail.default') === 'log' ? 'No SMTP server is configured, so the message was written to the log file only.' : 'Test email sent. Check the inbox (and spam).']);
    }

    // ---- community moderation ----

    public function reports(Request $request, CommunityService $community): JsonResponse
    {
        return response()->json(Page::of($community->openReports(Page::perPage($request->query('per_page'))), fn (CommunityReport $r) => [
            'id' => $r->id, 'reason' => $r->reason, 'created_at' => $r->created_at->toIso8601String(),
            'post' => ['id' => $r->post->id, 'title' => $r->post->title, 'body' => $r->post->body, 'status' => $r->post->status, 'author' => $r->post->author?->name],
        ]));
    }

    public function resolveReport(Request $request, int $id, CommunityService $community): JsonResponse
    {
        $data = $request->validate(['outcome' => ['required', 'in:actioned,dismissed']]);
        return $this->guard(function () use ($request, $id, $data, $community) {
            $community->resolveReport($request->user(), $id, $data['outcome']);
            return ['message' => 'Report ' . $data['outcome'] . '.'];
        });
    }

    public function setPostStatus(Request $request, int $id, CommunityService $community): JsonResponse
    {
        $data = $request->validate(['status' => ['required', 'in:visible,hidden'], 'reason' => ['nullable', 'string', 'max:250']]);
        return $this->guard(function () use ($request, $id, $data, $community) {
            $post = $community->setStatus($request->user(), $id, $data['status'], $data['reason'] ?? null);
            return ['post' => ['id' => $post->id, 'status' => $post->status]];
        });
    }

    /** @return array<string,mixed> */
    private function presentUser(User $u): array
    {
        return [
            'id' => $u->id, 'name' => $u->name, 'email' => $u->email, 'email_verified' => $u->hasVerifiedEmail(), 'is_admin' => (bool) $u->is_admin,
            'roles' => $u->roles->pluck('key')->all(), 'created_at' => $u->created_at?->toIso8601String(),
        ];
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
