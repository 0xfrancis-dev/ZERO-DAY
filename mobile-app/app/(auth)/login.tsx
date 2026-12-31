import React, { useState } from 'react';
import { Text, View } from 'react-native';
import { Link } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { ConnectionCheck } from '../../src/components/ConnectionCheck';
import { Body, Button, Field, H1, Notice, Screen } from '../../src/components/ui';
import { fieldError, friendlyMessage, ApiError } from '../../src/api/errors';
import { validateLogin } from '../../src/logic/validation';
import { colors, space } from '../../src/theme';

export default function Login() {
  const { signIn } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [failure, setFailure] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    const v = validateLogin({ email, password });
    setErrors(v);
    setFailure(null);
    if (Object.keys(v).length) return;
    setBusy(true);
    try {
      await signIn({ email: email.trim(), password });
    } catch (e) {
      const serverEmail = fieldError(e, 'email');
      if (e instanceof ApiError && e.kind === 'validation' && serverEmail) setErrors({ email: serverEmail });
      else setFailure(friendlyMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen>
      <View style={{ marginTop: space.xl, marginBottom: space.xl }}>
        <Text style={{ color: colors.cyan, fontWeight: '800', letterSpacing: 2 }}>ZERO//DAY</Text>
        <H1>Sign in</H1>
        <Body muted>Use the same account as the ZERO//DAY website and game.</Body>
      </View>
      {failure && <Notice tone="bad">{failure}</Notice>}
      <Field
        label="Email"
        value={email}
        onChangeText={setEmail}
        error={errors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        textContentType="emailAddress"
      />
      <Field
        label="Password"
        value={password}
        onChangeText={setPassword}
        error={errors.password}
        secureTextEntry
        autoComplete="password"
        textContentType="password"
        onSubmitEditing={submit}
      />
      <Button title="Sign in" onPress={submit} loading={busy} />
      <View style={{ marginTop: space.lg, gap: space.md }}>
        <Link href="/(auth)/register" style={{ color: colors.cyan, fontSize: 16, paddingVertical: space.sm }}>
          Create an account
        </Link>
        <Link href="/(auth)/forgot" style={{ color: colors.cyan, fontSize: 16, paddingVertical: space.sm }}>
          Forgot password?
        </Link>
        <Link href="/verify" style={{ color: colors.cyan, fontSize: 16, paddingVertical: space.sm }}>
          Verify a certificate
        </Link>
      </View>
      <View style={{ marginTop: space.xl }}>
        <ConnectionCheck />
      </View>
    </Screen>
  );
}
