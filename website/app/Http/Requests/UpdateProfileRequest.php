<?php

namespace App\Http\Requests;

use App\Models\UserProfile;
use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;

/** Shared by the API (PATCH /api/v1/profile) and the website form. Every field is optional; unknown fields are ignored. */
class UpdateProfileRequest extends FormRequest
{
    public function authorize(): bool
    {
        return $this->user() !== null;
    }

    /** @return array<string,mixed> */
    public function rules(): array
    {
        return [
            'name' => ['sometimes', 'required', 'string', 'min:2', 'max:80'],
            'bio' => ['sometimes', 'nullable', 'string', 'max:500'],
            'country_code' => ['sometimes', 'nullable', 'string', 'size:2', 'alpha:ascii'],
            'portfolio_visibility' => ['sometimes', Rule::in(UserProfile::VISIBILITIES)],
        ];
    }
}
