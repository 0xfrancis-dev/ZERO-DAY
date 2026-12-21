import React, { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { ApiClient } from '../api/client';
import { createServices, type Services } from '../api/services';
import type { ApiUser, LoginInput, RegisterInput } from '../api/types';
import { ApiError } from '../api/errors';
import { API_BASE_URL } from '../config/env';
import { clearAllQueues } from '../sync/queue';
import { dataCache, kvStore, tokenStore } from '../storage/native';

type Status = 'loading' | 'signedOut' | 'signedIn';

interface AuthValue {
  status: Status;
  user: ApiUser | null;
  /** Programme keys of active certificates, as reported by the server. */
  certificateKeys: string[];
  services: Services;
  signIn: (input: LoginInput) => Promise<void>;
  signUp: (input: RegisterInput) => Promise<void>;
  signOut: () => Promise<void>;
  refreshMe: () => Promise<void>;
  /** True when the last session check could not reach the server (we show cached identity, not fresh). */
  offlineSession: boolean;
}

const AuthContext = createContext<AuthValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [status, setStatus] = useState<Status>('loading');
  const [user, setUser] = useState<ApiUser | null>(null);
  const [certificateKeys, setCertificateKeys] = useState<string[]>([]);
  const [offlineSession, setOfflineSession] = useState(false);
  const tokenRef = useRef<string | null>(null);

  const clearLocal = useCallback(async () => {
    tokenRef.current = null;
    await tokenStore.clear().catch(() => undefined);
    await dataCache.clearAll();
    setUser(null);
    setCertificateKeys([]);
    setOfflineSession(false);
    setStatus('signedOut');
  }, []);

  const clearRef = useRef(clearLocal);
  clearRef.current = clearLocal;

  const services = useMemo(
    () =>
      createServices(
        new ApiClient({
          baseUrl: API_BASE_URL,
          getToken: () => tokenRef.current,
          onUnauthorized: () => {
            void clearRef.current();
          },
        }),
      ),
    [],
  );

  const refreshMe = useCallback(async () => {
    const me = await services.me();
    setUser(me.user);
    setCertificateKeys(me.certificates);
    setOfflineSession(false);
    void dataCache.write('me', me);
  }, [services]);

  // Restore the session on launch.
  useEffect(() => {
    let alive = true;
    (async () => {
      const token = await tokenStore.get().catch(() => null);
      if (!token) {
        if (alive) setStatus('signedOut');
        return;
      }
      tokenRef.current = token;
      try {
        await refreshMe();
        if (alive) setStatus('signedIn');
      } catch (e) {
        if (!alive) return;
        if (e instanceof ApiError && e.isOffline) {
          // Keep the session; show last-known identity and say so.
          const cached = await dataCache.read<{ user: ApiUser; certificates: string[] }>('me');
          if (cached) {
            setUser(cached.data.user);
            setCertificateKeys(cached.data.certificates);
          }
          setOfflineSession(true);
          setStatus('signedIn');
        } else if (!(e instanceof ApiError && e.kind === 'unauthorized')) {
          // Unknown failure: do not trap the user in a loading state.
          setStatus('signedOut');
        }
        // 401 is handled by onUnauthorized -> clearLocal.
      }
    })();
    return () => {
      alive = false;
    };
  }, [refreshMe]);

  const finishAuth = useCallback(async (token: string, u: ApiUser) => {
    tokenRef.current = token;
    await tokenStore.set(token);
    setUser(u);
    setStatus('signedIn');
    setOfflineSession(false);
  }, []);

  const signIn = useCallback(
    async (input: LoginInput) => {
      const res = await services.login({ ...input, device_name: input.device_name ?? 'ZERO//DAY Mobile' });
      await finishAuth(res.token, res.user);
      void refreshMe().catch(() => undefined);
    },
    [services, finishAuth, refreshMe],
  );

  const signUp = useCallback(
    async (input: RegisterInput) => {
      const res = await services.register({ ...input, device_name: input.device_name ?? 'ZERO//DAY Mobile' });
      await finishAuth(res.token, res.user);
      void refreshMe().catch(() => undefined);
    },
    [services, finishAuth, refreshMe],
  );

  const signOut = useCallback(async () => {
    try {
      await services.logout(); // best effort: revoke the token server-side
    } catch {
      /* offline or already expired: still sign out locally */
    }
    // Explicit sign-out also removes unsent offline completions. A forced 401 sign-out keeps them for the same account.
    await clearAllQueues(kvStore);
    await clearLocal();
  }, [services, clearLocal]);

  const value = useMemo<AuthValue>(
    () => ({ status, user, certificateKeys, services, signIn, signUp, signOut, refreshMe, offlineSession }),
    [status, user, certificateKeys, services, signIn, signUp, signOut, refreshMe, offlineSession],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
