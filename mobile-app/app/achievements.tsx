import React from 'react';
import { useAuth } from '../src/auth/AuthContext';
import { Badge, Body, Card, EmptyView, ErrorView, H1, H2, LoadingView, Screen, StaleBanner } from '../src/components/ui';
import { useResource } from '../src/hooks/useResource';
import { formatDate } from '../src/logic/display';

export default function Achievements() {
  const { services } = useAuth();
  const res = useResource('achievements', () => services.achievements());
  const list = res.data?.achievements ?? [];
  const earned = list.filter((a) => a.awarded_at);
  const locked = list.filter((a) => !a.awarded_at);
  return (
    <Screen edges={[]} onRefresh={res.reload} refreshing={res.refreshing}>
      <H1>Achievements</H1>
      {res.stale && <StaleBanner fetchedAt={res.fetchedAt} />}
      {res.loading && <LoadingView />}
      {!res.loading && res.error && <ErrorView error={res.error} onRetry={res.reload} />}
      {res.data && list.length === 0 && <EmptyView title="No achievements yet" message="Pass assessments and complete missions. The server awards achievements." />}
      {earned.map((a) => (
        <Card key={a.key}>
          <H2>{a.title}</H2>
          <Badge text={`EARNED ${formatDate(a.awarded_at!).toUpperCase()}`} tone="good" />
          <Body muted>{a.description}</Body>
        </Card>
      ))}
      {locked.length > 0 && <H2>Locked</H2>}
      {locked.map((a) => (
        <Card key={a.key} style={{ opacity: 0.7 }}>
          <H2>{a.title}</H2>
          <Badge text="LOCKED" />
          <Body muted>{a.description}</Body>
        </Card>
      ))}
    </Screen>
  );
}
