import React, { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { AppState } from 'react-native';
import type { CompleteLessonResponse } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { kvStore } from '../storage/native';
import { newIdempotencyKey } from './idempotency';
import { SyncQueue, type ProcessResult, type QueueItem } from './queue';

export type CompleteOutcome =
  | { status: 'synced'; response: CompleteLessonResponse }
  | { status: 'queued' }
  | { status: 'rejected'; reason: string };

interface SyncValue {
  pending: QueueItem[];
  /** Increments whenever the server accepted queued work, so screens can refetch authoritative progress. */
  syncVersion: number;
  notice: string | null;
  completeLesson: (courseKey: string, lessonKey: string) => Promise<CompleteOutcome>;
  syncNow: () => Promise<void>;
  retryAttention: () => Promise<void>;
  isPending: (courseKey: string, lessonKey: string) => boolean;
}

const SyncContext = createContext<SyncValue | null>(null);

export function SyncProvider({ children }: { children: React.ReactNode }) {
  const { user, status, services } = useAuth();
  const email = user?.email ?? null;
  const [pending, setPending] = useState<QueueItem[]>([]);
  const [syncVersion, setSyncVersion] = useState(0);
  const [notice, setNotice] = useState<string | null>(null);
  const running = useRef<Promise<ProcessResult | null> | null>(null);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const queue = useMemo(() => (email ? new SyncQueue(kvStore, email, newIdempotencyKey) : null), [email]);

  const run = useCallback(async (): Promise<ProcessResult | null> => {
    if (!queue || status !== 'signedIn') return null;
    while (running.current) {
      await running.current.catch(() => null);
    }
    const job = (async () => {
      const result = await queue.process((item) => services.completeLesson(item.courseKey, item.lessonKey, item.idempotencyKey));
      setPending(await queue.list());
      if (result.synced.length > 0) setSyncVersion((v) => v + 1);
      if (result.dropped.length > 0) setNotice(`Some offline changes could not be saved: ${result.dropped[0]!.reason}`);
      else if (result.paused) setNotice('Sign in again to finish syncing your offline changes.');
      else if (result.synced.length > 0) setNotice(null);
      if (timer.current) clearTimeout(timer.current);
      if (result.nextAttemptAt !== null && !result.paused) {
        timer.current = setTimeout(() => void run(), Math.max(1000, result.nextAttemptAt - Date.now()));
      }
      return result;
    })();
    running.current = job;
    try {
      return await job;
    } finally {
      if (running.current === job) running.current = null;
    }
  }, [queue, status, services]);

  // Load the saved queue, then try to send it.
  useEffect(() => {
    let alive = true;
    if (!queue) {
      setPending([]);
      return;
    }
    void queue.list().then((l) => alive && setPending(l));
    void run();
    return () => {
      alive = false;
      if (timer.current) clearTimeout(timer.current);
    };
  }, [queue, run]);

  // Retry when the app returns to the foreground.
  useEffect(() => {
    const sub = AppState.addEventListener('change', (s) => {
      if (s === 'active') void run();
    });
    return () => sub.remove();
  }, [run]);

  const completeLesson = useCallback(
    async (courseKey: string, lessonKey: string): Promise<CompleteOutcome> => {
      if (!queue) return { status: 'rejected', reason: 'Sign in to record progress.' };
      const item = await queue.enqueue(courseKey, lessonKey);
      setPending(await queue.list());
      const result = await run();
      const synced = result?.synced.find((s) => s.item.idempotencyKey === item.idempotencyKey);
      if (synced) return { status: 'synced', response: synced.response };
      const dropped = result?.dropped.find((d) => d.item.idempotencyKey === item.idempotencyKey);
      if (dropped) return { status: 'rejected', reason: dropped.reason };
      return { status: 'queued' };
    },
    [queue, run],
  );

  const value = useMemo<SyncValue>(
    () => ({
      pending,
      syncVersion,
      notice,
      completeLesson,
      syncNow: async () => {
        await run();
      },
      retryAttention: async () => {
        await queue?.retryAttention();
        await run();
      },
      isPending: (c, l) => pending.some((i) => i.courseKey === c && i.lessonKey === l),
    }),
    [pending, syncVersion, notice, completeLesson, run, queue],
  );

  return <SyncContext.Provider value={value}>{children}</SyncContext.Provider>;
}

export function useSync(): SyncValue {
  const ctx = useContext(SyncContext);
  if (!ctx) throw new Error('useSync must be used inside SyncProvider');
  return ctx;
}
