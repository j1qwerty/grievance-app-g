import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Play, Save, Settings2 } from 'lucide-react';
import { api, unwrap } from '../../api/client';
import { endpoints } from '../../api/endpoints';
import type { ApiResponse, ComplianceRule } from '../../api/types';
import { useAuth } from '../../auth/AuthProvider';
import { Button, Card, EmptyState, ErrorState, Input, LoadingScreen, PageHeader } from '../../components/ui';

export function ComplianceRulesPage() {
  const { can } = useAuth();
  const client = useQueryClient();
  const [values, setValues] = useState<Record<string, number>>({});
  const [message, setMessage] = useState('');
  const rules = useQuery({ queryKey: ['compliance-rules'], queryFn: () => api.get<ApiResponse<{ items: ComplianceRule[] }>>(endpoints.compliance.rules).then(unwrap) });
  const update = useMutation({
    mutationFn: ({ key, value }: { key: string; value: number }) => api.put<ApiResponse<{ items: ComplianceRule[] }>>(endpoints.compliance.rule(key), { value }).then(unwrap),
    onSuccess: () => { setMessage('Rule saved.'); client.invalidateQueries({ queryKey: ['compliance-rules'] }); },
  });
  const process = useMutation({
    mutationFn: () => api.post<ApiResponse<Record<string, unknown>>>(endpoints.admin.runComplianceProcessing, {}).then(unwrap),
    onSuccess: (data) => { setMessage('Processing completed: ' + JSON.stringify(data)); client.invalidateQueries({ queryKey: ['compliance-dashboard'] }); client.invalidateQueries({ queryKey: ['compliance-obligations'] }); },
  });
  if (rules.isLoading) return <LoadingScreen />;
  if (rules.error) return <ErrorState error={rules.error} retry={() => rules.refetch()} />;
  const items = rules.data?.items ?? [];
  return (
    <>
      <PageHeader title="Compliance rules" description="Configure due-date reminders and escalation thresholds. Automated processing flags risk and records events; contempt findings remain an authorized human decision." actions={can('COMPLIANCE_AUTOMATION_MANAGE') ? <Button onClick={() => process.mutate()} disabled={process.isPending}><Play size={16} />{process.isPending ? 'Processing...' : 'Run processing'}</Button> : undefined} />
      {message && <p className="mb-4 rounded-[var(--radius)] border border-border bg-surface p-3 text-sm text-text">{message}</p>}
      {items.length === 0 ? <EmptyState title="No rules available" description="Rule defaults could not be loaded." /> : <div className="space-y-3">{items.map((item) => <Card key={item.key}><div className="grid gap-4 md:grid-cols-[1fr_180px_auto] md:items-center"><div className="flex items-start gap-3"><span className="rounded-[var(--radius)] bg-primary-soft p-2 text-primary"><Settings2 size={18} /></span><div><h2 className="font-semibold text-text">{item.key.replaceAll('_',' ')}</h2><p className="mt-1 text-sm text-text-muted">{item.description}</p><p className="mt-1 text-xs text-text-muted">Allowed: {item.min}–{item.max}{item.updatedAt ? ' · Updated ' + item.updatedAt : ' · Default'}</p></div></div><Input label="Value" inputMode="numeric" type="number" min={item.min} max={item.max} value={String(values[item.key] ?? item.value)} onChange={(e) => setValues({ ...values, [item.key]: Number(e.target.value) })} /><Button onClick={() => update.mutate({ key: item.key, value: Number(values[item.key] ?? item.value) })} disabled={!can('COMPLIANCE_RULE_MANAGE') || update.isPending}><Save size={15} />Save</Button></div></Card>)}</div>}
      {update.error && <p className="mt-3 text-sm text-danger">{update.error instanceof Error ? update.error.message : 'Unable to save rule.'}</p>}
      {process.error && <p className="mt-3 text-sm text-danger">{process.error instanceof Error ? process.error.message : 'Unable to run processing.'}</p>}
    </>
  );
}
