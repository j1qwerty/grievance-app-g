import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api, unwrap } from '../api/client';
import { endpoints } from '../api/endpoints';
import type { ApiResponse, Session } from '../api/types';
interface AuthContextValue {
  session: Session | null;
  loading: boolean;
  loggedIn: boolean;
  login: (username: string, password: string) => Promise<Session>;
  requestOtp: (mobile: string) => Promise<{
    debugOtp?: string;
    expiresInSeconds: number;
  }>;
  verifyOtp: (data: {
    mobile: string;
    otp: string;
    fullName?: string | undefined;
    email?: string | undefined;
    address?: string | undefined;
    gender?: string | undefined;
    dateOfBirth?: string | undefined;
    districtId?: string | undefined;
  }) => Promise<Session>;
  logout: () => Promise<void>;
  refresh: () => Promise<void>;
  can: (permission: string) => boolean;
}
const AuthContext = createContext<AuthContextValue | null>(null);
export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null);
  const [loading, setLoading] = useState(true);
  const [loggedIn, setLoggedIn] = useState(() => sessionStorage.getItem('loggedIn') === 'true');
  const refresh = useCallback(async () => {
    if (!loggedIn) { setLoading(false); return; }
    try {
      setSession(unwrap(await api.get<ApiResponse<Session>>(endpoints.auth.me)));
    } catch {
      setSession(null);
    } finally {
      setLoading(false);
    }
  }, [loggedIn]);
  useEffect(() => {
    void refresh();
  }, [refresh]);
  const login = async (username: string, password: string) => {
    await api.post(endpoints.auth.login, { username, password });
    const next = unwrap(await api.get<ApiResponse<Session>>(endpoints.auth.me));
    setSession(next);
    setLoggedIn(true);
    sessionStorage.setItem('loggedIn', 'true');
    return next;
  };
  const requestOtp = async (mobile: string) =>
    unwrap(
      await api.post<
        ApiResponse<{
          debugOtp?: string;
          expiresInSeconds: number;
        }>
      >(endpoints.publicAuth.requestOtp, { mobile, purpose: 'LOGIN' }),
    );
  const verifyOtp = async (data: {
    mobile: string;
    otp: string;
    fullName?: string | undefined;
    email?: string | undefined;
    address?: string | undefined;
    gender?: string | undefined;
    dateOfBirth?: string | undefined;
    districtId?: string | undefined;
  }) => {
    await api.post(endpoints.publicAuth.verifyOtp, data);
    const next = unwrap(await api.get<ApiResponse<Session>>(endpoints.auth.me));
    setSession(next);
    setLoggedIn(true);
    sessionStorage.setItem('loggedIn', 'true');
    return next;
  };
  const logout = async () => {
    try {
      await api.post(endpoints.auth.logout);
    } finally {
      setSession(null);
      setLoggedIn(false);
      sessionStorage.removeItem('loggedIn');
    }
  };
  const value = useMemo(() => ({ session, loading, loggedIn, login, requestOtp, verifyOtp, logout, refresh, can: (p: string) => session?.permissions.includes(p) ?? false }), [session, loading, loggedIn, refresh]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
export function useAuth() {
  const value = useContext(AuthContext);
  if (!value) throw new Error('useAuth must be used inside AuthProvider.');
  return value;
}
