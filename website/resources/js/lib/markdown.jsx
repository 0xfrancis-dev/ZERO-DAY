import { Fragment } from 'react';

/**
 * A small, safe Markdown renderer for lesson bodies. It builds React elements only, so text is always escaped:
 * raw HTML, scripts and links in lesson content are never interpreted. Supported: ##/### headings, paragraphs,
 * bullet and numbered lists, tables, fenced code blocks, **bold** and `code`.
 */
function inline(text, keyPrefix) {
    const parts = [];
    const re = /(\*\*[^*]+\*\*|`[^`]+`)/g;
    let last = 0;
    let m;
    let i = 0;
    while ((m = re.exec(text)) !== null) {
        if (m.index > last) parts.push(text.slice(last, m.index));
        const tok = m[0];
        if (tok.startsWith('**')) parts.push(<strong key={`${keyPrefix}-${i++}`} className="font-semibold text-text">{tok.slice(2, -2)}</strong>);
        else parts.push(<code key={`${keyPrefix}-${i++}`} className="rounded bg-panel-2 px-1 py-0.5 font-mono text-[0.85em] text-cyan">{tok.slice(1, -1)}</code>);
        last = m.index + tok.length;
    }
    if (last < text.length) parts.push(text.slice(last));
    return parts.map((p, idx) => <Fragment key={`${keyPrefix}-f${idx}`}>{p}</Fragment>);
}

const splitRow = (line) => line.trim().replace(/^\|/, '').replace(/\|$/, '').split('|').map((c) => c.trim());

export function renderMarkdown(source) {
    const lines = (source ?? '').replace(/\r\n/g, '\n').split('\n');
    const out = [];
    let i = 0;
    let k = 0;
    while (i < lines.length) {
        const line = lines[i];
        if (line.trim() === '') { i++; continue; }

        if (line.startsWith('```')) {
            const code = [];
            i++;
            while (i < lines.length && !lines[i].startsWith('```')) code.push(lines[i++]);
            i++;
            out.push(<pre key={k++} className="my-4 overflow-x-auto rounded-md border border-line bg-ink p-3 font-mono text-sm leading-relaxed"><code>{code.join('\n')}</code></pre>);
            continue;
        }
        const h = /^(#{2,3})\s+(.*)$/.exec(line);
        if (h) {
            const Tag = h[1].length === 2 ? 'h2' : 'h3';
            out.push(<Tag key={k++} className={h[1].length === 2 ? 'mb-2 mt-7 text-xl font-semibold' : 'mb-2 mt-5 text-lg font-semibold'}>{inline(h[2], `h${k}`)}</Tag>);
            i++;
            continue;
        }
        if (line.trim().startsWith('|') && lines[i + 1] && /^\s*\|?\s*:?-{2,}/.test(lines[i + 1])) {
            const head = splitRow(line);
            i += 2;
            const rows = [];
            while (i < lines.length && lines[i].trim().startsWith('|')) rows.push(splitRow(lines[i++]));
            out.push(
                <div key={k++} className="my-4 overflow-x-auto">
                    <table className="w-full border-collapse text-sm">
                        <thead><tr>{head.map((c, ci) => <th key={ci} className="border-b border-line px-3 py-2 text-left font-semibold">{inline(c, `th${k}-${ci}`)}</th>)}</tr></thead>
                        <tbody>{rows.map((r, ri) => <tr key={ri}>{r.map((c, ci) => <td key={ci} className="border-b border-line/60 px-3 py-2 align-top">{inline(c, `td${k}-${ri}-${ci}`)}</td>)}</tr>)}</tbody>
                    </table>
                </div>,
            );
            continue;
        }
        if (/^\s*[-*]\s+/.test(line) || /^\s*\d+\.\s+/.test(line)) {
            const ordered = /^\s*\d+\.\s+/.test(line);
            const items = [];
            while (i < lines.length && (ordered ? /^\s*\d+\.\s+/.test(lines[i]) : /^\s*[-*]\s+/.test(lines[i]))) {
                items.push(lines[i].replace(ordered ? /^\s*\d+\.\s+/ : /^\s*[-*]\s+/, ''));
                i++;
            }
            const Tag = ordered ? 'ol' : 'ul';
            out.push(<Tag key={k++} className={`my-3 space-y-1.5 pl-6 ${ordered ? 'list-decimal' : 'list-disc'}`}>{items.map((t, ii) => <li key={ii}>{inline(t, `li${k}-${ii}`)}</li>)}</Tag>);
            continue;
        }
        const para = [];
        while (i < lines.length && lines[i].trim() !== '' && !lines[i].startsWith('```') && !/^#{2,3}\s/.test(lines[i]) && !/^\s*[-*]\s+/.test(lines[i]) && !/^\s*\d+\.\s+/.test(lines[i]) && !lines[i].trim().startsWith('|')) para.push(lines[i++]);
        if (para.length === 0) { para.push(lines[i++]); }
        out.push(<p key={k++} className="my-3 leading-relaxed">{inline(para.join(' '), `p${k}`)}</p>);
    }
    return out;
}
