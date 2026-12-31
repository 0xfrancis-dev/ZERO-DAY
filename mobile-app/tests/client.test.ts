import test from 'node:test';
import assert from 'node:assert/strict';
import { ApiClient, joinUrl } from '../src/api/client';
import { ApiError } from '../src/api/errors';
import { createServices } from '../src/api/services';

type Call = { url: string; init: RequestInit };

function fakeFetch(responses: Array<{ status: number; body?: unknown } | 'throw'>, calls: Call[]): typeof fetch {
  let i = 0;
  return (async (url: string, init: RequestInit) => {
    calls.push({ url, init });
    const r = responses[Math.min(i++, responses.length - 1)]!;
    if (r === 'throw') throw new TypeError('network down');
    return new Response(r.body === undefined ? '' : JSON.stringify(r.body), { status: r.status });
  }) as unknown as typeof fetch;
}

const base = { baseUrl: 'http://x.test/', getToken: () => 'tok', retryDelayMs: 1 };

test('joinUrl builds /api/v1 paths without double slashes', () => {
  assert.equal(joinUrl('http://x.test/', '/me'), 'http://x.test/api/v1/me');
  assert.equal(joinUrl('http://x.test', 'me'), 'http://x.test/api/v1/me');
});

test('sends bearer token on authenticated requests, not on public ones', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, fetchImpl: fakeFetch([{ status: 200, body: {} }], calls) });
  await api.request('/me');
  await api.request('/verify/abc', { auth: false });
  assert.equal((calls[0]!.init.headers as Record<string, string>).Authorization, 'Bearer tok');
  assert.equal((calls[1]!.init.headers as Record<string, string>).Authorization, undefined);
});

test('GET retries on network failure then succeeds', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, fetchImpl: fakeFetch(['throw', { status: 200, body: { ok: 1 } }], calls) });
  const out = await api.request<{ ok: number }>('/me');
  assert.equal(out.ok, 1);
  assert.equal(calls.length, 2);
});

test('POST is never retried (server counts attempts)', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, fetchImpl: fakeFetch(['throw', { status: 200, body: {} }], calls) });
  await assert.rejects(() => api.request('/academy/assessments/k/submit', { method: 'POST', body: { answers: {} } }), (e: unknown) => e instanceof ApiError && e.kind === 'network');
  assert.equal(calls.length, 1);
});

test('401 on an authenticated request triggers onUnauthorized once; public 401 does not', async () => {
  let n = 0;
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, onUnauthorized: () => n++, fetchImpl: fakeFetch([{ status: 401, body: { message: 'Unauthenticated.' } }], calls) });
  await assert.rejects(() => api.request('/me'), (e: unknown) => e instanceof ApiError && e.kind === 'unauthorized');
  assert.equal(n, 1);
  await assert.rejects(() => api.request('/verify/x', { auth: false }));
  assert.equal(n, 1);
});

test('422 maps to validation error with field errors and is not retried', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({
    ...base,
    fetchImpl: fakeFetch([{ status: 422, body: { message: 'Invalid', errors: { email: ['Taken.'] } } }], calls),
  });
  await assert.rejects(
    () => api.request('/auth/register', { method: 'POST', body: {}, auth: false }),
    (e: unknown) => e instanceof ApiError && e.kind === 'validation' && e.fieldErrors.email?.[0] === 'Taken.',
  );
  assert.equal(calls.length, 1);
});

test('5xx on GET is retried, then surfaced as server error', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, getRetries: 1, fetchImpl: fakeFetch([{ status: 500 }], calls) });
  await assert.rejects(() => api.request('/me'), (e: unknown) => e instanceof ApiError && e.kind === 'server');
  assert.equal(calls.length, 2);
});

test('timeout is reported as offline-type error', async () => {
  const slow = ((_: string, init: RequestInit) =>
    new Promise((_res, rej) => init.signal!.addEventListener('abort', () => rej(new Error('aborted'))))) as unknown as typeof fetch;
  const api = new ApiClient({ ...base, timeoutMs: 10, getRetries: 0, fetchImpl: slow });
  await assert.rejects(() => api.request('/me'), (e: unknown) => e instanceof ApiError && e.kind === 'timeout' && e.isOffline);
});

