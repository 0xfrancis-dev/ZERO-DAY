import React, { useState } from 'react';
import { useRouter } from 'expo-router';
import type { CommunityPost } from '../../src/api/types';
import { friendlyMessage } from '../../src/api/errors';
import { useAuth } from '../../src/auth/AuthContext';
import { Body, Button, EmptyView, ErrorView, H1, H2, LoadingView, Notice, PressableCard, Screen, StaleBanner } from '../../src/components/ui';
import { useResource } from '../../src/hooks/useResource';
import { formatDate } from '../../src/logic/display';

export default function Community() {
  const { services } = useAuth();
  const router = useRouter();
  const res = useResource('community:1', () => services.communityPosts(1));
  const [extra, setExtra] = useState<CommunityPost[]>([]);
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [loadingMore, setLoadingMore] = useState(false);
  const posts = [...(res.data?.data ?? []), ...extra];
  const hasMore = page < (res.data?.meta.last_page ?? 1);

  const more = async () => {
    setLoadingMore(true);
    try {
      const next = await services.communityPosts(page + 1);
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
        setError(null);
        await res.reload();
      }}
      refreshing={res.refreshing}
    >
      <H1>Community</H1>
      <Body muted>Be kind and keep it legal and educational. Do not share real personal data or anything that could harm others.</Body>
      <Button title="New post" onPress={() => router.push('/community/new')} disabled={!!res.stale} />
      {res.stale && <StaleBanner fetchedAt={res.fetchedAt} />}
      {res.loading && <LoadingView />}
      {!res.loading && res.error && <ErrorView error={res.error} onRetry={res.reload} />}
      {error && <Notice tone="bad">{error}</Notice>}
      {res.data && posts.length === 0 && <EmptyView title="No posts yet" message="Start the first conversation." />}
      {posts.map((p) => (
        <PressableCard key={p.id} label={p.title ?? 'Post'} onPress={() => router.push({ pathname: '/community/[id]', params: { id: String(p.id) } })}>
          <H2>{p.title}</H2>
          <Body muted>
            {p.author} · {formatDate(p.created_at)} · {p.reply_count ?? 0} {(p.reply_count ?? 0) === 1 ? 'reply' : 'replies'}
          </Body>
        </PressableCard>
      ))}
      {hasMore && !res.stale && <Button title="Load more" variant="secondary" onPress={more} loading={loadingMore} />}
    </Screen>
  );
}
