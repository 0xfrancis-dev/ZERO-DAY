import React, { useState } from 'react';
import { Share, Switch, View } from 'react-native';
import { ApiError, friendlyMessage } from '../src/api/errors';
import { useAuth } from '../src/auth/AuthContext';
import { Badge, Body, Button, Card, ErrorView, H1, H2, LoadingView, Notice, Row, Screen } from '../src/components/ui';
import { API_BASE_URL } from '../src/config/env';
import { useResource } from '../src/hooks/useResource';
import { formatDate } from '../src/logic/display';
import { portfolioSlug, portfolioUrl } from '../src/logic/portfolio';
import { colors, space } from '../src/theme';

export default function Portfolio() {
  const { user, services, refreshMe, offlineSession } = useAuth();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const isPublic = user?.profile?.portfolio_visibility === 'public';
  const slug = portfolioSlug(user?.profile?.portfolio_path);
  const preview = useResource(slug ? `portfolio:${slug}` : null, () => (slug ? services.publicPortfolio(slug) : Promise.reject(new Error('no slug'))));

  // The switch only changes after the server confirms (no optimistic update).
  const toggle = async (next: boolean) => {
    setBusy(true);
    setError(null);
    try {
      await services.updateProfile({ portfolio_visibility: next ? 'public' : 'private' });
      await refreshMe();
      if (next) await preview.reload();
    } catch (e) {
      setError(e instanceof ApiError && e.kind === 'validation' ? e.message : friendlyMessage(e));
    } finally {
      setBusy(false);
    }
  };

  const p = preview.data?.portfolio;
  const previewMissing = preview.error instanceof ApiError && preview.error.kind === 'not_found';

  return (
    <Screen edges={[]} onRefresh={async () => { await refreshMe().catch(() => undefined); await preview.reload(); }} refreshing={preview.refreshing}>
      <H1>Portfolio</H1>
      <Card>
        <H2>Public portfolio</H2>
        <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
          <Body style={{ flex: 1 }}>{isPublic ? 'Visible to anyone with your link' : 'Private (only you)'}</Body>
          <Switch
            accessibilityLabel="Make portfolio public"
            value={isPublic}
            disabled={busy || offlineSession}
            onValueChange={(v) => void toggle(v)}
            trackColor={{ true: colors.cyan, false: colors.border }}
          />
        </View>
        {offlineSession && <Body muted>Reconnect to change visibility.</Body>}
        {isPublic && user?.email_verified === false && (
          <Notice>Your portfolio is not visible to others until you verify your email address (Profile tab).</Notice>
        )}
        {isPublic && slug && (
          <>
            <Row label="Link" value={portfolioUrl(API_BASE_URL, slug)} />
            <Button title="Share link" variant="secondary" onPress={() => void Share.share({ message: `My ZERO//DAY portfolio: ${portfolioUrl(API_BASE_URL, slug)}` })} />
          </>
        )}
        <Body muted>Only your name, bio, country, certificates and achievements are shown publicly. Your email is never shown.</Body>
      </Card>
      {error && <Notice tone="bad">{error}</Notice>}

      {isPublic && slug && preview.loading && <LoadingView label="Loading preview…" />}
      {isPublic && previewMissing && <Body muted>The public page is not available yet. Verify your email and try again.</Body>}
      {isPublic && preview.error && !previewMissing && <ErrorView error={preview.error} onRetry={preview.reload} />}
      {isPublic && p && (
        <>
          <H2>What others see</H2>
          <Card>
            <H2>{p.name}</H2>
            {p.bio ? <Body muted>{p.bio}</Body> : null}
            {p.country_code ? <Row label="Country" value={p.country_code} /> : null}
          </Card>
          <H2>Certificates</H2>
          {p.certificates.length === 0 && <Body muted>No certificates yet.</Body>}
          {p.certificates.map((c) => (
            <Card key={c.id}>
              <H2>{c.programme}</H2>
              <Badge text="VALID" tone="good" />
              <Row label="ID" value={c.id} />
              <Row label="Issued" value={formatDate(c.issued_at)} />
            </Card>
          ))}
          {p.achievements.length > 0 && <H2>Achievements</H2>}
          {p.achievements.map((a) => (
            <Row key={a.key} label={a.title} value={formatDate(a.awarded_at)} />
          ))}
          <Body muted>{p.disclaimer}</Body>
        </>
      )}
    </Screen>
  );
}
