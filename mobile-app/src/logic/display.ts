/** Presentation helpers. They format server data; they never compute ranks, scores or awards. */

export function titleCase(s: string): string {
  return s.replace(/[-_]/g, ' ').replace(/\b\w/g, (c) => c.toUpperCase());
}

export function formatDate(iso: string): string {
  const d = new Date(iso.length === 10 ? `${iso}T00:00:00Z` : iso);
  if (Number.isNaN(d.getTime())) return iso;
  return d.toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric', timeZone: 'UTC' });
}

export interface KeyValue {
  key: string;
  value: string;
}

/**
 * The game engine's `summary` shape is not in the shared contract, so it is rendered generically:
 * top-level primitive fields become label/value rows. Nested values and the checksummed profile are not shown.
 */
export function summaryRows(summary: unknown): KeyValue[] {
  if (summary === null || typeof summary !== 'object' || Array.isArray(summary)) return [];
  const rows: KeyValue[] = [];
  for (const [k, v] of Object.entries(summary as Record<string, unknown>)) {
    if (typeof v === 'string' || typeof v === 'number' || typeof v === 'boolean') {
      rows.push({ key: titleCase(k.replace(/([a-z])([A-Z])/g, '$1 $2')), value: String(v) });
    }
  }
  return rows;
}

export function certificateTone(status: string): 'good' | 'warn' | 'bad' | 'neutral' {
  if (status === 'active' || status === 'valid') return 'good';
  if (status === 'superseded') return 'warn';
  if (status === 'revoked' || status === 'tampered') return 'bad';
  return 'neutral';
}

export function certificateStatusLabel(status: string): string {
  if (status === 'active') return 'Valid';
  return titleCase(status);
}
