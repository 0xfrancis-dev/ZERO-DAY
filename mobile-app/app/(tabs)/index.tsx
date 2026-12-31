import React from 'react';
import { Text } from 'react-native';
import { useRouter } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { PendingSync } from '../../src/components/PendingSync';
import { Body, Button, Card, H1, H2, Notice, Row, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { summaryRows } from '../../src/logic/display';
import { colors, space } from '../../src/theme';

export default function Home() {
  const { user, certificateKeys, services, offlineSession, refreshMe } = useAuth();
  const router = useRouter();
  const career = useResource('career', () => services.career());
  const progress = useResource('progress', () => services.progress());
  const rows = summaryRows(career.data?.summary);

  const refresh = async () => {
    await Promise.all([career.reload(), progress.reload(), refreshMe().catch(() => undefined)]);
  };

  return (
    <Screen onRefresh={refresh} refreshing={career.refreshing}>
      <Text style={{ color: colors.cyan, fontWeight: '800', letterSpacing: 2 }}>ZERO//DAY</Text>
      <H1>Welcome{user ? `, ${user.name}` : ''}</H1>
      <Body muted>Learn. Investigate. Defend. Advance.</Body>
      <Text />

      {(offlineSession || career.stale) && <StaleBanner fetchedAt={career.fetchedAt} />}

      <PendingSync />

      <Card>
        <H2>Credentials</H2>
        <Row label="Active programme certificates" value={String(certificateKeys.length)} />
        <Button title="View certificates" variant="secondary" onPress={() => router.push('/(tabs)/certificates')} />
      </Card>

      <Card>
        <H2>Continue learning</H2>
        {progress.loading && <Body muted>Loading progress…</Body>}
        {!progress.loading && progress.data && progress.data.enrollments.length === 0 && (
          <Body muted>You are not enrolled in a course yet. Browse the Academy and enrol in one.</Body>
        )}
        {progress.data?.enrollments.slice(0, 3).map((e) => (
          <Row key={e.course_key} label={e.course_title} value={`${e.progress.percent}%`} />
        ))}
        <Button title="Open Academy" variant="secondary" onPress={() => router.push('/(tabs)/academy')} />
      </Card>

      <Card>
        <H2>Career status</H2>
        {career.loading && <Body muted>Loading career status…</Body>}
        {!career.loading && career.error && <Notice tone="bad">Career status is unavailable right now (the game service may be offline).</Notice>}
        {!career.loading && !career.error && rows.length === 0 && (
          <Body muted>No career data yet. Play a mission in the game to start your career record.</Body>
        )}
        {rows.slice(0, 4).map((r) => (
          <Row key={r.key} label={r.key} value={r.value} />
        ))}
        <Button title="Open career" variant="secondary" onPress={() => router.push('/(tabs)/career')} />
      </Card>

      <Card>
        <H2>Academy</H2>
        <Body muted>Browse courses and take assessments. Certificates are issued by the ZERO//DAY server when you pass.</Body>
        <Button title="Browse courses" onPress={() => router.push('/(tabs)/academy')} />
      </Card>
      <Card>
        <H2>More</H2>
        <Button title="Achievements" variant="secondary" onPress={() => router.push('/achievements')} />
        <Button title="Portfolio" variant="secondary" onPress={() => router.push('/portfolio')} />
        <Button title="Notifications" variant="secondary" onPress={() => router.push('/notifications')} />
        <Button title="Community" variant="secondary" onPress={() => router.push('/community')} />
      </Card>
      <Text style={{ height: space.md }} />
    </Screen>
  );
}
