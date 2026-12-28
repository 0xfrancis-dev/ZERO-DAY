<?php

namespace App\Services;

use App\Domain\Game\CloudSavePolicy;
use App\Domain\RuleViolation;
use App\Models\GameSave;
use App\Models\User;
use Illuminate\Support\Facades\DB;

class CloudSaveService
{
    public const MAX_SLOTS = 5;

    /** @return array<string,mixed> */
    public function present(GameSave $s, bool $withPayload): array
    {
        return [
            'slot' => $s->slot, 'version' => (int) $s->version, 'checksum' => $s->checksum, 'size' => strlen($s->payload),
            'device_name' => $s->device_name, 'updated_at' => $s->updated_at->toIso8601String(),
        ] + ($withPayload ? ['payload' => $s->payload] : []);
    }

    /** @return list<array<string,mixed>> */
    public function list(User $user): array
    {
        return GameSave::where('user_id', $user->id)->orderBy('slot')->get()->map(fn ($s) => $this->present($s, false))->all();
    }

    public function get(User $user, string $slot): ?GameSave
    {
        return GameSave::where('user_id', $user->id)->where('slot', $slot)->first();
    }

    /** @return array<string,mixed> */
    public function put(User $user, string $slot, string $payload, ?int $baseVersion, ?string $device): array
    {
        CloudSavePolicy::assertValidPayload($payload);
        return DB::transaction(function () use ($user, $slot, $payload, $baseVersion, $device): array {
            $existing = GameSave::where('user_id', $user->id)->where('slot', $slot)->lockForUpdate()->first();
            $version = CloudSavePolicy::nextVersion($existing?->version, $baseVersion);
            if ($existing === null && GameSave::where('user_id', $user->id)->count() >= self::MAX_SLOTS) {
                throw new RuleViolation('You can keep up to ' . self::MAX_SLOTS . ' cloud save slots. Delete one first.');
            }
            $save = GameSave::updateOrCreate(['user_id' => $user->id, 'slot' => $slot], [
                'version' => $version, 'payload' => $payload, 'checksum' => CloudSavePolicy::checksum($payload), 'device_name' => $device,
            ]);
            return $this->present($save, false);
        });
    }

    public function delete(User $user, string $slot): bool
    {
        return GameSave::where('user_id', $user->id)->where('slot', $slot)->delete() > 0;
    }
}
