/**
 * Read-through cache for server data, used ONLY to show last-known data while offline.
 * Cached values are never an authority: every screen refreshes from Laravel and replaces the cache.
 */
export interface KeyValueStore {
  getItem(key: string): Promise<string | null>;
  setItem(key: string, value: string): Promise<void>;
  removeItem(key: string): Promise<void>;
  getAllKeys(): Promise<readonly string[]>;
}

export interface CacheEntry<T> {
  data: T;
  /** ISO-8601 UTC time the data was fetched from the server. */
  fetchedAt: string;
}

const PREFIX = 'zd.cache.v1.';

export class DataCache {
  constructor(private readonly store: KeyValueStore) {}

  async read<T>(key: string): Promise<CacheEntry<T> | null> {
    try {
      const raw = await this.store.getItem(PREFIX + key);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as CacheEntry<T>;
      if (!parsed || typeof parsed.fetchedAt !== 'string') return null;
      return parsed;
    } catch {
      return null;
    }
  }

  async write<T>(key: string, data: T, now: Date = new Date()): Promise<void> {
    try {
      const entry: CacheEntry<T> = { data, fetchedAt: now.toISOString() };
      await this.store.setItem(PREFIX + key, JSON.stringify(entry));
    } catch {
      /* cache is best-effort */
    }
  }

  /** Remove everything this app cached (called on sign-out so one account's data never shows for another). */
  async clearAll(): Promise<void> {
    try {
      const keys = (await this.store.getAllKeys()).filter((k) => k.startsWith(PREFIX));
      await Promise.all(keys.map((k) => this.store.removeItem(k)));
    } catch {
      /* best-effort */
    }
  }
}
