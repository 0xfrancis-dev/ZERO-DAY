import React, { useState } from 'react';
import { Link } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, Field, H1, Notice, Screen } from '../../src/components/ui';
import { fieldError, friendlyMessage } from '../../src/api/errors';
import { validateEmail } from '../../src/logic/validation';
import { colors, space } from '../../src/theme';

export default function Forgot() {
  const { services } = useAuth();
  const [email, setEmail] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    setError(null);
    const v = validateEmail(email);
    if (v) return setError(v);
    setBusy(true);
    try {
      const r = await services.forgotPassword(email.trim());
      setDone(r.message);
    } catch (e) {
      setError(fieldError(e, 'email') ?? friendlyMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen>
      <H1>Reset password</H1>
      <Body muted>Enter your account email. If an account exists, we send a reset link that opens the ZERO//DAY website.</Body>
      {done && <Notice tone="info">{done}</Notice>}
      {error && <Notice tone="bad">{error}</Notice>}
      <Field label="Email" value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" autoComplete="email" onSubmitEditing={submit} />
      <Button title="Send reset link" onPress={submit} loading={busy} />
      <Link href="/(auth)/login" style={{ color: colors.cyan, fontSize: 16, paddingVertical: space.lg }}>
        Back to sign in
      </Link>
    </Screen>
  );
}
