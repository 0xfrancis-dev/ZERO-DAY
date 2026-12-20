<?php

namespace App\Http\Controllers\Api\V1;

use App\Domain\RuleViolation;
use App\Http\Controllers\Controller;
use App\Models\AuditLog;
use App\Models\Certificate;
use App\Services\CertificateService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

/** Administrator actions. Routes are behind the `admin` middleware; every action is written to the audit log. */
class AdminController extends Controller
{
    public function revoke(Request $request, string $publicId, CertificateService $service): JsonResponse
    {
        $data = $request->validate(['reason' => ['required', 'string', 'min:3', 'max:250']]);
        $cert = Certificate::where('public_id', $publicId)->firstOrFail();
        try {
            $service->revoke($cert, $data['reason'], $request->user());
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], 422);
        }
        return response()->json($service->verify($publicId));
    }

    public function reissue(Request $request, string $publicId, CertificateService $service): JsonResponse
    {
        $cert = Certificate::where('public_id', $publicId)->firstOrFail();
        try {
            $new = $service->reissue($cert, $request->user());
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], 422);
        }
        return response()->json($service->verify($new->public_id), 201);
    }

    public function auditLog(Request $request): JsonResponse
    {
        $rows = AuditLog::orderByDesc('id')->limit(min(200, max(1, (int) $request->query('limit', 50))))->get();
        return response()->json(['entries' => $rows]);
    }
}
