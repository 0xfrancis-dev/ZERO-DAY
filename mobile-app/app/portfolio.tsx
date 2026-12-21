import React, { useState } from 'react';
import { Switch, View } from 'react-native';
import { ApiError, friendlyMessage, isUnavailable } from '../src/api/errors';
import { useAuth } from '../src/auth/AuthContext';
import { Badge, Body, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Row, Screen, StaleBanner } from '../src/components/ui';
import { useResource } from '../src/hooks/useResource';
import { certificateStatusLabel, certificateTone, formatDate } from '../src/logic/display';
import { colors, space } from '../src/theme';

export default function Portfolio() {
  const { services } = useAuth();
  const res = useResource('portfolio', () => services.portfolio());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // The switch only changes after the server confirms (no optimistic update, so the screen never claims public when it is not).
  const toggle = async (next: boolean) => {
    setBusy(true);
    setError(null);
    try {
      await services.setPortfolioVisibility(next);
      await res.reload();
    } catch (e) {
      setError(e instanceof ApiError && e.kind === 'validation' ? e.message : friendlyMessage(e));
    } finally {
      setBusy(false);
    }
  };

  const p = res.data;
  return (
    <Screen edges={[]} onRefresh={res.reload} refreshing={res.refreshing}>
      <H1>Portfolio</H1>
      {res.stale && <StaleBanner fetchedAt={res.fetchedAt} />}
      {res.loading && <LoadingView />}
      {!res.loading && res.error && isUnavailable(res.error) && (
        <EmptyView title="Not available yet" message="This server does not provide portfolios yet. Your certificates are still under the Certificates tab." />
      )}
      {!res.loading && res.error && !isUnavailable(res.error) && <ErrorView error={res.error} onRetry={res.reload} />}
      {p && (
        <>
          {p.headline ? <Body muted>{p.headline}</Body> : null}
          <Card style={{ marginTop: space.md }}>
            <H2>Public portfolio</H2>
            <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
              <Body style={{ flex: 1 }}>{p.visibility.is_public ? 'Visible to anyone with your link' : 'Private (only you)'}</Body>
              <Switch
                accessibilityLabel="Make portfolio public"
                value={p.visibility.is_public}
                disabled={busy || !!res.stale}
                onValueChange={(v) => void toggle(v)}
                trackColor={{ true: colors.cyan, false: colors.border }}
              />
            </View>
            {res.stale && <Body muted>Reconnect to change visibility.</Body>}
            {p.visibility.is_public && p.visibility.public_slug && <Row label="Public link ID" value={p.visibility.public_slug} />}
            <Body muted>Only certificates, skills, projects and achievements are shown publicly. Your email is never shown.</Body>
          </Card>
          {error && <Notice tone="bad">{error}</Notice>}

          <H2>Certificates</H2>
          {p.certificates.length === 0 && <Body muted>No certificates yet.</Body>}
          {p.certificates.map((c) => (
            <Card key={c.public_id}>
              <H2>{c.programme}</H2>
              <Badge text={certificateStatusLabel(c.status).toUpperCase()} tone={certificateTone(c.status)} />
              <Row label="ID" value={c.public_id} />
              <Row label="Issued" value={formatDate(c.issued_at)} />
            </Card>
          ))}

          <H2>Skills</H2>
          <Body muted>{p.skills.length ? p.skills.join(', ') : 'Skills appear when you earn certificates.'}</Body>

          {p.projects.length > 0 && <H2>Projects</H2>}
          {p.projects.map((pr) => (
            <Card key={pr.id}>
              <H2>{pr.title}</H2>
              {pr.summary ? <Body muted>{pr.summary}</Body> : null}
            </Card>
          ))}

          {p.achievements.length > 0 && <H2>Achievements</H2>}
          {p.achievements.map((a) => (
            <Row key={a.key} label={a.title} value={formatDate(a.earned_at)} />
          ))}
        </>
      )}
    </Screen>
  );
}
