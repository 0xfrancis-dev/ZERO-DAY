import test from 'node:test';
import assert from 'node:assert/strict';
import { checkConnection } from '../src/logic/connection';

const resp = (status: number, body: string) => (async () => new Response(body, { status })) as unknown as typeof fetch;

test('404 JSON from the verify route means the API is reachable', async () => {
  const r = await checkConnection('http://x.test', resp(404, JSON.stringify({ status: 'unknown', valid: false })));
  assert.equal(r.state, 'reachable');
});

test('200 HTML (wrong service) is flagged, not accepted', async () => {
  const r = await checkConnection('http://x.test', resp(200, '<html>nginx</html>'));
  assert.equal(r.state, 'server_error');
  assert.match(r.detail, /does not look like/);
});

test('5xx is a server error', async () => {
  assert.equal((await checkConnection('http://x.test', resp(500, ''))).state, 'server_error');
});

test('network failure is unreachable with a helpful hint', async () => {
  const f = (async () => {
    throw new TypeError('fail');
  }) as unknown as typeof fetch;
  const r = await checkConnection('http://x.test', f);
  assert.equal(r.state, 'unreachable');
  assert.match(r.detail, /0\.0\.0\.0/);
});

test('hits the documented public route without a token', async () => {
  let url = '';
  let headers: HeadersInit | undefined;
  const f = (async (u: string, init: RequestInit) => {
    url = u;
    headers = init.headers;
    return new Response('{"status":"unknown"}', { status: 404 });
  }) as unknown as typeof fetch;
  await checkConnection('http://x.test/', f);
  assert.equal(url, 'http://x.test/api/v1/certificates/verify/ZD-CONNECTION-CHECK');
  assert.equal((headers as Record<string, string>).Authorization, undefined);
});
