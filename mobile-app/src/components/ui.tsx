import React from 'react';
import {
  ActivityIndicator,
  Pressable,
  RefreshControl,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
  type StyleProp,
  type TextInputProps,
  type ViewStyle,
  type TextStyle,
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { friendlyMessage } from '../api/errors';
import { colors, font, radius, space, TOUCH } from '../theme';

/* ---------- Layout ---------- */

export function Screen({
  children,
  onRefresh,
  refreshing,
  scroll = true,
  edges = ['top'],
}: {
  children: React.ReactNode;
  onRefresh?: () => void;
  refreshing?: boolean;
  scroll?: boolean;
  edges?: ('top' | 'bottom')[];
}) {
  return (
    <SafeAreaView style={s.screen} edges={edges}>
      {scroll ? (
        <ScrollView
          contentContainerStyle={s.scrollContent}
          keyboardShouldPersistTaps="handled"
          refreshControl={
            onRefresh ? (
              <RefreshControl refreshing={!!refreshing} onRefresh={onRefresh} tintColor={colors.cyan} colors={[colors.cyan]} />
            ) : undefined
          }
        >
          {children}
        </ScrollView>
      ) : (
        <View style={s.scrollContent}>{children}</View>
      )}
    </SafeAreaView>
  );
}

export function H1({ children }: { children: React.ReactNode }) {
  return (
    <Text accessibilityRole="header" style={s.h1}>
      {children}
    </Text>
  );
}

export function H2({ children }: { children: React.ReactNode }) {
  return (
    <Text accessibilityRole="header" style={s.h2}>
      {children}
    </Text>
  );
}

export function Body({ children, muted, style }: { children: React.ReactNode; muted?: boolean; style?: StyleProp<TextStyle> }) {
  return <Text style={[s.body, muted && { color: colors.textMuted }, style as object]}>{children}</Text>;
}

export function Card({ children, style }: { children: React.ReactNode; style?: StyleProp<ViewStyle> }) {
  return <View style={[s.card, style]}>{children}</View>;
}

export function PressableCard({
  children,
  onPress,
  label,
}: {
  children: React.ReactNode;
  onPress: () => void;
  label: string;
}) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      onPress={onPress}
      style={({ pressed }) => [s.card, pressed && { borderColor: colors.cyan }]}
    >
      {children}
    </Pressable>
  );
}

export function Row({ label, value }: { label: string; value: string }) {
  return (
    <View style={s.kv}>
      <Text style={s.kvLabel}>{label}</Text>
      <Text style={s.kvValue}>{value}</Text>
    </View>
  );
}

/* ---------- Controls ---------- */

export function Button({
  title,
  onPress,
  variant = 'primary',
  loading,
  disabled,
}: {
  title: string;
  onPress: () => void;
  variant?: 'primary' | 'secondary' | 'danger';
  loading?: boolean;
  disabled?: boolean;
}) {
  const off = disabled || loading;
  const bg = variant === 'primary' ? colors.cyan : 'transparent';
  const border = variant === 'danger' ? colors.red : variant === 'secondary' ? colors.border : colors.cyan;
  const fg = variant === 'primary' ? colors.onAccent : variant === 'danger' ? colors.red : colors.text;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={title}
      accessibilityState={{ disabled: !!off, busy: !!loading }}
      disabled={off}
      onPress={onPress}
      style={({ pressed }) => [s.btn, { backgroundColor: bg, borderColor: border, opacity: off ? 0.5 : pressed ? 0.8 : 1 }]}
    >
      {loading ? <ActivityIndicator color={fg} /> : <Text style={[s.btnText, { color: fg }]}>{title}</Text>}
    </Pressable>
  );
}

export function Field({
  label,
  error,
  ...input
}: { label: string; error?: string } & TextInputProps) {
  return (
    <View style={{ marginBottom: space.md }}>
      <Text style={s.fieldLabel}>{label}</Text>
      <TextInput
        accessibilityLabel={label}
        placeholderTextColor={colors.textMuted}
        style={[s.input, !!error && { borderColor: colors.red }]}
        {...input}
      />
      {!!error && (
        <Text accessibilityLiveRegion="polite" style={s.fieldError}>
          {error}
        </Text>
      )}
    </View>
  );
}

