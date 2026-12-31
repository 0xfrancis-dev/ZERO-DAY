/** `portfolio_path` is '/portfolio/<slug>' (or null). Extracts the slug; anything unexpected yields null. */
export function portfolioSlug(path: string | null | undefined): string | null {
  if (!path) return null;
  const m = /^\/?portfolio\/([A-Za-z0-9_-]{4,64})\/?$/.exec(path.trim());
  return m ? m[1]! : null;
}

/** Public page address on the same server the app talks to. */
export function portfolioUrl(baseUrl: string, slug: string): string {
  return `${baseUrl.replace(/\/+$/, '')}/portfolio/${encodeURIComponent(slug)}`;
}
