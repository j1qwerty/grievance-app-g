const API_URL = import.meta.env.VITE_API_URL ?? '/api/v1';
function cookie(name: string): string | undefined {
  return document.cookie
    .split(';')
    .map((part) => part.trim())
    .find((part) => part.startsWith(`${name}=`))
    ?.slice(name.length + 1);
}
function csrfHeaders(): Record<string, string> {
  const token = cookie('csrf_token');
  return token ? { 'X-CSRF-Token': decodeURIComponent(token) } : {};
}
export class ApiError extends Error {
  constructor(
    message: string,
    public status: number,
    public code?: string,
    public errors?: unknown,
    public correlationId?: string,
  ) {
    super(message);
  }
}
type RequestOptions = RequestInit & {
  skipRefresh?: boolean;
};
async function parse(response: Response) {
  const type = response.headers.get('content-type') ?? '';
  if (type.includes('application/json')) return response.json();
  return response.text();
}
async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers = new Headers(options.headers);
  if (options.body && !headers.has('Content-Type') && !(options.body instanceof FormData)) headers.set('Content-Type', 'application/json');
  headers.set('Accept', 'application/json');
  const csrf = csrfHeaders()['X-CSRF-Token'];
  if (csrf && !headers.has('X-CSRF-Token')) headers.set('X-CSRF-Token', csrf);
  const response = await fetch(`${API_URL}${path}`, { ...options, headers, credentials: 'include' });
  if (response.status === 401 && !options.skipRefresh && !path.includes('/auth/refresh')) {
    const refreshed = await fetch(`${API_URL}/auth/refresh`, { method: 'POST', credentials: 'include', headers: { Accept: 'application/json', ...csrfHeaders() } });
    if (refreshed.ok) return request<T>(path, { ...options, skipRefresh: true });
  }
  const payload = await parse(response);
  if (!response.ok) {
    const body = typeof payload === 'object' && payload ? (payload as any) : {};
    throw new ApiError(body.message ?? `Request failed with status ${response.status}.`, response.status, body.code, body.errors, body.correlationId);
  }
  return payload as T;
}
export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown) => request<T>(path, { method: 'POST', body: body instanceof FormData ? body : body === undefined ? null : JSON.stringify(body) }),
  put: <T>(path: string, body: unknown) => request<T>(path, { method: 'PUT', body: JSON.stringify(body) }),
  patch: <T>(path: string, body?: unknown) => request<T>(path, { method: 'PATCH', body: body === undefined ? null : JSON.stringify(body) }),
  delete: <T>(path: string) => request<T>(path, { method: 'DELETE' }),
  download: async (path: string, filename: string) => {
    const response = await fetch(`${API_URL}${path}`, { credentials: 'include' });
    if (!response.ok) throw new ApiError('Download failed.', response.status);
    const blob = await response.blob();
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = filename;
    anchor.click();
    URL.revokeObjectURL(url);
  },
};
export function unwrap<T>(response: { success: boolean; data: T }): T {
  return response.data;
}
export function queryString(values: Record<string, unknown>): string {
  const params = new URLSearchParams();
  Object.entries(values).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') params.set(key, String(value));
  });
  const text = params.toString();
  return text ? `?${text}` : '';
}
