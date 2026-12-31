<?php

namespace App\Http\Controllers\Web;

use App\Http\Controllers\Api\V1\AdminController as CertificateActions;
use App\Http\Controllers\Api\V1\StaffController;
use App\Http\Controllers\Controller;
use App\Services\CertificateService;
use App\Services\CommunityService;
use App\Services\NotificationService;
use App\Services\SettingsService;
use Illuminate\Http\RedirectResponse;
use Illuminate\Http\Request;
use Inertia\Inertia;
use Inertia\Response;
use Symfony\Component\HttpFoundation\Response as HttpResponse;

/**
 * The staff pages. There is deliberately ONE implementation of every staff action: these methods call the same
 * StaffController the API uses, so the website and the API cannot drift apart on rules, limits or audit logging.
 * Routes are protected by `staff` plus the same per-action `permission:` middleware as the API.
 */
class AdminController extends Controller
{
    public function __construct(private readonly StaffController $staff)
    {
    }

    public function index(): Response
    {
        return Inertia::render('Admin/Index', $this->staff->stats()->getData(true));
    }

    public function users(Request $request): Response
    {
        return Inertia::render('Admin/Users', [
            'users' => $this->staff->users($request)->getData(true), 'roles' => $this->staff->roles()->getData(true)['roles'], 'q' => (string) $request->query('q', ''),
        ]);
    }

    public function setRoles(Request $request, int $id): RedirectResponse
    {
        return $this->outcome($this->staff->setRoles($request, $id), 'Roles updated.');
    }

    public function courses(): Response
    {
        return Inertia::render('Admin/Courses', $this->staff->courses()->getData(true) + ['content_reviewed' => (bool) config('zeroday.content_reviewed')]);
    }

    public function setPublished(Request $request, string $key): RedirectResponse
    {
        return $this->outcome($this->staff->setPublished($request, $key), 'Course updated.');
    }

    public function certificates(Request $request): Response
    {
        return Inertia::render('Admin/Certificates', ['certificates' => $this->staff->certificates($request)->getData(true), 'q' => (string) $request->query('q', '')]);
    }

    public function revoke(Request $request, string $publicId, CertificateService $service): RedirectResponse
    {
        return $this->outcome(app(CertificateActions::class)->revoke($request, $publicId, $service), 'Certificate revoked.');
    }

    public function reissue(Request $request, string $publicId, CertificateService $service): RedirectResponse
    {
        return $this->outcome(app(CertificateActions::class)->reissue($request, $publicId, $service), 'Certificate reissued.');
    }

    public function community(Request $request, CommunityService $community): Response
    {
        return Inertia::render('Admin/Community', ['reports' => $this->staff->reports($request, $community)->getData(true)]);
    }

    public function resolveReport(Request $request, int $id, CommunityService $community): RedirectResponse
    {
        return $this->outcome($this->staff->resolveReport($request, $id, $community), 'Report handled.');
    }

    public function integrations(SettingsService $settings): Response
    {
        return Inertia::render('Admin/Integrations', $this->staff->settings($settings)->getData(true));
    }

    public function saveIntegrations(Request $request, SettingsService $settings): RedirectResponse
    {
        return $this->outcome($this->staff->updateSettings($request, $settings), 'Settings saved.');
    }

    public function testMail(Request $request): RedirectResponse
    {
        $res = $this->staff->testMail($request);
        return $this->outcome($res, (string) (json_decode((string) $res->getContent(), true)['message'] ?? 'Done.'));
    }

    public function audit(Request $request): Response
    {
        return Inertia::render('Admin/Audit', ['entries' => $this->staff->auditLog($request)->getData(true)]);
    }

    public function broadcast(Request $request, NotificationService $notifications): RedirectResponse
    {
        $res = $this->staff->broadcast($request, $notifications);
        return $this->outcome($res, 'Notice sent to ' . ($res->getData(true)['recipients'] ?? 0) . ' accounts.');
    }

    private function outcome(HttpResponse $response, string $success): RedirectResponse
    {
        $data = json_decode((string) $response->getContent(), true) ?: [];
        if ($response->getStatusCode() >= 400) {
            return back()->withErrors(['message' => $data['message'] ?? 'That could not be done.']);
        }
        return back()->with('status', $success);
    }
}
