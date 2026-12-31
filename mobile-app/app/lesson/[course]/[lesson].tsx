import React, { useMemo, useState } from 'react';
import { Text, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { ApiError } from '../../../src/api/errors';
import type { CourseProgress, LessonBlock } from '../../../src/api/types';
import { useAuth } from '../../../src/auth/AuthContext';
import { PendingSync } from '../../../src/components/PendingSync';
import { Badge, Body, Button, Card, ErrorView, H1, H2, LoadingView, Notice, Screen, StaleBanner } from '../../../src/components/ui';
import { useResource } from '../../../src/hooks/useResource';
import { parseMarkdown } from '../../../src/logic/markdown';
import { useSync } from '../../../src/sync/SyncProvider';
import { colors, font, space } from '../../../src/theme';

function Block({ block }: { block: LessonBlock }) {
  switch (block.type) {
    case 'heading':
      return <H2>{block.text}</H2>;
    case 'paragraph':
      return <Body style={{ marginBottom: space.md }}>{block.text}</Body>;
    case 'list':
      return (
        <View style={{ marginBottom: space.md }}>
          {block.items.map((it, i) => (
            <Body key={i}>
              {block.ordered ? `${i + 1}. ` : '• '}
              {it}
            </Body>
          ))}
        </View>
      );
    case 'code':
      // Display only. Lesson code is never executed by the app.
      return (
        <View style={{ backgroundColor: colors.surfaceAlt, borderRadius: 8, padding: space.md, marginBottom: space.md }}>
          <Text selectable style={{ color: colors.cyan, fontFamily: font.mono, fontSize: font.size.sm }}>
            {block.text}
          </Text>
        </View>
      );
    case 'callout':
      return <Notice tone="info">{block.text}</Notice>;
    default:
      return null;
  }
}

export default function LessonScreen() {
  const { course, lesson } = useLocalSearchParams<{ course: string; lesson: string }>();
  const courseKey = String(course);
  const lessonKey = String(lesson);
  const { services } = useAuth();
  const router = useRouter();
  const sync = useSync();
  const res = useResource(`lesson:${lessonKey}`, () => services.lesson(lessonKey));
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<{ tone: 'info' | 'bad' | 'warn'; text: string } | null>(null);
  const [progress, setProgress] = useState<CourseProgress | null>(null);
  const [doneNow, setDoneNow] = useState(false);

  const l = res.data;
  const blocks = useMemo(() => parseMarkdown(l?.lesson.body ?? ''), [l?.lesson.body]);
  const queued = sync.isPending(courseKey, lessonKey);
  const completed = doneNow || l?.status === 'completed';
  const isCheck = l?.lesson.kind === 'knowledge_check';
  const notEnrolled = res.error instanceof ApiError && res.error.kind === 'forbidden';
  const backToCourse = () => router.replace({ pathname: '/course/[key]', params: { key: l?.course_key ?? courseKey } });

  const complete = async () => {
    setBusy(true);
    setMessage(null);
    const out = await sync.completeLesson(courseKey, lessonKey);
    if (out.status === 'synced') {
      setDoneNow(true);
      setProgress(out.response.progress);
      setMessage({ tone: 'info', text: 'Lesson completed. Progress saved on the server.' });
    } else if (out.status === 'queued') {
      setMessage({ tone: 'warn', text: 'Pending sync: saved on this device and sent when the server is reachable. It does not count until the server confirms.' });
    } else {
      setMessage({ tone: 'bad', text: out.reason });
    }
    setBusy(false);
  };

  return (
    <Screen edges={[]} onRefresh={res.reload} refreshing={res.refreshing}>
      {res.stale && <StaleBanner fetchedAt={res.fetchedAt} />}
      {res.loading && <LoadingView label="Loading lesson…" />}
      {notEnrolled && (
        <>
          <Notice tone="warn">You need to enrol in this course to read its lessons.</Notice>
          <Button title="Go to course" onPress={backToCourse} />
        </>
      )}
      {!res.loading && res.error && !notEnrolled && <ErrorView error={res.error} onRetry={res.reload} />}
      {l && (
        <>
          <H1>{l.lesson.title}</H1>
          <View style={{ flexDirection: 'row', gap: space.sm, marginBottom: space.md }}>
            {l.lesson.estimated_minutes ? <Badge text={`${l.lesson.estimated_minutes} MIN`} /> : null}
            {isCheck && <Badge text="KNOWLEDGE CHECK" tone="accent" />}
            {completed && <Badge text="COMPLETED" tone="good" />}
            {!completed && queued && <Badge text="PENDING SYNC" tone="warn" />}
          </View>
          <PendingSync />
          {blocks.map((b, i) => (
            <Block key={i} block={b} />
          ))}
          {message && <Notice tone={message.tone === 'info' ? 'info' : message.tone === 'bad' ? 'bad' : 'warn'}>{message.text}</Notice>}
          {progress && (
            <Card>
              <Body muted>
                Course progress (server): {progress.required_done} of {progress.required_total} required lessons, {progress.percent}%
              </Body>
            </Card>
          )}
          {isCheck && l.lesson.assessment_key ? (
            <Button
              title={completed ? 'Retake knowledge check' : 'Take the knowledge check'}
              onPress={() => router.push({ pathname: '/assessment/[key]', params: { key: l.lesson.assessment_key! } })}
            />
          ) : (
            !completed && !queued && <Button title="Mark lesson complete" onPress={complete} loading={busy} />
          )}
          {l.next_key && (
            <Button
              title="Next lesson"
              variant={completed ? 'primary' : 'secondary'}
              onPress={() => router.replace({ pathname: '/lesson/[course]/[lesson]', params: { course: l.course_key, lesson: l.next_key! } })}
            />
          )}
          <Button title="Back to course" variant="secondary" onPress={backToCourse} />
        </>
      )}
    </Screen>
  );
}