test('services use the real backend paths and body shapes', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, fetchImpl: fakeFetch([{ status: 200, body: {} }], calls) });
  const s = createServices(api);
  await s.submitAssessment('cybersecurity-foundations-final', { '1': '1', '2': false });
  await s.promote();
  await s.me();
  await s.courseDetail('cybersecurity-foundations');
  await s.enroll('cybersecurity-foundations');
  await s.withdraw('cybersecurity-foundations');
  await s.lesson('fnd-intro');
  await s.verify('ZD-AAAA');
  const urls = calls.map((c) => `${c.init.method} ${c.url.replace('http://x.test/api/v1', '')}`);
  assert.deepEqual(urls, [
    'POST /assessments/cybersecurity-foundations-final/submit',
    'POST /career/promote',
    'GET /profile',
    'GET /courses/cybersecurity-foundations',
    'POST /academy/courses/cybersecurity-foundations/enroll',
    'DELETE /academy/courses/cybersecurity-foundations/enroll',
    'GET /academy/lessons/fnd-intro',
    'GET /certificates/verify/ZD-AAAA',
  ]);
  assert.deepEqual(JSON.parse(String(calls[0]!.init.body)), { answers: { '1': '1', '2': false } });
});

test('lesson completion is a bare idempotent POST (no Idempotency-Key, empty body); Retry-After is parsed', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, fetchImpl: fakeFetch([{ status: 200, body: {} }], calls) });
  await createServices(api).completeLesson('fnd-intro');
  const h = calls[0]!.init.headers as Record<string, string>;
  assert.equal(h['Idempotency-Key'], undefined);
  assert.equal(calls[0]!.url, 'http://x.test/api/v1/academy/lessons/fnd-intro/complete');
  assert.equal(calls[0]!.init.method, 'POST');
  assert.equal(calls[0]!.init.body, '{}');

  const limited = (async () => new Response('{}', { status: 429, headers: { 'Retry-After': '7' } })) as unknown as typeof fetch;
  await assert.rejects(
    () => new ApiClient({ ...base, getRetries: 0, fetchImpl: limited }).request('/profile'),
    (e: unknown) => e instanceof ApiError && e.kind === 'rate_limited' && e.retryAfterSeconds === 7,
  );
  const conflict = (async () => new Response('{}', { status: 409 })) as unknown as typeof fetch;
  await assert.rejects(() => new ApiClient({ ...base, fetchImpl: conflict }).request('/x', { method: 'POST', body: {} }), (e: unknown) => e instanceof ApiError && e.kind === 'conflict');
});

test('PATCH is never retried and profile update sends the documented body', async () => {
  const calls: Call[] = [];
  const api = new ApiClient({ ...base, fetchImpl: fakeFetch(['throw', { status: 200, body: {} }], calls) });
  await assert.rejects(() => createServices(api).updateProfile({ portfolio_visibility: 'public' }));
  assert.equal(calls.length, 1);
  assert.equal(calls[0]!.init.method, 'PATCH');
  assert.equal(calls[0]!.url, 'http://x.test/api/v1/profile');
  assert.equal(calls[0]!.init.body, '{"portfolio_visibility":"public"}');
});

test('notifications and community use page-based paging', async () => {
  const calls: Call[] = [];
  const s = createServices(new ApiClient({ ...base, fetchImpl: fakeFetch([{ status: 200, body: {} }], calls) }));
  await s.notifications(2);
  await s.communityPosts(3);
  await s.createPost('Hello there', 'Body text');
  assert.ok(calls[0]!.url.endsWith('/notifications?page=2&per_page=20'));
  assert.ok(calls[1]!.url.endsWith('/community/posts?page=3&per_page=20'));
  assert.deepEqual(JSON.parse(String(calls[2]!.init.body)), { title: 'Hello there', body: 'Body text' });
});
