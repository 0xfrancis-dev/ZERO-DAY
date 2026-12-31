import React, { useEffect } from 'react';
import { Stack, useRootNavigationState, useRouter, useSegments } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { AuthProvider, useAuth } from '../src/auth/AuthContext';
import { SyncProvider } from '../src/sync/SyncProvider';
import { Body, Button, H1, LoadingView, Notice, Screen } from '../src/components/ui';
import { isApiConfigured } from '../src/config/env';
import { colors } from '../src/theme';

/** Shown instead of a white crash screen if any screen throws while rendering. */
export function ErrorBoundary({ error, retry }: { error: Error; retry: () => Promise<void> }) {
  return (
    <Screen>
      <H1>Something went wrong</H1>
      <Body muted>{error.message}</Body>
      <Button title="Try again" onPress={() => void retry()} />
    </Screen>
  );
}

/** Routes a signed-out user may open. Everything else needs a session. */
const PUBLIC_ROUTES = new Set(['(auth)', 'verify']);

function Gate() {
  const { status } = useAuth();
  const segments = useSegments();
  const router = useRouter();
  const navState = useRootNavigationState();
  const top = segments[0] as string | undefined;

  useEffect(() => {
    if (status === 'loading' || !isApiConfigured || !navState?.key) return; // navigator must be mounted before redirecting
    const isPublic = top !== undefined && PUBLIC_ROUTES.has(top);
    if (status === 'signedOut' && !isPublic) router.replace('/(auth)/login');
    if (status === 'signedIn' && top === '(auth)') router.replace('/(tabs)');
  }, [status, top, router, navState?.key]);

  if (status === 'loading') {
    return (
      <Screen scroll={false}>
        <LoadingView label="Starting ZERO//DAY…" />
      </Screen>
    );
  }

  if (!isApiConfigured) {
    return (
      <Screen>
        <Notice tone="bad">
          EXPO_PUBLIC_API_BASE_URL is not set. Copy .env.example to .env, set your server address (for example
          http://192.168.1.20:8000) and restart Expo.
        </Notice>
      </Screen>
    );
  }

  return (
    <>
      <Stack
        screenOptions={{
          headerStyle: { backgroundColor: colors.surface },
          headerTintColor: colors.text,
          contentStyle: { backgroundColor: colors.bg },
        }}
      >
        <Stack.Screen name="(auth)" options={{ headerShown: false }} />
        <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
        <Stack.Screen name="course/[key]" options={{ title: 'Course' }} />
        <Stack.Screen name="lesson/[course]/[lesson]" options={{ title: 'Lesson' }} />
        <Stack.Screen name="assessment/[key]" options={{ title: 'Assessment' }} />
        <Stack.Screen name="achievements" options={{ title: 'Achievements' }} />
        <Stack.Screen name="portfolio" options={{ title: 'Portfolio' }} />
        <Stack.Screen name="notifications" options={{ title: 'Notifications' }} />
        <Stack.Screen name="community/index" options={{ title: 'Community' }} />
        <Stack.Screen name="community/new" options={{ title: 'New post' }} />
        <Stack.Screen name="community/[id]" options={{ title: 'Thread' }} />
        <Stack.Screen name="verify" options={{ title: 'Verify certificate' }} />
        <Stack.Screen name="index" options={{ headerShown: false }} />
      </Stack>
    </>
  );
}

export default function RootLayout() {
  return (
    <SafeAreaProvider>
      <StatusBar style="light" />
      <AuthProvider>
        <SyncProvider>
          <Gate />
        </SyncProvider>
      </AuthProvider>
    </SafeAreaProvider>
  );
}
