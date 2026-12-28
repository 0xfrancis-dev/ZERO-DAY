import React from 'react';
import { View } from 'react-native';
import { useRouter } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { Badge, Body, EmptyView, ErrorView, H1, H2, LoadingView, PressableCard, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { titleCase } from '../../src/logic/display';
import { space } from '../../src/theme';

export default function Academy() {
  const { services } = useAuth();
  const router = useRouter();
  const courses = useResource('courses', () => services.courses());

  return (
    <Screen onRefresh={courses.reload} refreshing={courses.refreshing}>
      <H1>Academy</H1>
      {courses.stale && <StaleBanner fetchedAt={courses.fetchedAt} />}
      {courses.loading && <LoadingView label="Loading courses…" />}
      {!courses.loading && courses.error && <ErrorView error={courses.error} onRetry={courses.reload} />}
      {!courses.loading && !courses.error && courses.data?.courses.length === 0 && (
        <EmptyView title="No courses yet" message="No courses are published right now. Check back soon." />
      )}
      {courses.data?.courses.map((c) => (
        <PressableCard key={c.key} label={`${c.title}, ${titleCase(String(c.difficulty))}`} onPress={() => router.push({ pathname: '/course/[key]', params: { key: c.key } })}>
          <H2>{c.title}</H2>
          <View style={{ flexDirection: 'row', gap: space.sm, marginBottom: space.sm }}>
            <Badge text={titleCase(String(c.difficulty)).toUpperCase()} tone="accent" />
            {c.assessments.length > 0 && <Badge text={`${c.assessments.length} ASSESSMENT${c.assessments.length > 1 ? 'S' : ''}`} />}
          </View>
          {c.description ? <Body muted>{c.description}</Body> : null}
        </PressableCard>
      ))}
    </Screen>
  );
}
