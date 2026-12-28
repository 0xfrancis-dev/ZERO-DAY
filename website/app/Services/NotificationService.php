<?php

namespace App\Services;

use App\Models\AuditLog;
use App\Models\User;
use App\Models\UserNotification;
use Illuminate\Contracts\Pagination\LengthAwarePaginator;

/** Platform notifications: written by the server when something real happens (a certificate, an achievement, a promotion). */
class NotificationService
{
    /** @param array<string,mixed> $data */
    public function send(User $user, string $type, string $title, ?string $body = null, array $data = []): UserNotification
    {
        return UserNotification::create([
            'user_id' => $user->id, 'type' => $type, 'title' => mb_substr($title, 0, 160),
            'body' => $body === null ? null : mb_substr($body, 0, 500), 'data' => $data,
        ]);
    }

    public function page(User $user, bool $unreadOnly, int $perPage): LengthAwarePaginator
    {
        $q = UserNotification::where('user_id', $user->id)->orderByDesc('id');
        if ($unreadOnly) {
            $q->whereNull('read_at');
        }
        return $q->paginate($perPage);
    }

    /** @return array<string,mixed> */
    public function present(UserNotification $n): array
    {
        return [
            'id' => $n->id, 'type' => $n->type, 'title' => $n->title, 'body' => $n->body, 'data' => $n->data ?? new \stdClass(),
            'read' => $n->read_at !== null, 'created_at' => $n->created_at->toIso8601String(),
        ];
    }

    public function unreadCount(User $user): int
    {
        return UserNotification::where('user_id', $user->id)->whereNull('read_at')->count();
    }

    /** Only the owner's notification can be marked; anything else behaves as not found. */
    public function markRead(User $user, int $id): bool
    {
        $n = UserNotification::where('user_id', $user->id)->where('id', $id)->first();
        if ($n === null) {
            return false;
        }
        if ($n->read_at === null) {
            $n->update(['read_at' => now()]);
        }
        return true;
    }

    public function markAllRead(User $user): int
    {
        return UserNotification::where('user_id', $user->id)->whereNull('read_at')->update(['read_at' => now()]);
    }

    /** A notice from the team to every account. Returns how many accounts received it. */
    public function broadcast(string $title, string $body, ?User $actor): int
    {
        $count = 0;
        User::query()->select('id')->chunkById(500, function ($users) use ($title, $body, &$count): void {
            $now = now();
            $rows = $users->map(fn ($u) => [
                'user_id' => $u->id, 'type' => 'announcement', 'title' => mb_substr($title, 0, 160), 'body' => mb_substr($body, 0, 500),
                'data' => null, 'created_at' => $now, 'updated_at' => $now,
            ])->all();
            UserNotification::insert($rows);
            $count += count($rows);
        });
        AuditLog::record($actor?->id, 'notification.broadcast', 'notification', null, ['title' => $title, 'recipients' => $count]);
        return $count;
    }
}
