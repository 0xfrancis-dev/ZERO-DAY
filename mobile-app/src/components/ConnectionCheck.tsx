import React, { useState } from 'react';
import { API_BASE_URL } from '../config/env';
import { checkConnection, type ConnectionResult } from '../logic/connection';
import { Body, Button, Notice } from './ui';

/** Test-friendly diagnostic: shows the configured server and whether the phone can reach it. */
export function ConnectionCheck() {
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<ConnectionResult | null>(null);

  const run = async () => {
    setBusy(true);
    setResult(null);
    setResult(await checkConnection(API_BASE_URL));
    setBusy(false);
  };

  return (
    <>
      <Body muted>Server: {API_BASE_URL || 'not set'}</Body>
      <Button title="Test server connection" variant="secondary" onPress={run} loading={busy} />
      {result && (
        <Notice tone={result.state === 'reachable' ? 'info' : 'bad'}>
          {result.detail} ({result.ms} ms)
        </Notice>
      )}
    </>
  );
}
