import React from 'react';
import { useSync } from '../sync/SyncProvider';
import { Button, Notice } from './ui';

/** Honest offline status: pending items are labelled and never merged into server progress numbers. */
export function PendingSync() {
  const { pending, notice, syncNow, retryAttention } = useSync();
  const waiting = pending.filter((p) => p.status === 'pending').length;
  const stuck = pending.filter((p) => p.status === 'needs_attention').length;
  if (!waiting && !stuck && !notice) return null;
  return (
    <>
      {notice && <Notice tone="bad">{notice}</Notice>}
      {waiting > 0 && (
        <>
          <Notice>
            {waiting} lesson completion{waiting > 1 ? 's' : ''} saved on this device, waiting to sync. Progress below is the server's last known value.
          </Notice>
          <Button title="Sync now" variant="secondary" onPress={() => void syncNow()} />
        </>
      )}
      {stuck > 0 && (
        <>
          <Notice tone="bad">{stuck} change{stuck > 1 ? 's' : ''} could not sync after many tries.</Notice>
          <Button title="Retry" variant="secondary" onPress={() => void retryAttention()} />
        </>
      )}
    </>
  );
}
