import React, { useState } from 'react';
import { Alert, Text, View } from 'react-native';
import { ApiError, friendlyMessage } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { Badge, Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Row, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { currentRankIndex, formatCredits } from '../../src/logic/career';
import { formatDate, summaryRows } from '../../src/logic/display';
import { colors, font, space } from '../../src/theme';

export default function Career() {
  const { services } = useAuth();
  const career = useResource('career', () => services.career());
  const missions = useResource('missions', () => services.missions());
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<{ tone: 'info' | 'bad'; text: string } | null>(null);
  const data = career.data;
  const rows = summaryRows(data?.summary);
  const rank = data ? currentRankIndex(data.history) : 0;
  const unavailable = career.error instanceof ApiError && career.error.status === 503;

  const askPromotion = async () => {
    setBusy(true);
    setMessage(null);
    try {
      const r = await services.promote();
      setMessage({ tone: 'info', text: r.message });
      await career.reload();
    } catch (e) {
      // 422 carries the server's reason (for example, requirements not met); 503 means the game service is down.
      setMessage({ tone: 'bad', text: e instanceof ApiError && (e.kind === 'validation' || e.status === 503) ? e.message : friendlyMessage(e) });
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
    <Screen
      onRefresh={async () => {
        await Promise.all([career.reload(), missions.reload()]);
      }}
      refreshing={career.refreshing}
    >
      <H1>Career</H1>
      {career.stale && <StaleBanner fetchedAt={career.fetchedAt} />}
      {career.loading && <LoadingView label="Loading career…" />}
      {unavailable && <Notice>The game service is unavailable right now. Missions are still shown below. Try again shortly.</Notice>}
      {!career.loading && career.error && !unavailable && <ErrorView error={career.error} onRetry={career.reload} />}

      {data && (
        <>
          {rows.length > 0 && (
            <Card>
              <H2>Summary</H2>
              {rows.map((r) => (
                <Row key={r.key} label={r.key} value={r.value} />
              ))}
            </Card>
          )}
          {data.career ? (
            <Card>
              <H2>Career record</H2>
              <Text selectable style={{ color: colors.text, fontFamily: font.mono, fontSize: font.size.sm, lineHeight: 20 }}>
                {data.career}
              </Text>
            </Card>
          ) : (
            rows.length === 0 && <EmptyView title="No career record yet" message="Complete missions in the game to build your NEXUS Security career." />
          )}

          <H2>Career ladder</H2>
          {data.ladder.map((r) => (
            <Card key={r.key} style={r.index === rank ? { borderColor: colors.cyan } : undefined}>
              <View style={{ flexDirection: 'row', gap: space.sm, marginBottom: space.sm }}>
                {r.index === rank && <Badge text="CURRENT" tone="accent" />}
                {r.index < rank && <Badge text="REACHED" tone="good" />}
              </View>
              <H2>{r.title}</H2>
              <Row label="Monthly salary" value={formatCredits(r.monthly_salary)} />
              {r.requirements.map((q) => (
                <Body key={q.key} muted>
                  • {q.description}
                </Body>
              ))}
            </Card>
          ))}

          {data.history.length > 0 && <H2>Promotion history</H2>}
          {data.history.map((h, i) => (
            <Row
              key={i}
              label={`${data.ladder.find((r) => r.index === h.to_rank)?.title ?? `Rank ${h.to_rank}`}${h.provisional ? ' (provisional)' : ''}`}
              value={formatDate(h.promoted_at)}
            />
          ))}

          {message && <Notice tone={message.tone}>{message.text}</Notice>}
          <Body muted>Promotions combine Academy certificates, assessments, mission performance and decisions. Only the server awards ranks and salary. Salaries are fictional NEXUS credits.</Body>
          <View style={{ height: space.md }} />
          <Button title="Request promotion review" onPress={confirm} loading={busy} />
        </>
      )}

      <H2>Missions</H2>
      {missions.loading && <LoadingView label="Loading missions…" />}
      {!missions.loading && missions.error && <ErrorView error={missions.error} onRetry={missions.reload} />}
      {missions.data?.missions.map((m) => (
        <Card key={m.mission_id}>
          <View style={{ flexDirection: 'row', gap: space.sm, marginBottom: space.sm }}>
            <Badge text={m.mission_id} />
            <Badge text={m.passed ? 'PASSED' : m.attempts > 0 ? 'ATTEMPTED' : 'NOT STARTED'} tone={m.passed ? 'good' : m.attempts > 0 ? 'warn' : 'neutral'} />
          </View>
          <H2>{m.title}</H2>
          <Row label="Best score" value={m.attempts > 0 ? String(m.best_score) : '—'} />
          <Row label="Attempts" value={String(m.attempts)} />
        </Card>
      ))}
      <Body muted>Missions are played in the ZERO//DAY game. Results are recorded by the server.</Body>
    </Screen>
  );
}
