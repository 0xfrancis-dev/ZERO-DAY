import test from 'node:test';
import assert from 'node:assert/strict';
import { ApiError } from '../src/api/errors';
import type { CompleteLessonResponse } from '../src/api/types';
import type { KeyValueStore } from '../src/storage/cache';
import { IDEMPOTENCY_KEY_PATTERN, newIdempotencyKey } from '../src/sync/idempotency';
import { BACKOFF_MS, MAX_ATTEMPTS, SyncQueue, backoffDelay, clearAllQueues, decideAfterError } from '../src/sync/queue';

function store(): KeyValueStore & { map: Map<string, string> } {
  const map = new Map<string, string>();
  return {
    map,
    getItem: async (k) => map.get(k) ?? null,
    setItem: async (k, v) => void map.set(k, v),
    removeItem: async (k) => void map.delete(k),
    getAllKeys: async () => [...map.keys()],
  };
}

const ok = (_lesson: string): CompleteLessonResponse => ({
  status: 'completed',
  enrollment: { status: 'active', enrolled_at: null, completed_at: null },
  progress: { required_total: 2, required_done: 1, percent: 50, all_required_done: false, next_lesson_key: null },
});
const err = (status: number, kind: ApiError['kind'], ra: number | null = null) => new ApiError(kind, status, `e${status}`, {}, ra);

function make(clock: { t: number }, s = store(), user = 'a@b.co') {
  let n = 0;
  return { s, q: new SyncQueue(s, user, () => `key-${++n}`, () => clock.t) };
}

test('idempotency keys are lowercase UUID v4 in every code path', () => {
  assert.match(newIdempotencyKey(), IDEMPOTENCY_KEY_PATTERN);
  assert.match(newIdempotencyKey(undefined), IDEMPOTENCY_KEY_PATTERN);
  assert.match(newIdempotencyKey({ getRandomValues: (a) => a.fill(255) }), IDEMPOTENCY_KEY_PATTERN);
  assert.match(newIdempotencyKey({ randomUUID: () => 'NOT-A-UUID' }), IDEMPOTENCY_KEY_PATTERN, 'bad native value falls back');
  assert.notEqual(newIdempotencyKey(undefined), newIdempotencyKey(undefined));
});

test('backoff follows 5s, 30s, 2min, 10min then stays at 10min', () => {
  assert.deepEqual([1, 2, 3, 4, 5, 9].map(backoffDelay), [5000, 30000, 120000, 600000, 600000, 600000]);
  assert.equal(BACKOFF_MS.length, 4);
});

test('decision table matches the proposal', () => {
  assert.deepEqual(decideAfterError(err(401, 'unauthorized'), 1), { action: 'pause' });
  assert.equal(decideAfterError(err(404, 'not_found'), 1).action, 'drop');
  assert.equal(decideAfterError(err(422, 'validation'), 1).action, 'drop');
  assert.deepEqual(decideAfterError(err(429, 'rate_limited', 12), 1), { action: 'retry', delayMs: 12000 });
  assert.equal(decideAfterError(err(409, 'conflict'), 1).action, 'drop', 'locked lesson is not retried');
  assert.equal(decideAfterError(err(403, 'forbidden'), 1).action, 'drop', 'not enrolled is not retried');
  assert.deepEqual(decideAfterError(new ApiError('network', 0, 'x'), 1), { action: 'retry', delayMs: 5000 });
  assert.deepEqual(decideAfterError(err(500, 'server'), 2), { action: 'retry', delayMs: 30000 });
  assert.deepEqual(decideAfterError(new ApiError('timeout', 0, 'x'), MAX_ATTEMPTS), { action: 'attention' });
});

test('enqueue never duplicates a lesson and keeps the same key', async () => {
  const { q } = make({ t: 1000 });
  const a = await q.enqueue('c', 'l1');
  const b = await q.enqueue('c', 'l1');
  assert.equal(a.idempotencyKey, b.idempotencyKey);
  assert.equal((await q.list()).length, 1);
});

test('process sends in order, with the stored key, and empties the queue on success', async () => {
  const { q } = make({ t: 1000 });
  await q.enqueue('c', 'l1');
  await q.enqueue('c', 'l2');
  const sent: string[] = [];
  const r = await q.process(async (i) => {
    sent.push(`${i.lessonKey}:${i.idempotencyKey}`);
    return ok(i.lessonKey);
  });
  assert.deepEqual(sent, ['l1:key-1', 'l2:key-2']);
  assert.equal(r.synced.length, 2);
  assert.equal((await q.list()).length, 0);
});

