import React, { useState } from 'react';
import { useRouter } from 'expo-router';
import { fieldError, friendlyMessage } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, Field, H1, Notice, Screen } from '../../src/components/ui';
import { validatePost } from '../../src/logic/community';

export default function NewPost() {
  const { services } = useAuth();
  const router = useRouter();
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');
  const [errors, setErrors] = useState<{ title?: string; body?: string }>({});
  const [failure, setFailure] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    setFailure(null);
    const v = validatePost(title, body);
    setErrors(v);
    if (Object.keys(v).length) return;
    setBusy(true);
    try {
      await services.createPost(title.trim(), body.trim());
      router.replace('/community');
    } catch (e) {
      // A POST is never retried automatically, so a double post cannot happen.
      setErrors({ title: fieldError(e, 'title'), body: fieldError(e, 'body') });
      setFailure(friendlyMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen edges={[]}>
      <H1>New post</H1>
      <Body muted>You need a verified email address to post.</Body>
      {failure && <Notice tone="bad">{failure}</Notice>}
      <Field label="Title (3-120 characters)" value={title} onChangeText={setTitle} error={errors.title} maxLength={120} />
      <Field label="Message (up to 2000 characters)" value={body} onChangeText={setBody} error={errors.body} multiline maxLength={2000} />
      <Button title="Post" onPress={submit} loading={busy} />
    </Screen>
  );
}
