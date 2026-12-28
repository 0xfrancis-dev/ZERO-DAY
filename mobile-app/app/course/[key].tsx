import React, { useEffect } from 'react';
import { View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { isUnavailable } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { PendingSync } from '../../src/components/PendingSync';
import { Badge, Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Row, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { titleCase } from '../../src/logic/display';
import { useSync } from '../../src/sync/SyncProvider';
import { colors, space } from '../../src/theme';

export default function CourseDetail() {
  const { key } = useLocalSearchParams<{ key: string }>();
  const courseKey = String(key);
  const { services } = useAuth();
  const router = useRouter();
  const sync = useSync();
  // Rich detail (lessons + progress) is owner-approved but server support is pending; the basic list is the fallback.
  const detail = useResource(`course:${courseKey}`, () => services.courseDetail(courseKey));
  const courses = useResource('courses', () => services.courses());
  const basic = courses.data?.courses.find((c) => c.key === courseKey);

  // After offline completions reach the server, re-read authoritative progress.
  useEffect(() => {
    if (sync.syncVersion > 0) void detail.reload();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sync.syncVersion]);

  const d = detail.data;
  const richUnavailable = !!detail.error && isUnavailable(detail.error);
  const loading = detail.loading || (richUnavailable && courses.loading);

  return (
    <Screen
      edges={[]}
      onRefresh={async () => {
        await Promise.all([detail.reload(), courses.reload()]);
      }}
      refreshing={detail.refreshing}
    >
      {(detail.stale || (richUnavailable && courses.stale)) && <StaleBanner fetchedAt={detail.fetchedAt ?? courses.fetchedAt} />}
      <PendingSync />
      {loading && <LoadingView />}
      {!loading && detail.error && !richUnavailable && <ErrorView error={detail.error} onRetry={detail.reload} />}

      {/* Rich view: lessons, progress and assessments from the server */}
      {d && (
        <>
          <H1>{d.title}</H1>
          <View style={{ flexDirection: 'row', marginBottom: space.md }}>
            <Badge text={titleCase(String(d.difficulty)).toUpperCase()} tone="accent" />
          </View>
          {d.description ? <Body muted>{d.description}</Body> : null}
          <Card style={{ marginTop: space.lg }}>
            <H2>Progress</H2>
            <View style={{ height: 8, backgroundColor: colors.surfaceAlt, borderRadius: 4, overflow: 'hidden', marginBottom: space.sm }}>
              <View style={{ width: `${Math.max(0, Math.min(100, d.progress.percent))}%`, height: 8, backgroundColor: colors.cyan }} />
            </View>
            <Row label="Lessons completed" value={`${d.progress.completed_lessons} of ${d.progress.total_lessons}`} />
            <Row label="Progress (server)" value={`${d.progress.percent}%`} />
            {d.progress.next_lesson_key && (
              <Button
                title="Continue"
                onPress={() => router.push({ pathname: '/lesson/[course]/[lesson]', params: { course: courseKey, lesson: d.progress.next_lesson_key! } })}
              />
            )}
          </Card>
          {d.modules.map((m) => (
            <Card key={m.key}>
              <H2>{m.title}</H2>
              {m.lessons.map((ls) => (
                <Button
                  key={ls.key}
                  variant="secondary"
                  title={`${ls.completed ? '✓ ' : sync.isPending(courseKey, ls.key) ? '⏳ ' : ''}${ls.title}`}
                  onPress={() => router.push({ pathname: '/lesson/[course]/[lesson]', params: { course: courseKey, lesson: ls.key } })}
                />
              ))}
            </Card>
          ))}
          <H2>Assessments</H2>
          {d.assessments.length === 0 && <Body muted>This course has no assessment yet.</Body>}
          {d.assessments.map((a) => (
            <Card key={a.key}>
              <H2>{a.title}</H2>
              <Row label="Pass mark" value={`${a.pass_percent}%`} />
              <Row label="Attempts allowed" value={a.max_attempts === 0 ? 'Unlimited' : String(a.max_attempts)} />
              {a.unlocked === false && <Body muted>Locked by the server until course requirements are met.</Body>}
              <Button
                title="Start assessment"
                disabled={a.unlocked === false}
                onPress={() => router.push({ pathname: '/assessment/[key]', params: { key: a.key } })}
              />
            </Card>
          ))}
        </>
      )}

      {/* Fallback: the server does not offer course detail yet */}
      {!d && richUnavailable && !loading && (
        <>
          {courses.error && <ErrorView error={courses.error} onRetry={courses.reload} />}
          {!courses.error && !basic && <EmptyView title="Course not found" message="This course is not published or no longer exists." />}
          {basic && (
            <>
              <H1>{basic.title}</H1>
              <View style={{ flexDirection: 'row', marginBottom: space.md }}>
                <Badge text={titleCase(String(basic.difficulty)).toUpperCase()} tone="accent" />
              </View>
              {basic.description ? <Body muted>{basic.description}</Body> : null}
              {basic.skills && basic.skills.length > 0 && (
                <Card style={{ marginTop: space.lg }}>
                  <H2>Skills covered</H2>
                  {basic.skills.map((s) => (
                    <Body key={s}>• {s}</Body>
                  ))}
                </Card>
              )}
              <Notice tone="info">
                Lessons and per-lesson progress are not available from the server yet. Assessments below are live and scored by the server.
              </Notice>
              <H2>Assessments</H2>
              {basic.assessments.length === 0 && <Body muted>This course has no assessment yet.</Body>}
              {basic.assessments.map((a) => (
                <Card key={a.key}>
                  <H2>{a.title}</H2>
                  <Row label="Pass mark" value={`${a.pass_percent}%`} />
                  <Row label="Attempts allowed" value={a.max_attempts === 0 ? 'Unlimited' : String(a.max_attempts)} />
                  <Button title="Start assessment" onPress={() => router.push({ pathname: '/assessment/[key]', params: { key: a.key } })} />
                </Card>
              ))}
            </>
          )}
        </>
      )}
    </Screen>
  );
}
