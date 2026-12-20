export type ApiErrorKind =
  | 'network'
  | 'timeout'
  | 'unauthorized'
  | 'forbidden'
  | 'not_found'
  | 'validation'
  | 'rate_limited'
  | 'server'
  | 'unknown';

export class ApiError extends Error {
  readonly kind: ApiErrorKind;
  readonly status: number;
  readonly fieldErrors: Record<string, string[]>;

  constructor(kind: ApiErrorKind, status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = 'ApiError';
    this.kind = kind;
    this.status = status;
    this.fieldErrors = fieldErrors;
  }

  /** True when the device simply could not reach the server (offline, DNS, timeout). */
  get isOffline(): boolean {
    return this.kind === 'network' || this.kind === 'timeout';
  }
}

export function kindFromStatus(status: number): ApiErrorKind {
  if (status === 401) return 'unauthorized';
  if (status === 403) return 'forbidden';
  if (status === 404) return 'not_found';
  if (status === 422) return 'validation';
  if (status === 429) return 'rate_limited';
  if (status >= 500) return 'server';
  return 'unknown';
}

export function friendlyMessage(err: unknown): string {
  if (err instanceof ApiError) {
    switch (err.kind) {
      case 'network':
        return 'Cannot reach the ZERO//DAY server. Check your connection and try again.';
      case 'timeout':
        return 'The server took too long to respond. Try again.';
      case 'unauthorized':
        return 'Your session has expired. Please sign in again.';
      case 'rate_limited':
        return 'Too many requests. Wait a moment and try again.';
      case 'server':
        return 'The server had a problem. Try again shortly.';
      default:
        return err.message;
    }
  }
  return 'Something went wrong. Try again.';
}

/** First validation message for a field, if the server sent one. */
export function fieldError(err: unknown, field: string): string | undefined {
  if (err instanceof ApiError) return err.fieldErrors[field]?.[0];
  return undefined;
}
