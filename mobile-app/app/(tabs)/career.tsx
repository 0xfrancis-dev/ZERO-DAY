import React, { useState } from 'react';
import { Alert, Text } from 'react-native';
import { ApiError, friendlyMessage } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Row, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { summaryRows } from '../../src/logic/display';
import { colors, font, space } from '../../src/theme';

export default function Career() {
  const { services } = useAuth();
  const career = useResource('career', () => services.career());
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<{ tone: 'info' | 'bad'; text: string } | null>(null);
  const rows = summaryRows(career.data?.summary);

  const askPromotion = async () => {
    setBusy(true);
    setMessage(null);
    try {
      const r = await services.promote();
      setMessage({ tone: 'info', text: r.message });
      await career.reload();
    } catch (e) {
      // 422 carries the server's reason (for example, requirements not met).
      setMessage({ tone: 'bad', text: e instanceof ApiError && e.kind === 'validation' ? e.message : friendlyMessage(e) });
    } finally {
      setBusy(false);
    }
  };

  const confirm = () =>
    Alert.alert('Request promotion review?', 'The server checks your certificates, missions and decisions and decides. Nothing changes unless you qualify.', [
      { text: 'Cancel', style: 'cancel' },
      { text: 'Request review', onPress: () => void askPromotion() },
    ]);

  return (
    <Screen onRefresh={career.reload} refreshing={career.refreshing}>
      <H1>Career</H1>
      {career.stale && <StaleBanner fetchedAt={career.fetchedAt} />}
      {career.loading && <LoadingView label="Loading career…" />}
      {!career.loading && career.error && <ErrorView error={career.error} onRetry={career.reload} />}
      {career.data && (
        <>
          {rows.length > 0 && (
            <Card>
              <H2>Summary</H2>
              {rows.map((r) => (
                <Row key={r.key} label={r.key} value={r.value} />
              ))}
            </Card>
          )}
          {career.data.career ? (
            <Card>
              <H2>Career record</H2>
              <Text selectable style={{ color: colors.text, fontFamily: font.mono, fontSize: font.size.sm, lineHeight: 20 }}>
                {career.data.career}
              </Text>
            </Card>
          ) : (
            rows.length === 0 && <EmptyView title="No career record yet" message="Complete missions in the game to build your NEXUS Security career." />
          )}
          {message && <Notice tone={message.tone}>{message.text}</Notice>}
          <Body muted>Promotions combine Academy certificates, assessments, mission performance and decisions. Only the server awards ranks and salary.</Body>
          <Text style={{ height: space.md }} />
          <Button title="Request promotion review" onPress={confirm} loading={busy} />
        </>
      )}
    </Screen>
  );
}
