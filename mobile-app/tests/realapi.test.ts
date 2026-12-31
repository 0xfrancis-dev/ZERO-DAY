import test from 'node:test';
import assert from 'node:assert/strict';
import { parseMarkdown, stripInline } from '../src/logic/markdown';
import { currentRankIndex, formatCredits } from '../src/logic/career';
import { portfolioSlug, portfolioUrl } from '../src/logic/portfolio';
import { validatePost } from '../src/logic/community';

test('markdown: headings, paragraphs, lists, code and quotes become native blocks', () => {
  const md = ['# Title', '', 'First **bold** line', 'continues here.', '', '- one', '- two', '', '1. a', '2. b', '', '```bash', 'ls -la', '```', '', '> careful'].join('\n');
  const b = parseMarkdown(md);
  assert.deepEqual(b[0], { type: 'heading', text: 'Title' });
  assert.deepEqual(b[1], { type: 'paragraph', text: 'First bold line continues here.' });
  assert.deepEqual(b[2], { type: 'list', items: ['one', 'two'], ordered: false });
  assert.deepEqual(b[3], { type: 'list', items: ['a', 'b'], ordered: true });
  assert.deepEqual(b[4], { type: 'code', language: 'bash', text: 'ls -la' });
  assert.deepEqual(b[5], { type: 'callout', text: 'careful' });
});

test('markdown: raw HTML, images and link targets are never output', () => {
  assert.equal(stripInline('<script>alert(1)</script>Hi [site](javascript:alert(1)) ![x](http://e/p.png)'), 'alert(1)Hi site x');
  const out = JSON.stringify(parseMarkdown('<img src=x onerror=alert(1)>\n\n[click](http://evil.example)'));
  assert.ok(!out.includes('<'));
  assert.ok(!out.includes('evil.example'));
});

test('markdown: unterminated code fence, empty input and tables do not throw', () => {
  assert.deepEqual(parseMarkdown(''), []);
  assert.equal(parseMarkdown('```\nunclosed')[0]?.type, 'code');
  const t = parseMarkdown('| a | b |\n|---|---|\n| 1 | 2 |');
  assert.deepEqual(t.map((x) => (x.type === 'paragraph' ? x.text : '')), ['a · b', '1 · 2']);
});

test('career display helpers', () => {
  assert.equal(currentRankIndex([]), 0);
  assert.equal(currentRankIndex([{ from_rank: 0, to_rank: 1, provisional: false, promoted_at: 'x' }, { from_rank: 1, to_rank: 3, provisional: true, promoted_at: 'y' }]), 3);
  assert.equal(formatCredits(1800), '1,800 credits');
  assert.equal(formatCredits(1234567), '1,234,567 credits');
});

test('portfolio slug parsing and url', () => {
  assert.equal(portfolioSlug('/portfolio/aB3dE5fG7hJk'), 'aB3dE5fG7hJk');
  assert.equal(portfolioSlug(null), null);
  assert.equal(portfolioSlug('/portfolio/../x'), null);
  assert.equal(portfolioUrl('http://h:8000/', 'abcd1234'), 'http://h:8000/portfolio/abcd1234');
});

test('community post validation mirrors server limits', () => {
  assert.deepEqual(validatePost('Hello', 'ok'), {});
  assert.ok(validatePost('ab', 'ok').title);
  assert.ok(validatePost('Hello', 'x').body);
  assert.ok(validatePost('x'.repeat(121), 'ok').title);
});
