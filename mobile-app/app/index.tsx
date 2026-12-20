import { Redirect } from 'expo-router';

/** The Gate in _layout.tsx sends signed-out users to sign-in; signed-in users land on the tabs. */
export default function Index() {
  return <Redirect href="/(tabs)" />;
}
