import { ApiError } from '../api/errors';
import type { CompleteLessonResponse } from '../api/types';
import type { KeyValueStore } from '../storage/cache';

/** Retry table. The server's lesson-complete call is natively idempotent, so a retry can never double count. */
export const BACKOFF_MS = [5_000, 30_000, 120_000, 600_000] as const;
export const MAX_ATTEMPTS = 20;
const PREFIX = 'zd.syncq.v1.';

export interface QueueItem {
  /** Local identity of this queued action (not sent to the server; completion is idempotent server-side). */
  idempotencyKey: string;
  courseKey: string;
  lessonKey: string;
  /** Shown to the user only. NEVER sent: the server stamps completion time. */
  queuedAt: string;
  attempts: number;
  nextAttemptAt: number;
  status: 'pending' | 'needs_attention';
}

export type Decision =
  | { action: 'retry'; delayMs: number }
  | { action: 'pause' }
  | { action: 'drop'; reason: string }
  | { action: 'attention' };

export function backoffDelay(attempts: number): number {
  return BACKOFF_MS[Math.min(Math.max(attempts - 1, 0), BACKOFF_MS.length - 1)] ?? 600_000;
}

/** What to do with a queued item after the server (or network) answered with an error. `attempts` already includes this try. */
export function decideAfterError(err: unknown, attempts: number): Decision {
  if (!(err instanceof ApiError)) return { action: 'retry', delayMs: backoffDelay(attempts) };
  switch (err.kind) {
    case 'unauthorized':
      return { action: 'pause' };
    case 'not_found':
      return { action: 'drop', reason: 'This lesson is no longer available.' };
    case 'validation':
      return { action: 'drop', reason: err.message };
    case 'forbidden':
      return { action: 'drop', reason: err.message || 'You are not enrolled in this course.' };
    case 'conflict':
      return { action: 'drop', reason: err.message || 'This lesson is locked until the earlier lessons are complete.' };
    case 'rate_limited':
      return { action: 'retry', delayMs: Math.max(1, err.retryAfterSeconds ?? 1) * 1000 };
    default:
      return attempts >= MAX_ATTEMPTS ? { action: 'attention' } : { action: 'retry', delayMs: backoffDelay(attempts) };
  }
}

export interface ProcessResult {
  synced: Array<{ item: QueueItem; response: CompleteLessonResponse }>;
  dropped: Array<{ item: QueueItem; reason: string }>;
  paused: boolean;
  /** Epoch ms when the next retry is due, if any item is still waiting. */
  nextAttemptAt: number | null;
}

export type Performer = (item: QueueItem) => Promise<CompleteLessonResponse>;

export class SyncQueue {
  /** Serialises every read-modify-write on this queue (never held during network calls). */
  private lock: Promise<unknown> = Promise.resolve();

  private withLock<T>(fn: () => Promise<T>): Promise<T> {
    const run = this.lock.then(fn, fn);
    this.lock = run.catch(() => undefined);
    return run;
  }

  constructor(
    private readonly store: KeyValueStore,
    private readonly userKey: string,
    private readonly makeKey: () => string,
    private readonly now: () => number = Date.now,
  ) {}

  private get storageKey(): string {
    return PREFIX + this.userKey.trim().toLowerCase();
  }

  async list(): Promise<QueueItem[]> {
    try {
      const raw = await this.store.getItem(this.storageKey);
      const parsed = raw ? (JSON.parse(raw) as QueueItem[]) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch {
      return [];
    }
  }

  private async save(items: QueueItem[]): Promise<void> {
    try {
      await this.store.setItem(this.storageKey, JSON.stringify(items));
    } catch {
      /* best effort */
    }
  }

  /** Adds a completion. The same lesson is never queued twice. */
  enqueue(courseKey: string, lessonKey: string): Promise<QueueItem> {
    return this.withLock(() => this.enqueueUnlocked(courseKey, lessonKey));
  }

  private async enqueueUnlocked(courseKey: string, lessonKey: string): Promise<QueueItem> {
    const items = await this.list();
    const existing = items.find((i) => i.courseKey === courseKey && i.lessonKey === lessonKey);
    if (existing) return existing;
    const item: QueueItem = {
      idempotencyKey: this.makeKey(),
      courseKey,
      lessonKey,
      queuedAt: new Date(this.now()).toISOString(),
      attempts: 0,
      nextAttemptAt: 0,
      status: 'pending',
    };
    await this.save([...items, item]);
    return item;
  }

  /** Sends due items strictly in order. Stops at the first item that must wait, so order is preserved. */
  async process(perform: Performer): Promise<ProcessResult> {
    const result: ProcessResult = { synced: [], dropped: [], paused: false, nextAttemptAt: null };
    const items = await this.list();
    const remaining: QueueItem[] = [];
    let stopped = false;

    for (const original of items) {
      if (stopped) {
        remaining.push(original);
        continue;
      }
      if (original.status === 'needs_attention' || original.nextAttemptAt > this.now()) {
        remaining.push(original);
        if (original.status === 'pending') {
          result.nextAttemptAt = Math.min(result.nextAttemptAt ?? Infinity, original.nextAttemptAt);
          stopped = true;
        }
        continue;
      }
      const item: QueueItem = { ...original, attempts: original.attempts + 1 };
      try {
        const response = await perform(item);
        result.synced.push({ item, response });
      } catch (e) {
        const d = decideAfterError(e, item.attempts);
        if (d.action === 'drop') {
          result.dropped.push({ item, reason: d.reason });
        } else if (d.action === 'pause') {
          result.paused = true;
          remaining.push(item);
          stopped = true;
        } else if (d.action === 'attention') {
          remaining.push({ ...item, status: 'needs_attention' });
        } else {
          const nextAttemptAt = this.now() + d.delayMs;
          remaining.push({ ...item, nextAttemptAt });
          result.nextAttemptAt = Math.min(result.nextAttemptAt ?? Infinity, nextAttemptAt);
          stopped = true;
        }
      }
    }
    // Re-read under the lock and keep anything enqueued while we were talking to the server.
    await this.withLock(async () => {
      const snapshot = new Set(items.map((i) => i.idempotencyKey));
      const latest = await this.list();
      const added = latest.filter((i) => !snapshot.has(i.idempotencyKey));
      await this.save([...remaining, ...added]);
    });
    return result;
  }

  /** User chose "Retry" on an item that needs attention. */
  retryAttention(): Promise<void> {
    return this.withLock(async () => {
      const items = await this.list();
      await this.save(items.map((i) => (i.status === 'needs_attention' ? { ...i, status: 'pending', attempts: 0, nextAttemptAt: 0 } : i)));
    });
  }

  async clear(): Promise<void> {
    try {
      await this.store.removeItem(this.storageKey);
    } catch {
      /* best effort */
    }
  }
}

/** Remove every account's queue (explicit sign-out on a shared device). */
export async function clearAllQueues(store: KeyValueStore): Promise<void> {
  try {
    const keys = (await store.getAllKeys()).filter((k) => k.startsWith(PREFIX));
    await Promise.all(keys.map((k) => store.removeItem(k)));
  } catch {
    /* best effort */
  }
}
