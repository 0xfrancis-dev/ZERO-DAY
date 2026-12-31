import React, { useState } from 'react';
import { Alert } from 'react-native';
import { useLocalSearchParams } from 'expo-router';
import { friendlyMessage } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, Card, EmptyView, ErrorView, Field, H1, H2, LoadingView, Notice, Screen } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { formatDate } from '../../src/logic/display';

export default function Thread() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const postId = Number(id);
  const { services } = useAuth();
  const res = useResource(`community:thread:${postId}`, () => services.communityThread(postId));
  const [reply, setReply] = useState('');
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState<{ tone: 'info' | 'bad'; text: string } | null>(null);

  const send = async () => {
    const text = reply.trim();
    if (text.length < 2) return setNote({ tone: 'bad', text: 'Write at least 2 characters.' });
    setBusy(true);
    setNote(null);
    try {
      await services.replyToPost(postId, text);
      setReply('');
      await res.reload();
    } catch (e) {
      setNote({ tone: 'bad', text: friendlyMessage(e) });
    } finally {
      setBusy(false);
    }
  };

  const report = (target: number) =>
    Alert.alert('Report this post?', 'A moderator will review it.', [
      { text: 'Cancel', style: 'cancel' },
      {
        text: 'Report',
        style: 'destructive',
        onPress: async () => {
          try {
            await services.reportPost(target, 'Reported from the mobile app');
            setNote({ tone: 'info', text: 'Thanks. A moderator will review it.' });
          } catch (e) {
            setNote({ tone: 'bad', text: friendlyMessage(e) });
          }
        },
      },
    ]);

  const t = res.data;
  return (
    <Screen edges={[]} onRefresh={res.reload} refreshing={res.refreshing}>
      {res.loading && <LoadingView />}
      {!res.loading && res.error && <ErrorView error={res.error} onRetry={res.reload} />}
      {!res.loading && !res.error && !t && <EmptyView title="Post not found" message="It may have been removed." />}
      {note && <Notice tone={note.tone}>{note.text}</Notice>}
      {t && (
        <>
          <H1>{t.post.title}</H1>
          <Body muted>
            {t.post.author} · {formatDate(t.post.created_at)}
          </Body>
          <Card>
            <Body>{t.post.body}</Body>
            <Button title="Report" variant="secondary" onPress={() => report(t.post.id)} />
          </Card>
          <H2>{t.replies.length} {t.replies.length === 1 ? 'reply' : 'replies'}</H2>
          {t.replies.map((r) => (
            <Card key={r.id}>
              <Body muted>
                {r.author} · {formatDate(r.created_at)}
              </Body>
              <Body>{r.body}</Body>
              <Button title="Report" variant="secondary" onPress={() => report(r.id)} />
            </Card>
          ))}
          <Field label="Your reply" value={reply} onChangeText={setReply} multiline maxLength={2000} />
          <Button title="Send reply" onPress={send} loading={busy} />
        </>
      )}
    </Screen>
  );
}
