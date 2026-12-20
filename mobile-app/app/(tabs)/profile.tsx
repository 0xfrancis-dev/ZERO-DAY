import React, { useState } from 'react';
import { Alert } from 'react-native';
import Constants from 'expo-constants';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, Card, H1, H2, Notice, Row, Screen } from '../../src/components/ui';
import { API_BASE_URL } from '../../src/config/env';

export default function Profile() {
  const { user, signOut, offlineSession, certificateKeys } = useAuth();
  const [busy, setBusy] = useState(false);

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

  return (
    <Screen>
      <H1>Profile</H1>
      {offlineSession && <Notice>Offline: this is the identity saved on this device and may be out of date.</Notice>}
      <Card>
        <H2>Account</H2>
        <Row label="Name" value={user?.name ?? '—'} />
        <Row label="Email" value={user?.email ?? '—'} />
        <Row label="Active certificates" value={String(certificateKeys.length)} />
      </Card>
      <Card>
        <H2>About this app</H2>
        <Row label="Version" value={Constants.expoConfig?.version ?? '—'} />
        <Row label="Server" value={API_BASE_URL} />
        <Body muted>
          Your account, progress, certificates and career are stored by ZERO//DAY and shared with the website and game. ZERO//DAY certificates are
          platform-issued learning credentials, not government-recognised or externally accredited qualifications.
        </Body>
      </Card>
      <Button title="Sign out" variant="danger" onPress={out} loading={busy} />
    </Screen>
  );
}
