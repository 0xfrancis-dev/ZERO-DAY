import { ApiError, kindFromStatus } from './errors';
import type { ApiErrorBody } from './types';

export interface ApiClientOptions {
  baseUrl: string;
  getToken: () => Promise<string | null> | string | null;
  /** Called once when the server answers 401 on an authenticated request. */
  onUnauthorized?: () => void;
  fetchImpl?: typeof fetch;
  timeoutMs?: number;
  /** Extra attempts for GET requests on network/timeout/5xx failures. POST is never retried. */
  getRetries?: number;
  retryDelayMs?: number;
}

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PATCH' | 'DELETE';
  body?: unknown;
  /** Public endpoints never send the token and never trigger onUnauthorized. */
  auth?: boolean;
  signal?: AbortSignal;
  /** Extra request headers (for example Idempotency-Key). */
  headers?: Record<string, string>;
}

const sleep = (ms: number) => new Promise<void>((r) => setTimeout(r, ms));

export function joinUrl(baseUrl: string, path: string): string {
  return `${baseUrl.replace(/\/+$/, '')}/api/v1${path.startsWith('/') ? path : `/${path}`}`;
}

export class ApiClient {
  private readonly opts: Required<Omit<ApiClientOptions, 'onUnauthorized'>> & Pick<ApiClientOptions, 'onUnauthorized'>;

  constructor(options: ApiClientOptions) {
    this.opts = {
      fetchImpl: options.fetchImpl ?? fetch,
      timeoutMs: options.timeoutMs ?? 15000,
      getRetries: options.getRetries ?? 2,
      retryDelayMs: options.retryDelayMs ?? 600,
      baseUrl: options.baseUrl,
      getToken: options.getToken,
      onUnauthorized: options.onUnauthorized,
    };
  }

  async request<T>(path: string, options: RequestOptions = {}): Promise<T> {
    const method = options.method ?? 'GET';
    const attempts = method === 'GET' ? this.opts.getRetries + 1 : 1;
    let last: ApiError | undefined;
    for (let i = 0; i < attempts; i++) {
      try {
        return await this.once<T>(path, method, options);
      } catch (e) {
        if (!(e instanceof ApiError)) throw e;
        last = e;
        const retryable = e.kind === 'network' || e.kind === 'timeout' || e.kind === 'server';
        if (!retryable || i === attempts - 1 || options.signal?.aborted) break;
        await sleep(this.opts.retryDelayMs * (i + 1));
      }
    }
    throw last ?? new ApiError('unknown', 0, 'Request failed.');
  }

  private async once<T>(path: string, method: string, options: RequestOptions): Promise<T> {
    const useAuth = options.auth !== false;
    const headers: Record<string, string> = { Accept: 'application/json', ...(options.headers ?? {}) };
    if (options.body !== undefined) headers['Content-Type'] = 'application/json';
    if (useAuth) {
      const token = await this.opts.getToken();
      if (token) headers.Authorization = `Bearer ${token}`;
    }

    const controller = new AbortController();
    let timedOut = false;
    const timer = setTimeout(() => {
      timedOut = true;
      controller.abort();
    }, this.opts.timeoutMs);
    options.signal?.addEventListener('abort', () => controller.abort());

    let res: Response;
    try {
      res = await this.opts.fetchImpl(joinUrl(this.opts.baseUrl, path), {
        method,
        headers,
        body: options.body === undefined ? undefined : JSON.stringify(options.body),
        signal: controller.signal,
      });
    } catch {
      if (timedOut) throw new ApiError('timeout', 0, 'Request timed out.');
      throw new ApiError('network', 0, 'Network request failed.');
    } finally {
      clearTimeout(timer);
    }

    let data: unknown = null;
    const text = await res.text();
    if (text) {
      try {
        data = JSON.parse(text);
      } catch {
        data = null;
      }
    }

    if (!res.ok) {
      const body = (data ?? {}) as ApiErrorBody;
      const kind = kindFromStatus(res.status);
      if (kind === 'unauthorized' && useAuth) this.opts.onUnauthorized?.();
      const ra = Number(res.headers.get('Retry-After'));
      throw new ApiError(kind, res.status, body.message ?? `Request failed (${res.status}).`, body.errors ?? {}, Number.isFinite(ra) && ra > 0 ? ra : null);
    }
    return data as T;
  }
}