export function Badge({ text, tone = 'neutral' }: { text: string; tone?: 'good' | 'warn' | 'bad' | 'neutral' | 'accent' }) {
  const c =
    tone === 'good' ? colors.green : tone === 'warn' ? colors.amber : tone === 'bad' ? colors.red : tone === 'accent' ? colors.cyan : colors.textMuted;
  return (
    <View style={[s.badge, { borderColor: c }]}>
      <Text style={[s.badgeText, { color: c }]}>{text}</Text>
    </View>
  );
}

/* ---------- States ---------- */

export function LoadingView({ label = 'Loading…' }: { label?: string }) {
  return (
    <View style={s.center} accessibilityLiveRegion="polite">
      <ActivityIndicator color={colors.cyan} size="large" />
      <Text style={[s.body, { marginTop: space.md, color: colors.textMuted }]}>{label}</Text>
    </View>
  );
}

export function ErrorView({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <View style={s.center} accessibilityLiveRegion="assertive">
      <Text style={[s.h2, { color: colors.red }]}>Couldn’t load this</Text>
      <Text style={[s.body, { textAlign: 'center', marginVertical: space.md }]}>{friendlyMessage(error)}</Text>
      {onRetry ? <Button title="Try again" onPress={onRetry} variant="secondary" /> : null}
    </View>
  );
}

export function EmptyView({ title, message }: { title: string; message: string }) {
  return (
    <View style={s.center}>
      <Text style={s.h2}>{title}</Text>
      <Text style={[s.body, { textAlign: 'center', color: colors.textMuted, marginTop: space.sm }]}>{message}</Text>
    </View>
  );
}

export function Notice({ tone = 'warn', children }: { tone?: 'warn' | 'bad' | 'info'; children: React.ReactNode }) {
  const c = tone === 'bad' ? colors.red : tone === 'info' ? colors.cyan : colors.amber;
  return (
    <View style={[s.notice, { borderColor: c }]} accessibilityRole="alert">
      <Text style={[s.body, { color: c }]}>{children}</Text>
    </View>
  );
}

/** Shown above data that came from the on-device cache instead of the server. */
export function StaleBanner({ fetchedAt }: { fetchedAt: string | null }) {
  const when = fetchedAt ? new Date(fetchedAt).toLocaleString() : 'an earlier session';
  return <Notice>Offline: showing saved data from {when}. It may be out of date. Pull down to refresh when you’re back online.</Notice>;
}

const s = StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.bg },
  scrollContent: { padding: space.lg, paddingBottom: space.xxl, flexGrow: 1 },
  h1: { color: colors.text, fontSize: font.size.xl, fontWeight: '700', marginBottom: space.md },
  h2: { color: colors.text, fontSize: font.size.lg, fontWeight: '600', marginBottom: space.sm },
  body: { color: colors.text, fontSize: font.size.md, lineHeight: 22 },
  card: {
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.md,
    padding: space.lg,
    marginBottom: space.md,
  },
  kv: { flexDirection: 'row', justifyContent: 'space-between', paddingVertical: space.sm, gap: space.md },
  kvLabel: { color: colors.textMuted, fontSize: font.size.sm, flexShrink: 1 },
  kvValue: { color: colors.text, fontSize: font.size.sm, fontWeight: '600', flexShrink: 1, textAlign: 'right' },
  btn: {
    minHeight: TOUCH,
    borderRadius: radius.md,
    borderWidth: 1,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: space.xl,
    marginVertical: space.xs,
  },
  btnText: { fontSize: font.size.md, fontWeight: '700' },
  fieldLabel: { color: colors.textMuted, fontSize: font.size.sm, marginBottom: space.xs },
  input: {
    minHeight: TOUCH,
    color: colors.text,
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.md,
    paddingHorizontal: space.md,
    fontSize: font.size.md,
  },
  fieldError: { color: colors.red, fontSize: font.size.sm, marginTop: space.xs },
  badge: { alignSelf: 'flex-start', borderWidth: 1, borderRadius: radius.sm, paddingHorizontal: space.sm, paddingVertical: 2 },
  badgeText: { fontSize: font.size.xs, fontWeight: '700' },
  center: { alignItems: 'center', justifyContent: 'center', padding: space.xl, flexGrow: 1 },
  notice: { borderWidth: 1, borderRadius: radius.md, padding: space.md, marginBottom: space.md, backgroundColor: colors.surface },
});
