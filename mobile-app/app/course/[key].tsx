import React from 'react';
import { View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { Badge, Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Row, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { titleCase } from '../../src/logic/display';
import { space } from '../../src/theme';

export default function CourseDetail() {
  const { key } = useLocalSearchParams<{ key: string }>();
  const { services } = useAuth();
  const router = useRouter();
  const courses = useResource('courses', () => services.courses());
  const course = courses.data?.courses.find((c) => c.key === key);

  return (
    <Screen edges={[]} onRefresh={courses.reload} refreshing={courses.refreshing}>
      {courses.stale && <StaleBanner fetchedAt={courses.fetchedAt} />}
      {courses.loading && <LoadingView />}
      {!courses.loading && courses.error && <ErrorView error={courses.error} onRetry={courses.reload} />}
      {!courses.loading && !courses.error && !course && <EmptyView title="Course not found" message="This course is not published or no longer exists." />}
      {course && (
        <>
          <H1>{course.title}</H1>
          <View style={{ flexDirection: 'row', marginBottom: space.md }}>
            <Badge text={titleCase(String(course.difficulty)).toUpperCase()} tone="accent" />
          </View>
          {course.description ? <Body muted>{course.description}</Body> : null}

          {course.skills && course.skills.length > 0 && (
            <Card style={{ marginTop: space.lg }}>
              <H2>Skills covered</H2>
              {course.skills.map((s) => (
                <Body key={s}>• {s}</Body>
              ))}
            </Card>
          )}

          <Notice tone="info">
            Lessons and per-lesson progress are not available from the server yet. Assessments below are live and scored by the server.
          </Notice>

          <H2>Assessments</H2>
          {course.assessments.length === 0 && <Body muted>This course has no assessment yet.</Body>}
          {course.assessments.map((a) => (
            <Card key={a.key}>
              <H2>{a.title}</H2>
              <Row label="Pass mark" value={`${a.pass_percent}%`} />
              <Row label="Attempts allowed" value={a.max_attempts === 0 ? 'Unlimited' : String(a.max_attempts)} />
              <Button title="Start assessment" onPress={() => router.push({ pathname: '/assessment/[key]', params: { key: a.key } })} />
            </Card>
          ))}
        </>
      )}
    </Screen>
  );
}
