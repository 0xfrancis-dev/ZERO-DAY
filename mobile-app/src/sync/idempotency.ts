/** Idempotency-Key: lowercase UUID v4 (see PROPOSED-CONTRACT-ADDITIONS.md section 5). One key per user action, reused on every retry of it. */
export const IDEMPOTENCY_KEY_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;

interface CryptoLike {
  randomUUID?: () => string;
  getRandomValues?: (a: Uint8Array) => Uint8Array;
}

export function newIdempotencyKey(cryptoObj: CryptoLike | undefined = (globalThis as { crypto?: CryptoLike }).crypto, rand: () => number = Math.random): string {
  if (cryptoObj?.randomUUID) {
    const k = cryptoObj.randomUUID().toLowerCase();
    if (IDEMPOTENCY_KEY_PATTERN.test(k)) return k;
  }
  const b = new Uint8Array(16);
  if (cryptoObj?.getRandomValues) cryptoObj.getRandomValues(b);
  else for (let i = 0; i < 16; i++) b[i] = Math.floor(rand() * 256);
  b[6] = ((b[6] ?? 0) & 0x0f) | 0x40;
  b[8] = ((b[8] ?? 0) & 0x3f) | 0x80;
  const h = Array.from(b, (x) => x.toString(16).padStart(2, '0'));
  return `${h.slice(0, 4).join('')}-${h.slice(4, 6).join('')}-${h.slice(6, 8).join('')}-${h.slice(8, 10).join('')}-${h.slice(10).join('')}`;
}
