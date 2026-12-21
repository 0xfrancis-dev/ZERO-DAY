import test from 'node:test';
import assert from 'node:assert/strict';
import type { AssessmentQuestion } from '../src/api/types';
import { buildAnswerPayload, isAnswered, toggleMulti, unansweredQuestions, attemptsLabel } from '../src/logic/assessment';
import { certificateTone, summaryRows, formatDate } from '../src/logic/display';
import { normalizePublicId, validateLogin, validatePassword, validateRegister } from '../src/logic/validation';
import { DataCache, type KeyValueStore } from '../src/storage/cache';

const q = (id: number, type: AssessmentQuestion['type']): AssessmentQuestion => ({ id, type, prompt: 'p', options: ['a', 'b', 'c'], points: 1 });

test('password rule mirrors server: 10+ chars, letters and numbers', () => {
  assert.ok(validatePassword('short1'));
  assert.ok(validatePassword('allletterslong'));
  assert.ok(validatePassword('1234567890123'));
  assert.equal(validatePassword('goodpassw0rd'), undefined);
});

test('register and login validation', () => {
  const e = validateRegister({ name: 'A', email: 'nope', password: 'x', confirm: 'y' });
  assert.ok(e.name && e.email && e.password && e.confirm);
  assert.deepEqual(validateRegister({ name: 'Ada', email: 'a@b.co', password: 'goodpassw0rd', confirm: 'goodpassw0rd' }), {});
  assert.ok(validateLogin({ email: '', password: '' }).email);
});

test('normalizePublicId accepts raw ids and verification links', () => {
  assert.equal(normalizePublicId('  ZD-ABC-123 '), 'ZD-ABC-123');
  assert.equal(normalizePublicId('http://h/api/v1/verify/ZD-ABC-123'), 'ZD-ABC-123');
});

test('answers: answered detection per question type', () => {
  assert.equal(isAnswered(q(1, 'single'), '0'), true);
  assert.equal(isAnswered(q(1, 'single'), undefined), false);
  assert.equal(isAnswered(q(2, 'truefalse'), false), true, 'false is a valid answer');
  assert.equal(isAnswered(q(3, 'multi'), []), false);
  assert.equal(isAnswered(q(4, 'short'), '   '), false);
});

test('answers: multi toggle is sorted numerically and reversible', () => {
  let v = toggleMulti(undefined, '2');
  v = toggleMulti(v, '0');
  v = toggleMulti(v, '10');
  assert.deepEqual(v, ['0', '2', '10']);
  assert.deepEqual(toggleMulti(v, '2'), ['0', '10']);
});

test('answers: payload contains only answered questions, keyed by id, short answers trimmed', () => {
  const qs = [q(1, 'single'), q(2, 'truefalse'), q(3, 'short'), q(4, 'multi')];
  const payload = buildAnswerPayload(qs, { '1': '1', '2': false, '3': '  wc -l ' });
  assert.deepEqual(payload, { '1': '1', '2': false, '3': 'wc -l' });
  assert.deepEqual(unansweredQuestions(qs, { '1': '1', '2': false, '3': 'x' }).map((x) => x.id), [4]);
});

test('attempts label handles unlimited', () => {
  assert.equal(attemptsLabel(2, 3), '2 of 3 attempts used');
  assert.match(attemptsLabel(2, 0), /unlimited/);
});

test('display: summary rows only take top-level primitives and never throw on odd shapes', () => {
  assert.deepEqual(summaryRows({ rankTitle: 'Junior Analyst', salary: 52000, nested: { a: 1 }, list: [1] }), [
    { key: 'Rank Title', value: 'Junior Analyst' },
    { key: 'Salary', value: '52000' },
  ]);
  assert.deepEqual(summaryRows(null), []);
  assert.deepEqual(summaryRows('text'), []);
  assert.deepEqual(summaryRows([1, 2]), []);
});

test('display: certificate tones and date formatting', () => {
  assert.equal(certificateTone('active'), 'good');
  assert.equal(certificateTone('revoked'), 'bad');
  assert.equal(certificateTone('superseded'), 'warn');
  assert.match(formatDate('2026-12-20'), /2026/);
  assert.equal(formatDate('garbage'), 'garbage');
});

function memoryStore(): KeyValueStore & { map: Map<string, string> } {
  const map = new Map<string, string>();
  return {
    map,
    getItem: async (k) => map.get(k) ?? null,
    setItem: async (k, v) => void map.set(k, v),
    removeItem: async (k) => void map.delete(k),
    getAllKeys: async () => [...map.keys()],
  };
}

test('cache: round-trips with server fetch time and clears only its own keys', async () => {
  const store = memoryStore();
  store.map.set('other.app.key', 'keep');
  const cache = new DataCache(store);
  await cache.write('courses', { n: 1 }, new Date('2026-12-20T10:00:00Z'));
  const hit = await cache.read<{ n: number }>('courses');
  assert.deepEqual(hit?.data, { n: 1 });
  assert.equal(hit?.fetchedAt, '2026-12-20T10:00:00.000Z');
  await cache.clearAll();
  assert.equal(await cache.read('courses'), null);
  assert.equal(store.map.get('other.app.key'), 'keep');
});

test('cache: corrupt entries read as a miss instead of throwing', async () => {
  const store = memoryStore();
  store.map.set('zd.cache.v1.bad', '{not json');
  assert.equal(await new DataCache(store).read('bad'), null);
});

test('normalizePublicId survives malformed percent-encoding', () => {
  assert.equal(normalizePublicId('http://h/api/v1/verify/%E0%A4'), '%E0%A4');
});
