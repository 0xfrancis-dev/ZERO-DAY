import { joinUrl } from '../api/client';

export type ConnectionResult =
  | { state: 'reachable'; detail: string; ms: number }
  | { state: 'server_error'; detail: string; ms: number }
  | { state: 'unreachable'; detail: string; ms: number };

/**
 * Diagnoses whether the phone can reach the Laravel API. Uses the existing PUBLIC verify route with a fixed,
 * clearly fake id: a 200/404 proves the API answered. No token is sent and nothing is written.
 */
export async function checkConnection(
  baseUrl: string,
  fetchImpl: typeof fetch = fetch,
  timeoutMs = 8000,
  now: () => number = Date.now,
): Promise<ConnectionResult> {
  const started = now();
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const res = await fetchImpl(joinUrl(baseUrl, '/certificates/verify/ZD-CONNECTION-CHECK'), {
      headers: { Accept: 'application/json' },
      signal: controller.signal,
    });
    const ms = now() - started;
    if (res.status >= 500) return { state: 'server_error', detail: `Server answered with an error (${res.status}).`, ms };
    const text = await res.text();
    let isApi = false;
    try {
      const body = JSON.parse(text) as { status?: unknown };
      isApi = typeof body.status === 'string';
    } catch {
      isApi = false;
    }
    if (!isApi) {
      return { state: 'server_error', detail: `Something answered (${res.status}) but it does not look like the ZERO//DAY API. Check the address and port.`, ms };
    }
    return { state: 'reachable', detail: 'ZERO//DAY API reachable.', ms };
  } catch {
    return {
      state: 'unreachable',
      detail: 'Could not reach the server. Check the address in .env, that Laravel is running with --host=0.0.0.0, that phone and PC share Wi-Fi, and Windows Firewall.',
      ms: now() - started,
    };
  } finally {
    clearTimeout(timer);
  }
}
