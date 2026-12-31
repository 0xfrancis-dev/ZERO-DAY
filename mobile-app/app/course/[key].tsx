import React, { useEffect, useState } from 'react';
import { View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { friendlyMessage } from '../../src/api/errors';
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
  const detail = useResource(`course:${courseKey}`, () => services.courseDetail(courseKey));
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  // After offline completions reach the server, re-read authoritative progress.
  useEffect(() => {
    if (sync.syncVersion > 0) void detail.reload();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [sync.syncVersion]);

  const d = detail.data;
  const enrolled = !!d?.enrollment;

  const toggleEnrol = async () => {
    setBusy(true);
    setMessage(null);
    try {
      if (enrolled) await services.withdraw(courseKey);
      else await services.enroll(courseKey);
      await detail.reload();
    } catch (e) {
      setMessage(friendlyMessage(e));
    } finally {
      setBusy(false);
    }
  };

  const openLesson = (lessonKey: string) =>
    router.push({ pathname: '/lesson/[course]/[lesson]', params: { course: courseKey, lesson: lessonKey } });

  return (
    <Screen edges={[]} onRefresh={detail.reload} refreshing={detail.refreshing}>
      {detail.stale && <StaleBanner fetchedAt={detail.fetchedAt} />}
      <PendingSync />
      {detail.loading && <LoadingView />}
      {!detail.loading && detail.error && <ErrorView error={detail.error} onRetry={detail.reload} />}
      {!detail.loading && !detail.error && !d && <EmptyView title="Course not found" message="This course is not published or no longer exists." />}

      {d && (
        <>
          <H1>{d.course.title}</H1>
          <View style={{ flexDirection: 'row', gap: space.sm, marginBottom: space.md }}>
            <Badge text={titleCase(String(d.course.difficulty)).toUpperCase()} tone="accent" />
            {enrolled && <Badge text="ENROLLED" tone="good" />}
          </View>
          {d.course.description ? <Body muted>{d.course.description}</Body> : null}
          {d.course.skills && d.course.skills.length > 0 && <Body muted style={{ marginTop: space.sm }}>Skills: {d.course.skills.join(', ')}</Body>}

          <Card style={{ marginTop: space.lg }}>
            <H2>Progress</H2>
            <View style={{ height: 8, backgroundColor: colors.surfaceAlt, borderRadius: 4, overflow: 'hidden', marginBottom: space.sm }}>
              <View style={{ width: `${Math.max(0, Math.min(100, d.progress.percent))}%`, height: 8, backgroundColor: colors.cyan }} />
            </View>
            <Row label="Required lessons done" value={`${d.progress.required_done} of ${d.progress.required_total}`} />
            <Row label="Progress (server)" value={`${d.progress.percent}%`} />
            {message && <Notice tone="bad">{message}</Notice>}
            {!enrolled && <Body muted>Enrol to read lessons and track progress. Enrolling is free and you can withdraw at any time.</Body>}
            {!enrolled && <Button title="Enrol in this course" onPress={toggleEnrol} loading={busy} disabled={!!detail.stale} />}
            {enrolled && d.progress.next_lesson_key && !d.progress.all_required_done && (
              <Button title="Continue" onPress={() => openLesson(d.progress.next_lesson_key!)} />
            )}
            {enrolled && <Button title="Withdraw from course" variant="secondary" onPress={toggleEnrol} loading={busy} disabled={!!detail.stale} />}
          </Card>

          {d.modules.map((m) => (
            <Card key={m.key}>
              <H2>{m.title}</H2>
              {m.summary ? <Body muted>{m.summary}</Body> : null}
              {m.lessons.map((ls) => {
                const mark = ls.status === 'completed' ? '✓ ' : sync.isPending(courseKey, ls.key) ? '⏳ ' : ls.status === 'in_progress' ? '• ' : '';
                return (
                  <Button
                    key={ls.key}
                    variant="secondary"
                    disabled={!enrolled}
                    title={`${mark}${ls.title}${ls.kind === 'knowledge_check' ? ' (check)' : ''}`}
                    onPress={() => openLesson(ls.key)}
                  />
                );
              })}
            </Card>
          ))}

          <H2>Final assessment</H2>
          {!d.final_assessment && <Body muted>This course has no final assessment yet.</Body>}
          {d.final_assessment && (
            <Card>
              <H2>{d.final_assessment.title}</H2>
              <Row label="Pass mark" value={`${d.final_assessment.pass_percent}%`} />
              <Row label="Attempts allowed" value={d.final_assessment.max_attempts === 0 ? 'Unlimited' : String(d.final_assessment.max_attempts)} />
              {d.final_assessment.passed && <Badge text="PASSED" tone="good" />}
              {!d.final_assessment.unlocked && (
                <Body muted>
                  {enrolled ? 'Complete all required lessons to unlock this assessment.' : 'Enrol and complete the required lessons to unlock this assessment.'}
                </Body>
              )}
              <Button
                title={d.final_assessment.passed ? 'Retake assessment' : 'Start assessment'}
                disabled={!d.final_assessment.unlocked}
                onPress={() => router.push({ pathname: '/assessment/[key]', params: { key: d.final_assessment!.key } })}
              />
            </Card>
          )}
        </>
      )}
    </Screen>
  );
}
