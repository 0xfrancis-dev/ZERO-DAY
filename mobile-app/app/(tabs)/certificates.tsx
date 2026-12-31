import React from 'react';
import { Linking, Share, View } from 'react-native';
import { useRouter } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { Badge, Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Row, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { certificateStatusLabel, certificateTone, formatDate } from '../../src/logic/display';
import { space } from '../../src/theme';

export default function Certificates() {
  const { services } = useAuth();
  const router = useRouter();
  const certs = useResource('certificates', () => services.certificates());

  return (
    <Screen onRefresh={certs.reload} refreshing={certs.refreshing}>
      <H1>Certificates</H1>
      {certs.stale && <StaleBanner fetchedAt={certs.fetchedAt} />}
      {certs.loading && <LoadingView label="Loading certificates…" />}
      {!certs.loading && certs.error && <ErrorView error={certs.error} onRetry={certs.reload} />}
      {!certs.loading && !certs.error && certs.data?.certificates.length === 0 && (
        <EmptyView title="No certificates yet" message="Pass a course assessment and the ZERO//DAY server will issue your certificate here." />
      )}
      {certs.data?.certificates.map((c) => (
        <Card key={c.id}>
          <H2>{c.programme}</H2>
          <View style={{ flexDirection: 'row', marginBottom: space.sm }}>
            <Badge text={certificateStatusLabel(c.status).toUpperCase()} tone={certificateTone(c.status)} />
          </View>
          <Row label="Certificate ID" value={c.id} />
          <Row label="Issued" value={formatDate(c.issued_at)} />
          <Row label="Issuer" value={c.issuer} />
          <Row label="Version" value={String(c.version)} />
          {c.skills && c.skills.length > 0 && <Body muted>Skills: {c.skills.join(', ')}</Body>}
          {c.page_url ? (
            <Button
              title="Open certificate page"
              onPress={() => {
                void Linking.openURL(c.page_url!).catch(() => undefined);
              }}
            />
          ) : null}
          <Button
            title="Share verification link"
            variant="secondary"
            onPress={() => {
              void Share.share({ message: `Verify ZERO//DAY certificate ${c.id}: ${c.verify_url}` });
            }}
          />
        </Card>
      ))}
      {certs.data && <Body muted>{certs.data.disclaimer}</Body>}
      <View style={{ height: space.md }} />
      <Button title="Verify another certificate" variant="secondary" onPress={() => router.push('/verify')} />
    </Screen>
  );
}
