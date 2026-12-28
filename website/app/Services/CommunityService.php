<?php

namespace App\Services;

use App\Domain\Community\PostSanitizer;
use App\Domain\RuleViolation;
use App\Models\AuditLog;
use App\Models\CommunityPost;
use App\Models\CommunityReport;
use App\Models\User;
use Illuminate\Contracts\Pagination\LengthAwarePaginator;

class CommunityService
{
    private const DAILY_LIMIT = 50;

    public function __construct(private readonly NotificationService $notifications)
    {
    }

    public function topics(int $perPage): LengthAwarePaginator
    {
        return CommunityPost::whereNull('parent_id')->where('status', 'visible')->with('author:id,name')
            ->withCount(['replies' => fn ($q) => $q->where('status', 'visible')])->orderByDesc('id')->paginate($perPage);
    }

    /** @return array<string,mixed> */
    public function present(CommunityPost $p, bool $withReplyCount = false): array
    {
        return [
            'id' => $p->id, 'parent_id' => $p->parent_id, 'title' => $p->title, 'body' => $p->body, 'author' => $p->author?->name ?? 'Former member',
            'created_at' => $p->created_at->toIso8601String(),
        ] + ($withReplyCount ? ['reply_count' => (int) ($p->replies_count ?? 0)] : []);
    }

    /** @return array{post:array<string,mixed>,replies:list<array<string,mixed>>} */
    public function thread(int $id): array
    {
        $post = CommunityPost::whereNull('parent_id')->where('status', 'visible')->with('author:id,name')->find($id);
        if ($post === null) {
            throw new RuleViolation('Post not found.', 404);
        }
        $replies = $post->replies()->where('status', 'visible')->with('author:id,name')->orderBy('id')->limit(200)->get();
        return ['post' => $this->present($post), 'replies' => $replies->map(fn ($r) => $this->present($r))->all()];
    }

    public function create(User $user, ?string $title, string $body, ?int $parentId): CommunityPost
    {
        if (!$user->hasVerifiedEmail()) {
            throw new RuleViolation('Verify your email address before posting.', 403);
        }
        $body = PostSanitizer::clean($body);
        $title = $title === null ? null : PostSanitizer::clean($title);
        if (mb_strlen($body) < 2) {
            throw new RuleViolation('Write something first.');
        }
        if ($parentId === null && ($title === null || mb_strlen($title) < 3)) {
            throw new RuleViolation('A new topic needs a title of at least 3 characters.');
        }
        if (CommunityPost::where('user_id', $user->id)->where('created_at', '>=', now()->subDay())->count() >= self::DAILY_LIMIT) {
            throw new RuleViolation('Daily posting limit reached. Try again tomorrow.', 429);
        }
        if ($parentId !== null) {
            $parent = CommunityPost::whereNull('parent_id')->where('status', 'visible')->find($parentId);
            if ($parent === null) {
                throw new RuleViolation('That topic is not available for replies.', 404);
            }
        }
        return CommunityPost::create(['user_id' => $user->id, 'parent_id' => $parentId, 'title' => $parentId === null ? $title : null, 'body' => $body, 'status' => 'visible'])->load('author:id,name');
    }

    public function removeOwn(User $user, int $id): void
    {
        $post = CommunityPost::where('id', $id)->where('user_id', $user->id)->where('status', '!=', 'removed')->first();
        if ($post === null) {
            throw new RuleViolation('Post not found.', 404);
        }
        $post->update(['status' => 'removed']);
        AuditLog::record($user->id, 'community.post.removed_by_author', 'community_post', (string) $post->id);
    }

    public function report(User $user, int $postId, string $reason): void
    {
        $post = CommunityPost::where('status', 'visible')->find($postId);
        if ($post === null) {
            throw new RuleViolation('Post not found.', 404);
        }
        if ($post->user_id === $user->id) {
            throw new RuleViolation('You cannot report your own post.');
        }
        CommunityReport::firstOrCreate(['post_id' => $post->id, 'reporter_id' => $user->id], ['reason' => PostSanitizer::clean(mb_substr($reason, 0, 250)), 'status' => 'open']);
        if (CommunityReport::where('post_id', $post->id)->where('status', 'open')->count() >= PostSanitizer::AUTO_HIDE_REPORTS) {
            $post->update(['status' => 'hidden', 'hidden_reason' => 'Held for review after several reports.']);
            AuditLog::record(null, 'community.post.auto_hidden', 'community_post', (string) $post->id);
        }
    }

    public function openReports(int $perPage): LengthAwarePaginator
    {
        return CommunityReport::where('status', 'open')->with('post.author:id,name')->orderBy('id')->paginate($perPage);
    }

    public function setStatus(User $moderator, int $postId, string $status, ?string $reason): CommunityPost
    {
        $post = CommunityPost::find($postId);
        if ($post === null) {
            throw new RuleViolation('Post not found.', 404);
        }
        $post->update(['status' => $status, 'hidden_reason' => $status === 'visible' ? null : mb_substr((string) $reason, 0, 250)]);
        AuditLog::record($moderator->id, 'community.post.' . $status, 'community_post', (string) $post->id, ['reason' => $reason]);
        return $post;
    }

    /** `actioned` hides the post and closes every open report on it; `dismissed` closes just this report. */
    public function resolveReport(User $moderator, int $reportId, string $outcome): void
    {
        $report = CommunityReport::with('post')->find($reportId);
        if ($report === null) {
            throw new RuleViolation('Report not found.', 404);
        }
        $now = now();
        if ($outcome === 'actioned') {
            $this->setStatus($moderator, $report->post_id, 'hidden', 'Hidden by a moderator after a report.');
            CommunityReport::where('post_id', $report->post_id)->where('status', 'open')->update(['status' => 'actioned', 'handled_by' => $moderator->id, 'handled_at' => $now]);
            if ($report->post?->user_id) {
                $author = User::find($report->post->user_id);
                $author && $this->notifications->send($author, 'moderation', 'A post of yours was hidden', 'A moderator hid one of your community posts after a report.', ['post_id' => $report->post_id]);
            }
        } else {
            $report->update(['status' => 'dismissed', 'handled_by' => $moderator->id, 'handled_at' => $now]);
            AuditLog::record($moderator->id, 'community.report.dismissed', 'community_report', (string) $report->id);
        }
    }
}
