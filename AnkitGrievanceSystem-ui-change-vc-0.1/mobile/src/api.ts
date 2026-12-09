const API = import.meta.env.VITE_API_URL ?? '/api/v1';
export type Envelope<T> = { success: boolean; message?: string; data: T };
let accessToken = '';
let refreshToken = '';
let refreshing: Promise<boolean> | null = null;
export const setSession = (access: string, refresh: string) => { accessToken = access; refreshToken = refresh; };
export const clearSession = () => { accessToken = ''; refreshToken = ''; };
async function fetchApi<T>(path: string, init: RequestInit = {}, retried = false): Promise<T> {
  const headers = new Headers(init.headers); headers.set('Accept', 'application/json');
  if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`);
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
  headers.set('X-Client-Platform', 'mobile');
  const response = await fetch(`${API}${path}`, { ...init, headers });
  if (response.status === 401 && !retried && refreshToken && path !== '/auth/refresh') {
    refreshing ??= fetch(`${API}/auth/refresh`, { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Client-Platform': 'mobile', Accept: 'application/json' }, body: JSON.stringify({ refreshToken }) })
      .then(async (r) => { if (!r.ok) return false; const payload = await r.json(); setSession(payload.data.session.accessToken, payload.data.session.refreshToken); return true; })
      .catch(() => false).finally(() => { refreshing = null; });
    if (await refreshing) return fetchApi<T>(path, init, true);
    clearSession();
  }
  const payload = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(payload.message ?? `Request failed (${response.status})`);
  return payload as T;
}
export const api = {
  get: <T,>(path: string) => fetchApi<Envelope<T>>(path).then((r) => r.data),
  post: <T,>(path: string, data?: unknown) => fetchApi<Envelope<T>>(path, { method: 'POST', body: data instanceof FormData ? data : data === undefined ? undefined : JSON.stringify(data) }).then((r) => r.data),
  patch: <T,>(path: string, data?: unknown) => fetchApi<Envelope<T>>(path, { method: 'PATCH', body: JSON.stringify(data ?? {}) }).then((r) => r.data),
  logout: async () => {
    const response = await fetch(`${API}/auth/logout`, { method: 'POST', headers: { 'Content-Type': 'application/json', Accept: 'application/json', 'X-Client-Platform': 'mobile' }, body: JSON.stringify({ refreshToken }) });
    if (!response.ok) throw new Error('Could not confirm server logout.');
    return (await response.json()) as Envelope<null>;
  },
};
