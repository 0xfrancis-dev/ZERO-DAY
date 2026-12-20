<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Models\Certificate;
use App\Services\CertificateService;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class CertificateController extends Controller
{
    /** The signed-in user's own certificates (all statuses, so a revoked one is visible to its holder). */
    public function mine(Request $request): JsonResponse
    {
        $items = Certificate::where('user_id', $request->user()->id)->orderByDesc('issued_at')->get()
            ->map(fn (Certificate $c) => [
                'id' => $c->public_id, 'programme' => $c->title, 'skills' => $c->skills, 'issued_at' => $c->issued_at->format('Y-m-d'),
                'issuer' => $c->issuer, 'version' => $c->version, 'status' => $c->status,
                'verify_url' => url('/api/v1/certificates/verify/' . $c->public_id),
            ]);
        return response()->json(['certificates' => $items, 'disclaimer' => config('zeroday.disclaimer')]);
    }

    /** PUBLIC. Anyone with the id (for example from the QR code) can check a certificate. */
    public function verify(string $publicId, CertificateService $service): JsonResponse
    {
        $result = $service->verify($publicId);
        return response()->json($result, $result['status'] === 'unknown' ? 404 : 200);
    }
}
