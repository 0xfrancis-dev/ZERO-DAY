import type { LessonBlock } from '../api/types';

/**
 * Converts lesson Markdown into a small set of native display blocks.
 * Safe by construction: output is plain text only. Raw HTML, images and link targets are never rendered or followed,
 * and nothing in a lesson is executed.
 */

const FENCE = /^\s*(```|~~~)\s*([\w+-]*)\s*$/;

/** Removes inline Markdown/HTML markers, keeping readable text. */
export function stripInline(text: string): string {
  return text
    .replace(/!\[([^\]]*)\]\((?:[^()]|\([^()]*\))*\)/g, '$1')
    .replace(/\[([^\]]+)\]\((?:[^()]|\([^()]*\))*\)/g, '$1')
    .replace(/<[^>]*>/g, '')
    .replace(/(\*\*|__)(.+?)\1/g, '$2')
    .replace(/(\*|_)(.+?)\1/g, '$2')
    .replace(/`([^`]+)`/g, '$1')
    .replace(/\s+/g, ' ')
    .trim();
}

export function parseMarkdown(src: string): LessonBlock[] {
  const lines = (src ?? '').replace(/\r\n?/g, '\n').split('\n');
  const out: LessonBlock[] = [];
  let para: string[] = [];
  let list: { items: string[]; ordered: boolean } | null = null;
  let quote: string[] = [];

  const flushPara = () => {
    if (para.length) {
      const text = stripInline(para.join(' '));
      if (text) out.push({ type: 'paragraph', text });
      para = [];
    }
  };
  const flushList = () => {
    if (list && list.items.length) out.push({ type: 'list', items: list.items, ordered: list.ordered });
    list = null;
  };
  const flushQuote = () => {
    if (quote.length) {
      const text = stripInline(quote.join(' '));
      if (text) out.push({ type: 'callout', text });
      quote = [];
    }
  };
  const flushAll = () => {
    flushPara();
    flushList();
    flushQuote();
  };

  for (let i = 0; i < lines.length; i++) {
    const line = lines[i] ?? '';
    const fence = FENCE.exec(line);
    if (fence) {
      flushAll();
      const marker = fence[1]!;
      const code: string[] = [];
      i++;
      while (i < lines.length && !(lines[i] ?? '').trim().startsWith(marker)) {
        code.push(lines[i] ?? '');
        i++;
      }
      out.push({ type: 'code', language: fence[2] || undefined, text: code.join('\n') });
      continue;
    }
    if (line.trim() === '') {
      flushAll();
      continue;
    }
    const heading = /^\s{0,3}#{1,6}\s+(.*?)\s*#*\s*$/.exec(line);
    if (heading) {
      flushAll();
      const text = stripInline(heading[1] ?? '');
      if (text) out.push({ type: 'heading', text });
      continue;
    }
    if (/^\s{0,3}([-*_])(\s*\1){2,}\s*$/.test(line)) {
      flushAll(); // horizontal rule
      continue;
    }
    const q = /^\s{0,3}>\s?(.*)$/.exec(line);
    if (q) {
      flushPara();
      flushList();
      quote.push(q[1] ?? '');
      continue;
    }
    const li = /^\s*([-*+]|\d+[.)])\s+(.*)$/.exec(line);
    if (li) {
      flushPara();
      flushQuote();
      const ordered = /\d/.test(li[1]!);
      if (list && list.ordered !== ordered) flushList();
      if (!list) list = { items: [], ordered };
      list.items.push(stripInline(li[2] ?? ''));
      continue;
    }
    // Table rows: show their cells as plain text rather than dropping the content.
    if (/^\s*\|.*\|\s*$/.test(line)) {
      if (/^\s*\|?[\s:|-]+\|?\s*$/.test(line)) continue; // separator row
      flushPara();
      flushList();
      flushQuote();
      const cells = line.split('|').map((c) => stripInline(c)).filter(Boolean);
      if (cells.length) out.push({ type: 'paragraph', text: cells.join(' · ') });
      continue;
    }
    // Continuation of a list item (indented) or a normal paragraph line.
    if (list && /^\s{2,}\S/.test(line)) {
      const last = list.items.length - 1;
      list.items[last] = `${list.items[last] ?? ''} ${stripInline(line)}`.trim();
      continue;
    }
    flushList();
    flushQuote();
    para.push(line.trim());
  }
  flushAll();
  return out;
}
