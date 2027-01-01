import type { PromotionEntry } from '../api/types';

/** Display only: the rank the server last recorded (the highest `to_rank` in the history; 0 = starting rank). */
export function currentRankIndex(history: PromotionEntry[]): number {
  return history.reduce((max, h) => (h.to_rank > max ? h.to_rank : max), 0);
}

/** Fictional NEXUS credits, grouped for reading. */
export function formatCredits(amount: number): string {
  const n = Math.round(Number.isFinite(amount) ? amount : 0);
  return `${String(n).replace(/\B(?=(\d{3})+(?!\d))/g, ',')} credits`;
}
