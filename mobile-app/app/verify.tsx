import React, { useState } from 'react';
import { ApiError, friendlyMessage } from '../src/api/errors';
import type { VerifyResponse } from '../src/api/types';
import { useAuth } from '../src/auth/AuthContext';
import { Badge, Body, Button, Card, Field, H1, H2, Notice, Row, Screen } from '../src/components/ui';
import { certificateTone, formatDate, titleCase } from '../src/logic/display';
import { normalizePublicId } from '../src/logic/validation';
import { space } from '../src/theme';

/** Public verification: asks the server; the app never decides validity itself. */
export default function Verify() {
  const { services } = useAuth();
  const [input, setInput] = useState('');
  const [result, setResult] = useState<VerifyResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const check = async () => {
    const id = normalizePublicId(input);
    setResult(null);
    setError(null);
    if (!id) {
      setError('Enter a certificate ID or paste its verification link.');
      return;
    }
    setBusy(true);
    try {
      setResult(await services.verify(id));
    } catch (e) {
      if (e instanceof ApiError && e.kind === 'not_found') {
        setResult({ status: 'unknown', valid: false, disclaimer: '' });
      } else {
        setError(friendlyMessage(e));
      }
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={[]}>
      <H1>Verify a certificate</H1>
      <Body muted>Enter a certificate ID or paste its verification link. The ZERO//DAY server confirms whether it is genuine.</Body>
      <Card style={{ marginTop: space.lg }}>
        <Field label="Certificate ID or link" value={input} onChangeText={setInput} autoCapitalize="none" autoCorrect={false} onSubmitEditing={check} />
        <Button title="Verify" onPress={check} loading={busy} />
      </Card>
      {error && <Notice tone="bad">{error}</Notice>}
      {result && (
        <Card>
          <H2>
            {result.status === 'unknown' ? 'Not found' : titleCase(result.status)}
          </H2>
          <Badge text={result.valid ? 'VALID' : result.status === 'unknown' ? 'UNKNOWN' : result.status.toUpperCase()} tone={result.valid ? 'good' : certificateTone(result.status)} />
          {result.certificate && (
            <>
              <Row label="Holder" value={result.certificate.holder} />
              <Row label="Programme" value={result.certificate.programme} />
              <Row label="Issued" value={formatDate(result.certificate.issued_at)} />
              <Row label="Issuer" value={result.certificate.issuer} />
              <Row label="Version" value={String(result.certificate.version)} />
            </>
          )}
          {result.status === 'unknown' && <Body muted>No certificate matches that ID.</Body>}
          {result.disclaimer ? <Body muted style={{ marginTop: space.md }}>{result.disclaimer}</Body> : null}
        </Card>
      )}
    </Screen>
  );
}
