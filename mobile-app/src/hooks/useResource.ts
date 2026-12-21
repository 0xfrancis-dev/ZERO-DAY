import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError } from '../api/errors';
import { dataCache } from '../storage/native';

export interface ResourceState<T> {
  data: T | null;
  loading: boolean;
  refreshing: boolean;
  error: ApiError | Error | null;
  /** Set when `data` came from the on-device cache because the server was unreachable. */
  stale: boolean;
  /** ISO time the shown data was fetched from the server. */
  fetchedAt: string | null;
  reload: () => Promise<void>;
}

/**
 * Loads server data. On success the cache is replaced. On network failure the last cached copy (if any)
 * is shown and flagged `stale`; other errors (401, 422, 5xx) are surfaced and never masked by the cache.
 */
export function useResource<T>(cacheKey: string | null, fetcher: () => Promise<T>): ResourceState<T> {
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState<ApiError | Error | null>(null);
  const [stale, setStale] = useState(false);
  const [fetchedAt, setFetchedAt] = useState<string | null>(null);
  const fetcherRef = useRef(fetcher);
  fetcherRef.current = fetcher;
  const alive = useRef(true);
  const loadId = useRef(0);

  const load = useCallback(
    async (isRefresh: boolean) => {
      const id = ++loadId.current;
      const current = () => alive.current && id === loadId.current;
      if (isRefresh) setRefreshing(true);
      else setLoading(true);
      try {
        const fresh = await fetcherRef.current();
        if (!current()) return;
        setData(fresh);
        setError(null);
        setStale(false);
        const now = new Date();
        setFetchedAt(now.toISOString());
        if (cacheKey) void dataCache.write(cacheKey, fresh, now);
      } catch (e) {
        if (!current()) return;
        const err = e instanceof Error ? e : new Error('Request failed');
        if (cacheKey && e instanceof ApiError && e.isOffline) {
          const cached = await dataCache.read<T>(cacheKey);
          if (cached && current()) {
            setData(cached.data);
            setStale(true);
            setFetchedAt(cached.fetchedAt);
            setError(null);
            return;
          }
        }
        setError(err);
      } finally {
        if (current()) {
          setLoading(false);
          setRefreshing(false);
        }
      }
    },
    [cacheKey],
  );

  useEffect(() => {
    alive.current = true;
    setData(null);
    setError(null);
    setStale(false);
    void load(false);
    return () => {
      alive.current = false;
    };
  }, [load]);

  const reload = useCallback(() => load(true), [load]);

  return { data, loading, refreshing, error, stale, fetchedAt, reload };
}
