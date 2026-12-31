import React, { useEffect, useState } from 'react';
import { Alert } from 'react-native';
import Constants from 'expo-constants';
import { useRouter } from 'expo-router';
import { fieldError, friendlyMessage } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { ConnectionCheck } from '../../src/components/ConnectionCheck';
import { Body, Button, Card, Field, H1, H2, Notice, Row, Screen } from '../../src/components/ui';

export default function Profile() {
  const { user, signOut, offlineSession, certificateKeys, services, refreshMe } = useAuth();
  const router = useRouter();
  const [busy, setBusy] = useState(false);
  const [name, setName] = useState(user?.name ?? '');
  const [bio, setBio] = useState(user?.profile?.bio ?? '');
  const [country, setCountry] = useState(user?.profile?.country_code ?? '');
  const [saving, setSaving] = useState(false);
  const [note, setNote] = useState<{ tone: 'info' | 'bad'; text: string } | null>(null);
  const [errors, setErrors] = useState<{ name?: string; bio?: string; country_code?: string }>({});

  // Keep the form in step with the server copy when it changes (after a refresh).
  useEffect(() => {
    setName(user?.name ?? '');
    setBio(user?.profile?.bio ?? '');
    setCountry(user?.profile?.country_code ?? '');
  }, [user?.name, user?.profile?.bio, user?.profile?.country_code]);

  const out = () =>
    Alert.alert('Sign out?', 'Saved data on this device will be removed.', [
      { text: 'Cancel', style: 'cancel' },
      {
        text: 'Sign out',
        style: 'destructive',
        onPress: async () => {
          setBusy(true);
          await signOut();
        },
      },
    ]);

  const save = async () => {
    setNote(null);
    setErrors({});
    const cc = country.trim().toUpperCase();
    if (name.trim().length < 2) return setErrors({ name: 'Name must be at least 2 characters.' });
    if (cc && !/^[A-Z]{2}$/.test(cc)) return setErrors({ country_code: 'Use a 2-letter country code, for example NG.' });
    setSaving(true);
    try {
      await services.updateProfile({ name: name.trim(), bio: bio.trim() || null, country_code: cc || null });
      await refreshMe();
      setNote({ tone: 'info', text: 'Profile saved.' });
    } catch (e) {
      setErrors({ name: fieldError(e, 'name'), bio: fieldError(e, 'bio'), country_code: fieldError(e, 'country_code') });
      setNote({ tone: 'bad', text: friendlyMessage(e) });
    } finally {
      setSaving(false);
    }
  };

  const resend = async () => {
    setNote(null);
    try {
      await services.resendVerification();
      setNote({ tone: 'info', text: 'Verification email sent. Check your inbox (in development the mail is written to the server log).' });
    } catch (e) {
      setNote({ tone: 'bad', text: friendlyMessage(e) });
    }
  };

  return (
    <Screen>
      <H1>Profile</H1>
      {offlineSession && <Notice>Offline: this is the identity saved on this device and may be out of date.</Notice>}
      {note && <Notice tone={note.tone}>{note.text}</Notice>}
      <Card>
        <H2>Account</H2>
        <Row label="Email" value={user?.email ?? '—'} />
        <Row label="Email verified" value={user?.email_verified === undefined ? '—' : user.email_verified ? 'Yes' : 'No'} />
        <Row label="Active certificates" value={String(certificateKeys.length)} />
        {user?.email_verified === false && (
          <>
            <Body muted>Verify your email to post in the community, take final assessments and publish your portfolio.</Body>
            <Button title="Resend verification email" variant="secondary" onPress={resend} disabled={offlineSession} />
          </>
        )}
      </Card>
      <Card>
        <H2>Edit profile</H2>
        <Field label="Name" value={name} onChangeText={setName} error={errors.name} autoCapitalize="words" />
        <Field label="Bio" value={bio} onChangeText={setBio} error={errors.bio} multiline maxLength={500} />
        <Field label="Country code (optional)" value={country} onChangeText={setCountry} error={errors.country_code} autoCapitalize="characters" maxLength={2} />
        <Button title="Save profile" onPress={save} loading={saving} disabled={offlineSession} />
      </Card>
      <Card>
        <H2>Your ZERO//DAY</H2>
        <Button title="Achievements" variant="secondary" onPress={() => router.push('/achievements')} />
        <Button title="Portfolio" variant="secondary" onPress={() => router.push('/portfolio')} />
        <Button title="Notifications" variant="secondary" onPress={() => router.push('/notifications')} />
        <Button title="Community" variant="secondary" onPress={() => router.push('/community')} />
      </Card>
      <Card>
        <H2>About this app</H2>
        <Row label="Version" value={Constants.expoConfig?.version ?? '—'} />
        <ConnectionCheck />
        <Body muted>
          Your account, progress, certificates and career are stored by ZERO//DAY and shared with the website and game. ZERO//DAY certificates are
          platform-issued learning credentials, not government-recognised or externally accredited qualifications.
        </Body>
      </Card>
      <Button title="Sign out" variant="danger" onPress={out} loading={busy} />
    </Screen>
  );
}
