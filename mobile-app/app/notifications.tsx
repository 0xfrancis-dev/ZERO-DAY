import React, { useState } from 'react';
import { Pressable, View } from 'react-native';
import { friendlyMessage } from '../src/api/errors';
import type { NotificationItem } from '../src/api/types';
import { useAuth } from '../src/auth/AuthContext';
import { Badge, Body, Button, Card, EmptyView, ErrorView, H1, H2, LoadingView, Notice, Screen, StaleBanner } from '../src/components/ui';
import { useResource } from '../src/hooks/useResource';
import { formatDate } from '../src/logic/display';
import { colors } from '../src/theme';

export default function Notifications() {
  const { services } = useAuth();
  const res = useResource('notifications', () => services.notifications(1));
  const [extra, setExtra] = useState<NotificationItem[]>([]);
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [readIds, setReadIds] = useState<Set<string>>(new Set());
  const [loadingMore, setLoadingMore] = useState(false);

  const lastPage = res.data?.meta.last_page ?? 1;
  const hasMore = page < lastPage;
  const items = [...(res.data?.data ?? []), ...extra];
  const isRead = (n: NotificationItem) => n.read || readIds.has(String(n.id));
  const unread = items.filter((n) => !isRead(n)).length;

  const markRead = async (n: NotificationItem) => {
    if (isRead(n)) return;
    try {
      await services.markNotificationRead(n.id);
      setReadIds((s) => new Set(s).add(String(n.id))); // only after the server confirmed
    } catch (e) {
      setError(friendlyMessage(e));
    }
  };

  const markAll = async () => {
    try {
      await services.markAllNotificationsRead();
      setReadIds(new Set(items.map((n) => String(n.id))));
    } catch (e) {
      setError(friendlyMessage(e));
    }
  };

  const more = async () => {
    setLoadingMore(true);
    try {
      const next = await services.notifications(page + 1);
      setExtra((x) => [...x, ...next.data]);
      setPage(next.meta.page);
    } catch (e) {
      setError(friendlyMessage(e));
    } finally {
      setLoadingMore(false);
    }
  };

  return (
    <Screen
      edges={[]}
      onRefresh={async () => {
        setExtra([]);
        setPage(1);
        setReadIds(new Set());
        setError(null);
        await res.reload();
      }}
      refreshing={res.refreshing}
    >
      <H1>Notifications</H1>
      {res.stale && <StaleBanner fetchedAt={res.fetchedAt} />}
      {res.loading && <LoadingView />}
      {!res.loading && res.error && <ErrorView error={res.error} onRetry={res.reload} />}
      {error && <Notice tone="bad">{error}</Notice>}
      {res.data && items.length === 0 && <EmptyView title="You're all caught up" message="New certificates, achievements and promotions will show up here." />}
      {items.length > 0 && !res.stale && unread > 0 && <Button title={`Mark all read (${unread})`} variant="secondary" onPress={markAll} />}
      {items.map((n) => (
        <Pressable key={String(n.id)} accessibilityRole="button" accessibilityLabel={`${n.title}${isRead(n) ? '' : ', unread'}`} onPress={() => void markRead(n)}>
          <Card style={isRead(n) ? undefined : { borderColor: colors.cyan }}>
            <View style={{ flexDirection: 'row', gap: 8, marginBottom: 4 }}>{!isRead(n) && <Badge text="NEW" tone="accent" />}</View>
            <H2>{n.title}</H2>
            {n.body ? <Body muted>{n.body}</Body> : null}
            <Body muted>{formatDate(n.created_at)}</Body>
          </Card>
        </Pressable>
      ))}
      {hasMore && !res.stale && <Button title="Load more" variant="secondary" onPress={more} loading={loadingMore} />}
    </Screen>
  );
}
