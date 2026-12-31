import React, { useState } from 'react';
import { View } from 'react-native';
import { Link } from 'expo-router';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, Field, H1, Notice, Screen } from '../../src/components/ui';
import { ApiError, fieldError, friendlyMessage } from '../../src/api/errors';
import { validateRegister, type FormErrors, type RegisterForm } from '../../src/logic/validation';
import { colors, space } from '../../src/theme';

export default function Register() {
  const { signUp } = useAuth();
  const [form, setForm] = useState<RegisterForm>({ name: '', email: '', password: '', confirm: '' });
  const [errors, setErrors] = useState<FormErrors<RegisterForm>>({});
  const [failure, setFailure] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const set = (k: keyof RegisterForm) => (v: string) => setForm((f) => ({ ...f, [k]: v }));

  const submit = async () => {
    const v = validateRegister(form);
    setErrors(v);
    setFailure(null);
    if (Object.keys(v).length) return;
    setBusy(true);
    try {
      await signUp({
        name: form.name.trim(),
        email: form.email.trim(),
        password: form.password,
        password_confirmation: form.confirm,
      });
    } catch (e) {
      if (e instanceof ApiError && e.kind === 'validation') {
        setErrors({
          name: fieldError(e, 'name'),
          email: fieldError(e, 'email'),
          password: fieldError(e, 'password'),
        });
        if (!Object.keys(e.fieldErrors).length) setFailure(e.message);
      } else {
        setFailure(friendlyMessage(e));
      }
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen>
      <View style={{ marginTop: space.xl }}>
        <H1>Create account</H1>
        <Body muted>One account works across the website, mobile app and game.</Body>
      </View>
      <View style={{ height: space.lg }} />
      {failure && <Notice tone="bad">{failure}</Notice>}
      <Field label="Name" value={form.name} onChangeText={set('name')} error={errors.name} autoComplete="name" textContentType="name" />
      <Field
        label="Email"
        value={form.email}
        onChangeText={set('email')}
        error={errors.email}
        autoCapitalize="none"
        autoComplete="email"
        keyboardType="email-address"
        textContentType="emailAddress"
      />
      <Field
        label="Password (10+ characters, letters and numbers)"
        value={form.password}
        onChangeText={set('password')}
        error={errors.password}
        secureTextEntry
        textContentType="newPassword"
      />
      <Field
        label="Confirm password"
        value={form.confirm}
        onChangeText={set('confirm')}
        error={errors.confirm}
        secureTextEntry
        textContentType="newPassword"
        onSubmitEditing={submit}
      />
      <Button title="Create account" onPress={submit} loading={busy} />
      <Link href="/(auth)/login" style={{ color: colors.cyan, fontSize: 16, paddingVertical: space.lg }}>
        I already have an account
      </Link>
    </Screen>
  );
}
