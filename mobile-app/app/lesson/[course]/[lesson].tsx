import React, { useState } from 'react';
import { Text, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { isUnavailable } from '../../../src/api/errors';
import type { CourseProgress, LessonBlock } from '../../../src/api/types';
import { useAuth } from '../../../src/auth/AuthContext';
import { PendingSync } from '../../../src/components/PendingSync';
import { Badge, Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Screen, StaleBanner } from '../../../src/components/ui';
import { useResource } from '../../../src/hooks/useResource';
import { useSync } from '../../../src/sync/SyncProvider';
import { colors, font, space } from '../../../src/theme';

function Block({ block }: { block: LessonBlock | { type: string; [k: string]: unknown } }) {
  const b = block as LessonBlock;
  switch (b.type) {
    case 'heading':
      return <H2>{b.text}</H2>;
    case 'paragraph':
      return <Body style={{ marginBottom: space.md }}>{b.text}</Body>;
    case 'list':
      return (
        <View style={{ marginBottom: space.md }}>
          {b.items.map((it, i) => (
            <Body key={i}>• {it}</Body>
          ))}
        </View>
      );
    case 'code':
      // Display only. Lesson code is never executed by the app.
      return (
        <View style={{ backgroundColor: colors.surfaceAlt, borderRadius: 8, padding: space.md, marginBottom: space.md }}>
          <Text selectable style={{ color: colors.cyan, fontFamily: font.mono, fontSize: font.size.sm }}>
            {b.text}
          </Text>
        </View>
      );
    case 'callout':
      return <Notice tone="info">{b.text}</Notice>;
    default:
      return null; // unknown block types are ignored
  }
}

export default function LessonScreen() {
  const { course, lesson } = useLocalSearchParams<{ course: string; lesson: string }>();
  const courseKey = String(course);
  const lessonKey = String(lesson);
  const { services } = useAuth();
  const router = useRouter();
  const sync = useSync();
  const res = useResource(`lesson:${courseKey}:${lessonKey}`, () => services.lesson(courseKey, lessonKey));
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<{ tone: 'info' | 'bad' | 'warn'; text: string } | null>(null);
  const [progress, setProgress] = useState<CourseProgress | null>(null);
  const [doneNow, setDoneNow] = useState(false);

  const l = res.data;
  const queued = sync.isPending(courseKey, lessonKey);
  const completed = doneNow || (l?.completed ?? false);

  const complete = async () => {
    setBusy(true);
    setMessage(null);
    const out = await sync.completeLesson(courseKey, lessonKey);
    if (out.status === 'synced') {
      setDoneNow(true);
      setProgress(out.response.progress);
      setMessage({ tone: 'info', text: out.response.already_completed ? 'Already completed.' : 'Lesson completed. Progress saved on the server.' });
    } else if (out.status === 'queued') {
      setMessage({ tone: 'warn', text: 'Pending sync: saved on this device. It will be sent when the server is reachable. It is not counted until the server confirms.' });
    } else {
      setMessage({ tone: 'bad', text: out.reason });
    }
    setBusy(false);
  };

  return (
    <Screen edges={[]} onRefresh={res.reload} refreshing={res.refreshing}>
      {res.stale && <StaleBanner fetchedAt={res.fetchedAt} />}
      {res.loading && <LoadingView label="Loading lesson…" />}
      {!res.loading && res.error && isUnavailable(res.error) && (
        <EmptyView title="Lessons not available yet" message="This server does not publish lessons yet. Check back after the backend update." />
      )}
      {!res.loading && res.error && !isUnavailable(res.error) && <ErrorView error={res.error} onRetry={res.reload} />}
      {l && (
        <>
          <H1>{l.title}</H1>
          <View style={{ flexDirection: 'row', gap: space.sm, marginBottom: space.md }}>
            {l.estimated_minutes ? <Badge text={`${l.estimated_minutes} MIN`} /> : null}
            {completed && <Badge text="COMPLETED" tone="good" />}
            {!completed && queued && <Badge text="PENDING SYNC" tone="warn" />}
          </View>
          <PendingSync />
          {l.blocks.map((b, i) => (
            <Block key={i} block={b} />
          ))}
          {message && <Notice tone={message.tone === 'info' ? 'info' : message.tone === 'bad' ? 'bad' : 'warn'}>{message.text}</Notice>}
          {progress && (
            <Card>
              <Body muted>
                Course progress (server): {progress.completed_lessons} of {progress.total_lessons} lessons, {progress.percent}%
              </Body>
            </Card>
          )}
          {!completed && !queued && <Button title="Mark lesson complete" onPress={complete} loading={busy} />}
          {l.next_lesson_key && (
            <Button
              title="Next lesson"
              variant={completed ? 'primary' : 'secondary'}
              onPress={() => router.replace({ pathname: '/lesson/[course]/[lesson]', params: { course: courseKey, lesson: l.next_lesson_key! } })}
            />
          )}
          <Button title="Back to course" variant="secondary" onPress={() => router.replace({ pathname: '/course/[key]', params: { key: courseKey } })} />
        </>
      )}
    </Screen>
  );
}