test('network failure keeps the item, reuses the SAME key on retry, and preserves order', async () => {
  const clock = { t: 1000 };
  const { q } = make(clock);
  await q.enqueue('c', 'l1');
  await q.enqueue('c', 'l2');
  let calls = 0;
  const r1 = await q.process(async () => {
    calls++;
    throw new ApiError('network', 0, 'down');
  });
  assert.equal(calls, 1, 'stops at first failure so order is preserved');
  assert.equal(r1.nextAttemptAt, 1000 + 5000);
  assert.equal((await q.list()).length, 2);

  // too early: nothing is sent
  const r2 = await q.process(async () => {
    calls++;
    return ok('x');
  });
  assert.equal(calls, 1);
  assert.equal(r2.synced.length, 0);

  clock.t = 7000;
  const keys: string[] = [];
  const r3 = await q.process(async (i) => {
    keys.push(i.idempotencyKey);
    return ok(i.lessonKey);
  });
  assert.deepEqual(keys, ['key-1', 'key-2']);
  assert.equal(r3.synced.length, 2);
});

test('401 pauses the queue and keeps every item', async () => {
  const { q } = make({ t: 0 });
  await q.enqueue('c', 'l1');
  await q.enqueue('c', 'l2');
  const r = await q.process(async () => {
    throw err(401, 'unauthorized');
  });
  assert.equal(r.paused, true);
  assert.equal((await q.list()).length, 2);
});

test('404 and 422 drop the item and report why; later items still go', async () => {
  const { q } = make({ t: 0 });
  await q.enqueue('c', 'gone');
  await q.enqueue('c', 'fine');
  const r = await q.process(async (i) => {
    if (i.lessonKey === 'gone') throw err(404, 'not_found');
    return ok(i.lessonKey);
  });
  assert.equal(r.dropped.length, 1);
  assert.match(r.dropped[0]!.reason, /no longer available/);
  assert.equal(r.synced.length, 1);
  assert.equal((await q.list()).length, 0);
});

test('after 20 failed attempts an item needs attention and the user can retry it', async () => {
  const clock = { t: 0 };
  const { q } = make(clock);
  await q.enqueue('c', 'l1');
  for (let i = 0; i < MAX_ATTEMPTS; i++) {
    clock.t += 1_000_000;
    await q.process(async () => {
      throw new ApiError('server', 500, 'x');
    });
  }
  assert.equal((await q.list())[0]!.status, 'needs_attention');
  await q.retryAttention();
  const item = (await q.list())[0]!;
  assert.equal(item.status, 'pending');
  assert.equal(item.attempts, 0);
});

test('queues are per user, and clearAllQueues removes them all but not other keys', async () => {
  const s = store();
  s.map.set('zd.cache.v1.courses', 'keep');
  const clock = { t: 0 };
  const a = make(clock, s, 'a@b.co').q;
  const b = make(clock, s, 'B@b.co').q;
  await a.enqueue('c', 'l1');
  assert.equal((await b.list()).length, 0);
  await b.enqueue('c', 'l1');
  await clearAllQueues(s);
  assert.equal((await a.list()).length + (await b.list()).length, 0);
  assert.equal(s.map.get('zd.cache.v1.courses'), 'keep');
});

test('queue item never contains a client score, percent or completion time field', async () => {
  const { q } = make({ t: 5 });
  const item = await q.enqueue('c', 'l1');
  assert.deepEqual(Object.keys(item).sort(), ['attempts', 'courseKey', 'idempotencyKey', 'lessonKey', 'nextAttemptAt', 'queuedAt', 'status']);
});

test('an item enqueued while a sync pass is in flight is NOT lost', async () => {
  const clock = { t: 0 };
  const { q } = make(clock);
  await q.enqueue('c', 'l1');
  let release!: () => void;
  const gate = new Promise<void>((r) => (release = r));
  const pass = q.process(async (i) => {
    await gate; // simulate a slow network call
    return ok(i.lessonKey);
  });
  await new Promise((r) => setTimeout(r, 5));
  await q.enqueue('c', 'l2'); // user completes another lesson mid-sync
  release();
  const r = await pass;
  assert.equal(r.synced.length, 1);
  const left = await q.list();
  assert.deepEqual(left.map((i) => i.lessonKey), ['l2']);
});

test('concurrent enqueues of different lessons are all kept', async () => {
  const { q } = make({ t: 0 });
  await Promise.all([q.enqueue('c', 'a'), q.enqueue('c', 'b'), q.enqueue('c', 'c'), q.enqueue('c', 'a')]);
  assert.deepEqual((await q.list()).map((i) => i.lessonKey).sort(), ['a', 'b', 'c']);
});
