const TZ = 'Asia/Kolkata';
export function formatDate(value?: string | null) {
  if (!value) return 'Not set';
  return new Date(value).toLocaleString('en-IN', { timeZone: TZ, dateStyle: 'medium', timeStyle: 'short' });
}
export function formatDateOnly(value?: string | null) {
  if (!value) return 'Not set';
  return new Date(value).toLocaleDateString('en-IN', { timeZone: TZ, dateStyle: 'medium' });
}
export function slaState(due?: string, status?: string) {
  if (!due || ['RESOLVED', 'CLOSED', 'REJECTED'].includes(status ?? '')) return { label: 'Completed', kind: 'success' };
  const diff = new Date(due).getTime() - Date.now();
  if (diff < 0) return { label: 'SLA BREACHED', kind: 'danger' };
  if (diff < 6 * 3600000) return { label: 'Near breach', kind: 'warning' };
  return { label: 'Within SLA', kind: 'info' };
}
export function text(value: unknown) {
  return value === null || value === undefined || value === '' ? 'Not available' : String(value).replaceAll('_', ' ');
}
