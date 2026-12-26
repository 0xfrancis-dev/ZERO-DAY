<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Models\Certificate;
use App\Services\CertificateService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;
use App\Domain\RuleViolation;

class CertificateController extends Controller
{
    /** The signed-in user's own certificates (all statuses, so a revoked one is visible to its holder). */
    public function mine(Request $request): JsonResponse
    {
        $items = Certificate::where('user_id', $request->user()->id)->orderByDesc('issued_at')->get()
            ->map(fn (Certificate $c) => [
                'id' => $c->public_id, 'programme' => $c->title, 'skills' => $c->skills, 'issued_at' => $c->issued_at->format('Y-m-d'),
                'issuer' => $c->issuer, 'version' => $c->version, 'status' => $c->status,
                'verify_url' => url('/api/v1/certificates/verify/' . $c->public_id), 'page_url' => url('/verify/' . $c->public_id),
                'pdf_url' => $c->status === 'active' ? url('/api/v1/certificates/' . $c->public_id . '/pdf') : null,
            ]);
        return response()->json(['certificates' => $items, 'disclaimer' => config('zeroday.disclaimer')]);
    }

    /** PUBLIC. Anyone with the id (for example from the QR code) can check a certificate. */
    public function verify(string $publicId, CertificateService $service): JsonResponse
    {
        $result = $service->verify($publicId);
        return response()->json($result, $result['status'] === 'unknown' ? 404 : 200);
    }

    /** The holder's own printable copy (PDF with a QR code to the public verification page). */
    public function pdf(Request $request, string $publicId, CertificateService $service): \Symfony\Component\HttpFoundation\Response
    {
        $cert = Certificate::where('public_id', $publicId)->where('user_id', $request->user()->id)->first();
        if ($cert === null) {
            return response()->json(['message' => 'Certificate not found.'], 404);
        }
        try {
            $bytes = $service->pdf($cert);
        } catch (RuleViolation $e) {
            return response()->json(['message' => $e->getMessage()], $e->status);
        }
        return response($bytes, 200, ['Content-Type' => 'application/pdf', 'Content-Disposition' => 'attachment; filename="zeroday-certificate-' . $cert->public_id . '.pdf"', 'X-Content-Type-Options' => 'nosniff']);
    }
}
